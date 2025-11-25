using System.Collections;
using System.Collections.Generic;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.DataStructures;
using UnityEngine.Serialization;
using System.Linq;
using DG.Tweening;
using TMPro;

public class Host_MissionResultsController : DevhouseBasicModal
{
    #region Variables

    [Title("Settings")] 
    
    [SerializeField]
    private GameObject missionResultsPlayerPrefab;
    
    [SerializeField]
    private Transform missionResultsPlayerParent;

    [SerializeField, FoldoutGroup("Timings")]
    private float postOpenDelay;

    [SerializeField, FoldoutGroup("Timings")]
    private float delayBetweenPlayers;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float timeToHoldEnd;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float fadeToBlackDelay;

    [SerializeField]
    private float timeToTweenLevelSlider;

    [SerializeField]
    private Ease slideEase;

    [SerializeField] 
    private int minVisibleMax = 28;  

    [SerializeField] 
    private int tickStep = 4;      
    
    [SerializeField] 
    private TMP_Text globalMaxLabel;

    [SerializeField] 
    private Host_MissionResultsRuler resultsRuler;

    [SerializeField]
    private bool isAdAllowed;

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private SerializedDictionary<PlayerRef, Host_MissionResultsPlayer> missionResultsPlayers;
    
    #endregion
    #region Unity Methods
    
    protected override void OnEnable()
    {
        base.OnEnable();
        
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
        QuantumEvent.Subscribe<EventOnPlayerRegistered>(this, Quantum_OnPlayerRegistered);
        QuantumEvent.Subscribe<EventOnPlayerDeregistered>(this, Quantum_OnPlayerDeregistered);
    }

    protected override void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
        
        base.OnDisable();
    }
    
    #endregion
    #region Quantum Callbacks
    
    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;
        if (callback.newState == TrashHeistGameState.MissionResults)
        {
            TaskRoutine.Start(HandleMissionResults(f));
        }
    }

    private void Quantum_OnPlayerRegistered(EventOnPlayerRegistered callback)
    {
        Frame f = callback.Game.Frames.Verified;
        SpawnCharacterForPlayer(f, callback.player);
    }
    
    private void Quantum_OnPlayerDeregistered(EventOnPlayerDeregistered callback)
    {
        RemoveCharacterForPlayer(callback.player);
    }

    #endregion
    #region Core Methods

    private List<PlayerRef> GetEscapedPlayersInOrder(Frame f)
    {
        var escaped = new List<PlayerRef>();
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            return escaped;

        if (!f.TryGetValidNonHostPlayers(out List<PlayerRef> playerList))
            return escaped;

        foreach (var p in playerList)
        {
            if (tmSysData.IsPlayerEscaped(p))
                escaped.Add(p);
        }
        return escaped;
    }

    private IEnumerator ShowAwardsUCHStyle(Frame f)
    {
        // build awards for the screen from the tally
        var escaped = GetEscapedPlayersInOrder(f);
        var awardsMap = Host_MissionResultsTracker.Instance.BuildAwardsForResults(f, escaped);

        PersistHeistDeltasToTotals(f, awardsMap);

        // establish the global category order
        var categoryOrder = new[]
        {
            ScoreType.MinorStar,      // now: net (minor + stolen - dropped)
            ScoreType.HeistFirstGrab,
            ScoreType.Minigame,
            ScoreType.HeistNotCollectedPenalty,
        };

        // decide the max we need for this screen and apply to every row
        int suggestedMax = ComputeSuggestedMax(f, awardsMap, categoryOrder, tickStep, minVisibleMax);

        // update player rows first
        foreach (var kv in missionResultsPlayers)
            kv.Value.ConfigureScale(suggestedMax);

        // regenerate all tick numbers
        if (resultsRuler != null)
            resultsRuler.SetMax(suggestedMax);

        // ensure all player widgets exist and start at their prebanked total 
        // the, play category by category across all players
        foreach (var cat in categoryOrder)
        {
            // collect this categorys awards for all players
            var batch = new List<(Host_MissionResultsPlayer widget, Host_MissionResultsTracker.Award award)>();

            foreach (var kv in missionResultsPlayers)
            {
                var player = kv.Key;
                var widget = kv.Value;

                if (!awardsMap.TryGetValue(player, out var list)) continue;

                // exactly one award per category per player in your current build
                var award = list.FirstOrDefault(a => a.Type == cat);
                if (award.Points == 0) continue;

                batch.Add((widget, award));
            }

            if (batch.Count == 0)
                continue;

            // launch all players tweens in this category at the same time
            int completed = 0;
            foreach (var item in batch)
            {
                // important: startcoroutine on the widget so DOTweens bind to the right GO
                item.widget.StartCoroutine(
                    item.widget.PlayAward(item.award, timeToTweenLevelSlider, slideEase, () => completed++)
                );
            }

            // wait until all parallel tweens in this category finish
            while (completed < batch.Count)
                yield return null;

            // small beat between categories
            yield return new WaitForSeconds(delayBetweenPlayers);
        }
    }

    private void PersistHeistDeltasToTotals(Frame f, Dictionary<PlayerRef, List<Host_MissionResultsTracker.Award>> awardsMap)
    {
        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return;

        foreach (var kv in awardsMap)
        {
            var player = kv.Key;
            int rawDelta = 0;

            foreach (var a in kv.Value)
            {
                // only persist categories not already part of level banking
                if (a.Type == ScoreType.HeistNotCollectedPenalty)
                    rawDelta += a.Points;
            }

            if (rawDelta == 0) continue;

            // floor = previous missions final banked total
            int currentTotal = omSysData.GetTotalObjectivesForPlayer(player);
            int levelScore = omSysData.GetLevelObjectivesForPlayer(player);
            int floor = currentTotal - levelScore; // what the UI starts at

            // clamp, never let totals drop below the floor
            int proposed = currentTotal + rawDelta;
            int clampedDelta = (proposed < floor) ? (floor - currentTotal) : rawDelta;
            if (clampedDelta == 0) 
                continue;

            // send a command into Quantum sim to mutate totals.
            TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(player, clampedDelta, true, false, false);
        }
    }

    private IEnumerator HandleMissionResults(Frame f)
    {
        if(TrashHeistAudioController.Instance != null)
            TrashHeistAudioController.Instance.PlayAudio("MISSIONCOMPLETEVO", 0, 1f);

        //spawn in connected players
        RefreshPlayers(f);
        
        //open the modal
        Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.MissionResults);
            
        //delay (let modal open)
        yield return new WaitForSeconds(postOpenDelay);

        //loop through each player -> dotween out level objectives
        yield return TaskRoutine.Start(ShowAwardsUCHStyle(f)).Await();

        //delay at end
        yield return new WaitForSeconds(timeToHoldEnd);
        
        Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.Black);
        
        yield return new WaitForSeconds(fadeToBlackDelay);
        
        if (isAdAllowed)
        {
            // === INTERMISSION AD BREAK ===
            // black screen is up run the ad now, then proceed
            if (GlsAdClient.Instance != null)
            {
                // keep it lightweight send a small snapshot for targeting/analytics
                object status = BuildAdStatusForResults(f);
                // waits until ads.completed/skipped or timeout
                yield return GlsAdClient.Instance.RunAdBreak("MISSION_RESULTS", status, timeoutSec: 30f);
            }
        }

        //move on
        CompleteMissionResultsSequence();
    }
    
    private void RefreshPlayers(Frame f)
    {
        ClearAllPlayers();
        
        LoadInConnectedPlayers(f);
    }

    private void LoadInConnectedPlayers(Frame f)
    {
        if (!f.TryGetValidNonHostPlayers(out List<PlayerRef> playerList))
        {
            LogError($"Unable to get valid non-hosting player list, cannot add players to player list.");
            return;
        }

        foreach (var player in playerList)
        {
            SpawnCharacterForPlayer(f, player);
        }
    }

    private void ClearAllPlayers()
    {
        missionResultsPlayers.Clear();

        foreach (Transform child in missionResultsPlayerParent)
        {
            Destroy(child.gameObject);
        }
    }

    private IEnumerator ShowEachPlayerLevelScoreChange(Frame f)
    {
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            yield break;
        
        bool first = true;
        foreach (Host_MissionResultsPlayer player in missionResultsPlayers.Values)
        {
            if(!player.HasLevelObjectives) // || !tmSysData.IsPlayerEscaped(player.Player))
                continue;
            
            if (!first)
                yield return new WaitForSeconds(delayBetweenPlayers);
            
            first = false;
            
            player.ShowLevelStarGain(f);
        }
    }
    
    public void CompleteMissionResultsSequence()
    {
        TrashHeistCommandDispatcher.SendMissionResultsSequenceCompleteCommand();
    }

    #endregion
    #region Helpers

    private void SpawnCharacterForPlayer(Frame f, PlayerRef player)
    {
        if (missionResultsPlayers.ContainsKey(player))
            return;
        
        GameObject playerObject = Instantiate(missionResultsPlayerPrefab, missionResultsPlayerParent);
        
        Host_MissionResultsPlayer characterSelectPlayer = playerObject.GetComponent<Host_MissionResultsPlayer>();
        
        characterSelectPlayer.AssignPlayer(f, player);
        
        missionResultsPlayers.Add(player, characterSelectPlayer);
    }

    private void RemoveCharacterForPlayer(PlayerRef player)
    {
        if (!missionResultsPlayers.Remove(player, out Host_MissionResultsPlayer characterSelectPlayer))
            return;

        Destroy(characterSelectPlayer.gameObject);
    }

    private int ComputeSuggestedMax(
    Frame f,
    Dictionary<PlayerRef, List<Host_MissionResultsTracker.Award>> awardsMap,
    IReadOnlyList<ScoreType> categoryOrder,
    int step,
    int floorMin)
    {
        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return floorMin;

        int globalMax = 0;

        foreach (var kv in missionResultsPlayers)
        {
            var player = kv.Key;

            int total = omSysData.GetTotalObjectivesForPlayer(player);
            int level = omSysData.GetLevelObjectivesForPlayer(player);
            int floor = total - level;              // starting display value
            int current = floor;                    // running tally as the UI animates
            int localMax = floor;                   // peak value shown at any point

            if (awardsMap.TryGetValue(player, out var list))
            {
                // walk categories exactly as the UI animates them
                foreach (var cat in categoryOrder)
                {
                    var a = list.Find(x => x.Type == cat);
                    if (a.Points == 0) continue;

                    // clamp to floor (same as your tween logic)
                    current = Mathf.Max(floor, current + a.Points);

                    // record the highest intermediate value
                    if (current > localMax)
                        localMax = current;
                }
            }

            globalMax = Mathf.Max(globalMax, localMax);
        }

        int RoundUp(int v, int s) => (s <= 0) ? v : (v % s == 0 ? v : v + (s - (v % s)));
        return Mathf.Max(floorMin, RoundUp(globalMax, step));
    }

    private object BuildAdStatusForResults(Frame f)
    {
        // Pull a few useful bits; guard everything so we never throw
        int escapedCount = 0, totalSeats = 0;
        bool allEscaped = false;
        string levelId = "unknown";

        if (f.TryGetSingleton(out TurnManagerSystemData tm))
        {
            escapedCount = tm.NumberOfPlayersEscaped(f);
            totalSeats = tm.totalVanSeats;
            allEscaped = tm.AreAllPlayersEscaped(f);
        }
        if (f.TryGetCurrentLevel(out TrashHeistLevel lvl) &&
            Host_LevelChangeController.Instance != null)
        {
            levelId = lvl.ToString();
        }

        return new
        {
            levelId,
            allEscaped,
            escapedCount,
            totalVanSeats = totalSeats
        };
    }

    #endregion
}
