using System;
using System.Collections;
using System.Collections.Generic;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Logging;

//purpose: handle spawning in animals in point order
public class Host_WinningPlayerRender_Area : DevhouseMonoBehaviour
{
    [Serializable]
    public class TimingsPerRank
    {
        public float armXZMoveTime;
        public float armYMoveTime;
        public float armCenterMoveTime;
        public float timeToHold;
    }

    #region Variables

    [SerializeField, FoldoutGroup("Players")]
    private GameObject playerPrefab;

    [SerializeField, FoldoutGroup("Players")]
    private SerializedDictionary<int, GameObject> sectionByRank;
    

    [SerializeField, FoldoutGroup("Arm")] 
    private Host_WinningPlayerRender_Arm armScript;
    
    
    [SerializeField, FoldoutGroup("Timings")]
    private float timeToHoldFirstPlace;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float timeToHoldPodiumPlaces;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float timeToHoldOtherPlaces;
    
    [SerializeField, FoldoutGroup("Timings")]
    private SerializedDictionary<int, TimingsPerRank> timingsByRank;
    

    [SerializeField, FoldoutGroup("Audio")] 
    private SerializedDictionary<int, THAudioSO> prePickupVO;
    
    
    //[SerializeField, FoldoutGroup("Timings")] 
    
    //--- PREVIEW ---

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private SerializedDictionary<PlayerRef, Host_WinningPlayerRender_PlayerHolder> holdersByPlayer;

    [SerializeField, ReadOnly, FoldoutGroup("Preview")]
    private List<PlayerScore> currentScores;

    
    //--- QUERIES ---
    
    public Host_WinningPlayerRender_Arm ArmScript => armScript;

    #endregion

    #region Unity Methods

    

    #endregion

    #region Core Methods

    public void SpawnAnimalsInScoreOrder()
    {
        Frame f = QuantumHelper.LatestVerifiedFrame;

        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return;

        //get list of players in score order (with score)
        
        if (!omSysData.TryGetPlayersInScoreOrder(f, out List<PlayerScore> players, out bool tieWasPresent))
            return;
        
        currentScores = players;

        //spawn in each player in respective section
        
        for (var index = 0; index < players.Count; index++)
        {
            var ps = players[index];
            Log($"position: {players.Count - index} | player: {QuantumHelper.GetPlayerNickname(ps.player)} | score: {ps.score} | total turns: {ps.totalTurns}");
            SpawnAnimalForPlayer(ps.player, players.Count - index);

            //set total stars text on the spawned holder
            if (holdersByPlayer != null && holdersByPlayer.TryGetValue(ps.player, out var holder))
            {
                holder.SetTotalStars(ps.score);
            }
            else
            {
                LogError($"No holder found for player {ps.player} to set total stars.");
            }
        }
    }

    public IEnumerator PickupPlayersInScoreOrder()
    {
        Log("Trying to pick up players in score order");
        
        if (currentScores == null || currentScores.Count == 0)
        {
            LogError($"No current scores, cannot pickup players");
            yield break;
        }

        bool playedLoserVO = false;

        for (var index = 0; index < currentScores.Count; index++)
        {
            var ps = currentScores[index];
            if (!holdersByPlayer.TryGetValue(ps.player, out Host_WinningPlayerRender_PlayerHolder holder))
                continue;
            
            int position = currentScores.Count - index;
            
            if(position <= 3)
                PlayPrePickupVO(position);
            else
            {
                if (!playedLoserVO)
                {
                    //play loser vo
                    playedLoserVO = true;
                }
            }
            
            if(!timingsByRank.TryGetValue(position, out TimingsPerRank rankTimings))
                yield break;

            if (position == 1 && currentScores.Count > 1)
            {
                // HEISTEND_FIRST
                TrashHeistAudioController.Instance.PlayAudio("HEISTEND_FIRST", 0f, 1f);
            }

            yield return armScript.GrabPlayerAndMoveToCenter(holder, rankTimings.armXZMoveTime, rankTimings.armYMoveTime, rankTimings.armCenterMoveTime);

            yield return new WaitForSeconds(rankTimings.timeToHold);
            
            if(position != 1)
                yield return armScript.FlickAwayPlayerInHand();
            
            // switch (position)
            // {
            //     case 1:
            //         yield return new WaitForSeconds(timeToHoldFirstPlace);
            //         break;
            //     case <= 3:
            //         yield return new WaitForSeconds(timeToHoldPodiumPlaces);
            //         yield return armScript.FlickAwayPlayerInHand();
            //         break;
            //     default:
            //         yield return new WaitForSeconds(timeToHoldOtherPlaces);
            //         yield return armScript.FlickAwayPlayerInHand();
            //         break;
            // }
        }
    }

    #endregion

    #region Helpers

    [Button("Spawn Animal For Player")]
    private void SpawnAnimalForPlayer(PlayerRef playerRef, int section)
    {
        if (!sectionByRank.TryGetValue(section, out GameObject sectionObj) || sectionObj == null)
        {
            LogError($"Unable to get a section for rank {section}");
        }
        
        GameObject animal = Instantiate(playerPrefab, 
                            sectionObj.transform.position, 
                            Quaternion.identity, 
                            sectionObj.transform);
        
        Log($"Spawned an animal for player {playerRef} ({QuantumHelper.GetPlayerNickname(playerRef)})");

        if (!animal.TryGetComponent(out Host_SpawnedAnimal animalScript))
        {
            LogError($"Unable to get spawned animal script from animal for player {playerRef} ({QuantumHelper.GetPlayerNickname(playerRef)}), player will not be assigned");
            return;
        }

        Frame f = QuantumHelper.LatestVerifiedFrame;
        
        animalScript.AssignPlayer(f, playerRef, true);
        animalScript.Rigidbody.isKinematic = true;
        
        if (!animal.TryGetComponent(out Host_WinningPlayerRender_PlayerHolder WPRScript))
        {
            LogError($"Unable to get player holder script from animal for player {playerRef} ({QuantumHelper.GetPlayerNickname(playerRef)}), animal patrol will not start");
            return;
        }
        
        WPRScript.AssignAnimal(animalScript, section);
        
        TaskRoutine.Start(WPRScript.StartPatrol());
        
        holdersByPlayer.Add(playerRef, WPRScript);
        
        Log($"Successfully stored an animal for player {playerRef} ({QuantumHelper.GetPlayerNickname(playerRef)})");
    }

    [Button("Destroy Animals")]
    private void DestroyAllAnimals()
    {
        Log($"Destroying all animals");
        
        List<PlayerRef> destroyList = new();
        destroyList.AddRange(holdersByPlayer.Keys);
        foreach (PlayerRef player in destroyList)
        {
            TryDestroyAnimalForPlayer(player);
        }
    }
    
    private bool TryDestroyAnimalForPlayer(PlayerRef player)
    {
        Log($"Trying to destroy animal for player {QuantumHelper.GetPlayerNickname(player)} ({player})");
        
        if (!holdersByPlayer.Remove(player, out Host_WinningPlayerRender_PlayerHolder WPRScript))
            return false;
            
        Destroy(WPRScript.gameObject);

        return true;
    }

    private void PlayPrePickupVO(int position)
    {
        Log($"Trying to play pre-pickup VO for position {position}");

        if (!prePickupVO.TryGetValue(position, out THAudioSO audio))
        {
            LogError($"Unable to get pre-pickup vo for position {position}, no VO will play");
            return;
        }

        TrashHeistAudioController.Instance.PlayAudio(audio, 0f, 1f);
    }

    public List<PlayerScore> GetCurrentScores()
    {
        return currentScores;
    }

    #endregion

    #region Debug

    [Button("Pickup Player with Position Speed")]
    private void Debug_PickupPlayerWithPositionSpeed(Host_WinningPlayerRender_PlayerHolder player, int position)
    {
        TaskRoutine.Start(PickupPlayerWithPositionSpeed(player, position));
    }

    private IEnumerator PickupPlayerWithPositionSpeed(Host_WinningPlayerRender_PlayerHolder holder, int position)
    {
        if(!timingsByRank.TryGetValue(position, out TimingsPerRank rankTimings))
            yield break;

        yield return armScript.GrabPlayerAndMoveToCenter(holder, rankTimings.armXZMoveTime, rankTimings.armYMoveTime, rankTimings.armCenterMoveTime);

        yield return new WaitForSeconds(rankTimings.timeToHold);
            
        if(position != 1)
            yield return armScript.FlickAwayPlayerInHand();
    }

    #endregion
}
