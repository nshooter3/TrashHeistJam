using System;
using System.Collections.Generic;
using System.Linq;
using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.DataStructures;
using Quantum.TrashHeist;
using SomethingSpecial.TrashHeist;
using System.Collections;
using DG.Tweening;

public class Host_PlayerListController : DevhouseBasicModal
{
    #region Variables

    [Title("Settings")] 
    
    [SerializeField]
    private GameObject playerListPlayerPrefab;
    
    [SerializeField]
    private Transform playerListPlayerParent;

    [SerializeField] 
    private CanvasGroup lockInToolTipCanvasGroup;

    [SerializeField]
    private CanvasGroup lastTurnToolTipCanvasGroup;

    [SerializeField] 
    private float tooltipDelay = 30f;

    [SerializeField] 
    private float tooltipFadeDuration = 1f;

    [SerializeField]
    private GameObject turnOrderImage;

    private bool hasTriggeredToolTip = false;

    private Coroutine fadeCoroutine;

    private int lastSubmittedCount = 0;

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private SerializedDictionary<PlayerRef, Host_PlayerListPlayer> playerListPlayers;

    public static Host_PlayerListController Instance { get; private set; }

    #endregion
    #region Unity Methods

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        
        QuantumEvent.Subscribe<EventOnPlayerRegistered>(this, Quantum_OnPlayerRegistered);
        QuantumEvent.Subscribe<EventOnPlayerDeregistered>(this, Quantum_OnPlayerDeregistered);

        QuantumEvent.Subscribe<EventOnPlayerTurnDataLockedIn>(this, Quantum_OnTurnDataLockedIn);
        QuantumEvent.Subscribe<EventOnHeistRoundReset>(this, Quantum_OnHeistRoundReset);
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }

    protected override void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
        
        base.OnDisable();
    }
    
    #endregion
    #region Quantum Callbacks
    
    private void Quantum_OnPlayerRegistered(EventOnPlayerRegistered callback)
    {
        Frame f = callback.Game.Frames.Verified;
        SpawnCharacterForPlayer(f, callback.player);
    }
    
    private void Quantum_OnPlayerDeregistered(EventOnPlayerDeregistered callback)
    {
        RemoveCharacterForPlayer(callback.player);
    }
    
    private void Quantum_OnTurnDataLockedIn(EventOnPlayerTurnDataLockedIn callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        if (!f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig, out TrashHeistGameConfig gameConfig))
            return;
        
        if (!f.TryFindAsset(gameConfig.turnManagerData, out TurnManagerData tmData))
            return;
        
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            return;

        if (tmSysData.TryGetCurrentSubmittedPlayerList(f, out var submittedPlayerList))
        {
            if (submittedPlayerList.Count > lastSubmittedCount)
            {
                int sfxIndex = Mathf.Clamp(submittedPlayerList.Count, 1, 8);
                string sfxName = $"LOCKIN{sfxIndex}";
                TrashHeistAudioController.Instance.PlayAudio(sfxName, 0, 5f);
                lastSubmittedCount = submittedPlayerList.Count;
            }
        }

        if (tmSysData.AreAllTurnsSubmitted(f))
            return;
        
        if(tmData.turnHandlingStrategy == TurnHandlingStrategy.SubmitFirstOrdering)
            ReorderPlayers(f);
    }

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;

        if (callback.newState == TrashHeistGameState.DecideAbility)
        {
            // make sure the list is present during ability select
            RefreshForAbilitySelect(f);
            // disable tool tip
            lockInToolTipCanvasGroup.alpha = 0f;
            lockInToolTipCanvasGroup.gameObject.SetActive(false);
            // disable turn order image
            turnOrderImage.SetActive(false);

            return;
        }

        if (callback.newState == TrashHeistGameState.DecideTurn)
        {
            // reset lock in count tracker so audio SFX can play again this round
            lastSubmittedCount = 0;
            
            if (!hasTriggeredToolTip)
            {
                hasTriggeredToolTip = true;
                fadeCoroutine = StartCoroutine(AnimateToolTipSequence(f));
            }

            // enable turn order bg image again
            turnOrderImage.SetActive(true);
        }
        else if (callback.newState == TrashHeistGameState.HeistPlayback)
        {
            // disable banner 
            lockInToolTipCanvasGroup.alpha = 0f;
            lockInToolTipCanvasGroup.gameObject.SetActive(false);
        }

    }


    private void Quantum_OnHeistRoundReset(EventOnHeistRoundReset callback)
    {
        Frame f = callback.Game.Frames.Verified;
        RefreshPlayerList(f);
    }

    #endregion
    #region Core Methods

    private void RefreshPlayerList(Frame f)
    {
        ClearAllPlayers();

        LoadInPlayers(f);
    }

    private void ReorderPlayers(Frame f)
    {
        if (!f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig, out TrashHeistGameConfig gameConfig))
            return;

        if (!f.TryFindAsset(gameConfig.turnManagerData, out TurnManagerData tmData))
            return;

        switch (tmData.turnHandlingStrategy)
        {
            case TurnHandlingStrategy.RandomTurnOrdering:
                LogError($"No functionality for random ordering - player list will not be sorted");
                break;
            case TurnHandlingStrategy.SubmitFirstOrdering:
                ReorderPlayersInSubmitOrder(f);
                break;

            case TurnHandlingStrategy.None:
            default:
                LogError($"No functionality for turn handling strategy {tmData.turnHandlingStrategy}");
                break;
        }
    }

    private void ReorderPlayersInSubmitOrder(Frame f)
    {
        //get all current players and players submitted turn
        if (!f.TryGetValidNonHostPlayers(out List<PlayerRef> allPlayerList))
            return;

        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            return;

        if (!tmSysData.TryGetCurrentSubmittedPlayerList(f, out List<PlayerRef> submittedPlayerList))
            return;

        //create an except list of players that haven't submitted
        List<PlayerRef> unsubmittedPlayerList = allPlayerList.Except(submittedPlayerList).ToList();

        // define ordinal words
        string[] ordinalWords = { "First", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth" };

        // assign submit order labels
        for (int i = 0; i < submittedPlayerList.Count; i++)
        {
            PlayerRef player = submittedPlayerList[i];

            if (tmSysData.IsPlayerEscaped(player))
                continue;

            if (playerListPlayers.TryGetValue(player, out var plPlayer))
            {
                plPlayer.transform.SetAsLastSibling();

                string label = i < ordinalWords.Length ? ordinalWords[i] : $"{i + 1}th";
                plPlayer.SetSubmitOrderText(label);
            }
        }

        ////spawn in users who submitted in list order
        //foreach (PlayerRef player in submittedPlayerList)
        //{
        //    if (tmSysData.IsPlayerEscaped(player))
        //        continue;

        //    if (!playerListPlayers.TryGetValue(player, out Host_PlayerListPlayer plPlayer))
        //        continue;

        //    plPlayer.transform.SetAsLastSibling();
        //}

        //spawn in non-submitted players
        foreach (PlayerRef player in unsubmittedPlayerList)
        {
            if (tmSysData.IsPlayerEscaped(player))
                continue;

            if (!playerListPlayers.TryGetValue(player, out Host_PlayerListPlayer plPlayer))
                continue;

            plPlayer.transform.SetAsLastSibling();
        }

        //spawn in escaped players 
        foreach (PlayerRef player in allPlayerList)
        {
            if (!tmSysData.IsPlayerEscaped(player))
                continue;

            if (!playerListPlayers.TryGetValue(player, out var plEscaped))
                continue;

            plEscaped.transform.SetAsLastSibling();
            plEscaped.SetEscaped();
        }
    }

    private IEnumerator AnimateToolTipSequence(Frame f)
    {
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            yield break;

        // determine which tooltip to show
        bool isLastTurn = tmSysData.turnsLeftToEscape == 1;

        CanvasGroup activeCanvasGroup = isLastTurn ? lastTurnToolTipCanvasGroup : lockInToolTipCanvasGroup;
        CanvasGroup inactiveCanvasGroup = isLastTurn ? lockInToolTipCanvasGroup : lastTurnToolTipCanvasGroup;

        RectTransform rectTransform = activeCanvasGroup.GetComponent<RectTransform>();
        if (rectTransform == null)
            yield break;

        // prepare the tooltip
        inactiveCanvasGroup.gameObject.SetActive(false);
        activeCanvasGroup.gameObject.SetActive(true);
        activeCanvasGroup.alpha = 1f;

        Vector2 offScreenLeft = new Vector2(-Screen.width, rectTransform.anchoredPosition.y);
        Vector2 center = new Vector2(-100f, rectTransform.anchoredPosition.y);
        Vector2 offScreenRight = new Vector2(Screen.width, rectTransform.anchoredPosition.y);

        rectTransform.anchoredPosition = offScreenLeft;

        // animate in from left to center
        rectTransform.DOAnchorPos(center, 0.5f).SetEase(Ease.OutQuad);
        yield return new WaitForSeconds(0.5f);

        // wait in center
        yield return new WaitForSeconds(5f);

        // animate out to the right
        rectTransform.DOAnchorPos(offScreenRight, 0.5f).SetEase(Ease.InQuad);
        yield return new WaitForSeconds(0.5f);

        // clean up
        activeCanvasGroup.alpha = 0f;
        activeCanvasGroup.gameObject.SetActive(false);

        hasTriggeredToolTip = false;
    }

    private void LoadInPlayers(Frame f)
    {
        if (!f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig, out TrashHeistGameConfig gameConfig))
            return;
        
        if (!f.TryFindAsset(gameConfig.turnManagerData, out TurnManagerData tmData))
            return;

        switch (tmData.turnHandlingStrategy)
        {
            case TurnHandlingStrategy.RandomTurnOrdering:
                LoadPlayersInTurnOrder(f);
                break;
            case TurnHandlingStrategy.SubmitFirstOrdering:
                LoadPlayersInSubmitOrder(f);
                break;
            
            case TurnHandlingStrategy.None:
            default:
                LogError($"No functionality for turn handling strategy {tmData.turnHandlingStrategy}");
                break;
        }
    }

    private void LoadPlayersInTurnOrder(Frame f)
    {
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            return;

        for(int i = 0; i < tmSysData.turnOrder.Length; i++)
        {
            PlayerRef player = tmSysData.turnOrder[i];
            if(!f.IsPlayerHost(player) && f.IsPlayerConnected(player) && !tmSysData.IsPlayerEscaped(player))
                SpawnCharacterForPlayer(f, player);
        }
    }

    //refresh on entering decide turn (heist round reset)
    //refresh on player submit turn
    private void LoadPlayersInSubmitOrder(Frame f)
    {
        //get all current players and players submitted turn
        if (!f.TryGetValidNonHostPlayers(out List<PlayerRef> allPlayerList))
            return;
        
        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            return;
        
        if(!tmSysData.TryGetCurrentSubmittedPlayerList(f, out List<PlayerRef> submittedPlayerList))
            return;
        
        //create an except list of players that haven't submitted
        List<PlayerRef> unsubmittedPlayerList = allPlayerList.Except(submittedPlayerList).ToList();

        // spawn ALL players even escaped ones
        foreach (var player in allPlayerList)
        {
            SpawnCharacterForPlayer(f, player);
        }

        //spawn in users who submitted in list order
        foreach (PlayerRef player in submittedPlayerList)
        {
            if (tmSysData.IsPlayerEscaped(player))
                continue;

            SpawnCharacterForPlayer(f, player);
        }

        //spawn in non-submitted players
        foreach (PlayerRef player in unsubmittedPlayerList)
        {
            if (tmSysData.IsPlayerEscaped(player))
                continue;

            SpawnCharacterForPlayer(f, player);
        }

        //spawn in escaped players 
        foreach (PlayerRef player in allPlayerList)
        {
            if (!tmSysData.IsPlayerEscaped(player))
                continue;

            if (playerListPlayers.TryGetValue(player, out var plEscaped))
            {
                plEscaped.transform.SetAsLastSibling();
                plEscaped.SetEscaped();
            }
        }
    }

    public void ApplyBottomPosition(PlayerRef player, bool instant)
    {
        if (playerListPlayers == null)
        {
            Debug.LogWarning("Player list is null.");
            return;
        }

        if (playerListPlayers.TryGetValue(player, out Host_PlayerListPlayer playerListPlayer))
        {
            if (playerListPlayer != null)
            {
                playerListPlayer.GoToBottomPosition(instant);
            }
            else
            {
                Debug.LogWarning($"Player list is null for player {player}");
            }
        }
        else
        {
            Debug.LogWarning($"Could not find player {player} in player list to move avatar position.");
        }

    }

    public void ApplyTopPosition(PlayerRef player, bool instant)
    {
        if (playerListPlayers == null)
        {
            Debug.LogWarning("Player list is null.");
            return;
        }

        if (playerListPlayers.TryGetValue(player, out Host_PlayerListPlayer playerListPlayer))
        {
            if (playerListPlayer != null)
            {
                playerListPlayer.GoToTopPosition(instant);
            }
            else
            {
                Debug.LogWarning($"Player list is null for player {player}");
            }
        }
        else
        {
            Debug.LogWarning($"Could not find player {player} in player list to move avatar position.");
        }

    }

    public void ApplyEmotionToPlayer(PlayerRef player, EmotionType emotionType)
    {
        if (playerListPlayers == null)
        {
            Debug.LogWarning("Player list is null, cannot apply emotion.");
            return;
        }

        //if (playerListPlayers.TryGetValue(player, out Host_PlayerListPlayer playerListPlayer))
        //{
        //    if (playerListPlayer.avatar != null)
        //    {
        //        playerListPlayer.avatar.ApplyEmotions(emotionType);
        //    }
        //    else
        //    {
        //        Debug.LogWarning($"PlayerAvatar (avatar) is null for player {player}");
        //    }
        //}
        //else
        //{
        //    Debug.LogWarning($"Could not find player {player} in player list to apply emotion.");
        //}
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
        playerListPlayers.Clear();

        foreach (Transform child in playerListPlayerParent)
        {
            Destroy(child.gameObject);
        }
    }

    #endregion
    #region Helpers
    private void RefreshForAbilitySelect(Frame f)
    {
        ClearAllPlayers();
        // Spawn everyone (non-host) in any stable order
        LoadInConnectedPlayers(f);

        // Each Host_PlayerListPlayer will pull their own history in AssignPlayer()
    }


    private void SpawnCharacterForPlayer(Frame f, PlayerRef player)
    {
        if (playerListPlayers.ContainsKey(player))
            return;
        
        GameObject playerObject = Instantiate(playerListPlayerPrefab, playerListPlayerParent);
        
        Host_PlayerListPlayer characterSelectPlayer = playerObject.GetComponent<Host_PlayerListPlayer>();
        
        characterSelectPlayer.AssignPlayer(f, player);
        
        playerListPlayers.Add(player, characterSelectPlayer);
    }

    private void RemoveCharacterForPlayer(PlayerRef player)
    {
        if (!playerListPlayers.Remove(player, out Host_PlayerListPlayer characterSelectPlayer))
            return;

        Destroy(characterSelectPlayer.gameObject);
    }

    public bool TryGetPlayerClass(PlayerRef player, out AnimalClasses animalClass)
    {
        animalClass = AnimalClasses.None;

        if (playerListPlayers.TryGetValue(player, out var plPlayer))
        {
            animalClass = plPlayer.GetCurrentAnimalClass();
            Debug.Log($"[AVATAR] animalClass is: {animalClass} and it is {animalClass != AnimalClasses.None}");
            return animalClass != AnimalClasses.None;
        }

        return false;
    }

    public bool TryGetOpenPlayerSpeechBubble(PlayerRef player)
    {
        if (playerListPlayers.TryGetValue(player, out var plPlayer))
        {
            plPlayer.OpenPlayerSpeechBubble();
            return true;
        }

        return false;
    }

    public bool TryGetClosePlayerSpeechBubble(PlayerRef player)
    {
        if (playerListPlayers.TryGetValue(player, out var plPlayer))
        {
            plPlayer.ClosePlayerSpeechBubble();
            return true;
        }

        return false;
    }


    #endregion
}
