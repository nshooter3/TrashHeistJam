using System;
using System.Collections;
using System.Collections.Generic;

using Quantum;

using Photon.Deterministic;

using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;

using DG.Tweening;

using SomethingSpecial.TrashHeist;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using Devhouse.Tools.Profiles.Color;
using Devhouse.Tools.UI.Modals;

public class MinigameTriggerBase : DevhouseQuantumCallbacks
{
    #region Data Structures

    [Serializable]
    public class MinigameUIPair
    {
        public GameObject largerSectionObj;
        public GameObject cornerSectionObj;

        public void SetActive(bool active)
        {
            SetLargeActive(active);
            
            SetCornerActive(active);
        }

        public void SetLargeActive(bool active)
        {
            if(largerSectionObj)
                largerSectionObj.SetActive(active);
        }

        public void SetCornerActive(bool active)
        {
            if(cornerSectionObj)
                cornerSectionObj.SetActive(active);
        }
    }

    #endregion
    
    #region Variables
    
    [Title("Base Trigger Settings")]
    
    [SerializeField]
    private CinemachineCamera minigameCamera;
    

    [SerializeField, FoldoutGroup("Player Movement")] 
    private bool holdPlayer;
    
    [SerializeField, FoldoutGroup("Player Movement")] 
    private bool flipPlayerDirectionOnContinuePlayback;
    
    
    [SerializeField, Range(0, 1), FoldoutGroup("Minigames")] 
    private float chanceToTriggerMinigame;

    [SerializeField, FoldoutGroup("Minigames")]
    private List<TrashHeistMinigame> availableMinigames;
    
    
    [SerializeField, FoldoutGroup("Timings")]
    private float camMoveDelay;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float timeToHoldResults;
    
    
    [SerializeField, FoldoutGroup("UI")] 
    private BasicModal minigameUI;
    
    
    [SerializeField, FoldoutGroup("UI/Timer")] 
    private TextMeshProUGUI timerText;
    
    [SerializeField, FoldoutGroup("UI/Timer")] 
    private string timerPrefix;
    
    [SerializeField, FoldoutGroup("UI/Timer")] 
    private string timerPostfix;
    
    
    [SerializeField, FoldoutGroup("UI/Instruction")] 
    protected GameObject instructionScreen;
    
    
    [SerializeField, FoldoutGroup("UI/Countdown")] 
    protected GameObject countdownScreen;
    
    [SerializeField, FoldoutGroup("UI/Countdown")] 
    private TextMeshProUGUI countdownText;

    [SerializeField, FoldoutGroup("UI/Countdown")]
    private int framesLeftToShowGo = 45;
    
    
    [SerializeField, FoldoutGroup("UI/Playing")] 
    protected GameObject playingScreen;
    
    
    [SerializeField, FoldoutGroup("UI/Win")] 
    protected GameObject groupWinScreen;
    
    [SerializeField, FoldoutGroup("UI/Win")] 
    private PlayerAvatar winAvatar;

    [SerializeField, FoldoutGroup("UI/Win")] 
    private Image winAvatarBackground;
    
    [SerializeField, FoldoutGroup("UI/Win")] 
    private TextMeshProUGUI winTitle;
    
    [SerializeField, FoldoutGroup("UI/Win")] 
    private string winTitlePrefix;
    
    [SerializeField, FoldoutGroup("UI/Win")] 
    private string winTitleMidfix;
    
    [SerializeField, FoldoutGroup("UI/Win")] 
    private string winTitlePostfix;
    
    
    [SerializeField, FoldoutGroup("UI/Fail")] 
    protected GameObject groupFailScreen;
    
    
    [SerializeField, FoldoutGroup("Star")] 
    private Host_WorldStar star;

    [SerializeField, FoldoutGroup("Star")] 
    private GameObject starToScale;

    [SerializeField, FoldoutGroup("Star")] 
    private Vector3 starEndScale;

    [SerializeField, FoldoutGroup("Star")] 
    private float starScaleDuration;

    [SerializeField, FoldoutGroup("Star")] 
    private Ease starScaleEase;
    
    [SerializeField, FoldoutGroup("Star")]
    private float starMoveDuration;
    
    [SerializeField, FoldoutGroup("Star")] 
    private float starScaleDelay;


    [SerializeField, FoldoutGroup("Audio")]
    private THAudioSO introVO;
    
    [SerializeField, FoldoutGroup("Audio")]
    private THAudioSO exitVO;
    
    [SerializeField, FoldoutGroup("Audio")]
    private THAudioSO countdownTickSFX;
    
    [SerializeField, FoldoutGroup("Audio")]
    private THAudioSO countdownGoSFX;
    
    
    [Title("Base Trigger Preview")]
    
    [SerializeField, ReadOnly]
    protected bool waitingForQuantumResponse;
    
    
    [SerializeField, ReadOnly]
    protected bool hasBeenTriggered;
    
    [SerializeField, ReadOnly]
    protected bool hasBeenCompleted;
    
    
    [SerializeField, ReadOnly]
    protected Host_SpawnedAnimal heldPlayer;
    
    [SerializeField, ReadOnly]
    protected Vector3 heldVelocity;
    

    [SerializeField, ReadOnly] 
    private int lastTimerSeconds = 99;
    
    [SerializeField, ReadOnly] 
    private bool canPlayGoSFX;
    
    [SerializeField, ReadOnly] 
    private bool hasPlayedGoSFX;
    
    #endregion
    
    #region Unity Methods

    private void Start()
    {
        minigameCamera.transform.parent = transform.parent;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        
        QuantumEvent.Subscribe<EventOnPlaybackTurn>(this, Quantum_OnPlaybackTurn);
        QuantumEvent.Subscribe<EventOnMinigameCountdownStart>(this, Quantum_OnMinigameCountdownStart);
        QuantumEvent.Subscribe<EventOnMinigameStartPlay>(this, Quantum_OnMinigameStartPlay);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    
    #region Quantum Callbacks

    private void Quantum_OnPlaybackTurn(EventOnPlaybackTurn callback)
    {
        hasBeenTriggered = false;
    }
    
    private void Quantum_OnMinigameCountdownStart(EventOnMinigameCountdownStart callback)
    {
        countdownScreen.SetActive(true);
        
        instructionScreen.SetActive(false);
        playingScreen.SetActive(false);
        groupWinScreen.SetActive(false);
        groupFailScreen.SetActive(false);
    }
    
    private void Quantum_OnMinigameStartPlay(EventOnMinigameStartPlay callback)
    {
        playingScreen.SetActive(true);
        
        instructionScreen.SetActive(false);
        countdownScreen.SetActive(false);
        groupWinScreen.SetActive(false);
        groupFailScreen.SetActive(false);
    }

    #endregion
    
    #region Core Methods

    public override void OnUpdateView(QuantumGame game)
    {
        Frame f = game.Frames.Verified;
        
        UpdateCountdownUI(f);
        UpdateTimerUI(f);
    }

    public virtual bool TryTriggerMinigame(Host_SpawnedAnimal triggeringPlayer)
    {
        if (!Host_AnimalSpawner.Instance.TryGetLastLaunchedAnimal(out Host_SpawnedAnimal lastLaunchedAnimal))
            return false;
        
        if (lastLaunchedAnimal != triggeringPlayer)
            return false;
        
        if(hasBeenTriggered)
            return false;
        
        if (hasBeenCompleted)
            return false;
        
        if(!AreMinigamesActive())
            return false;

        if (InMinigame())
            return false;
        
        float chance = Random.Range(0f, 1f);

        if (chance > chanceToTriggerMinigame)
            return false;
        
        hasBeenTriggered = true;
        
        TrashHeistCommandDispatcher.SendTriggerMinigameCommand(triggeringPlayer.Player, AvailableMinigamesAsIntList().ToArray());
        
        if(holdPlayer)
            StopPlayerPlayback(triggeringPlayer);
        
        Log($"Minigame Triggered");
        
        //mark this trigger as being used
        waitingForQuantumResponse = true;
        
        TrashHeistAudioController.Instance.PlayAudio(introVO, 0f, 1f);

        hasPlayedGoSFX = false;
        canPlayGoSFX = false;

        return true;
    }

    protected virtual IEnumerator ZoomCameraAndShowUI(EventOnMinigameStarted callback)
    {
        instructionScreen.SetActive(true);
        
        countdownScreen.SetActive(false);
        playingScreen.SetActive(false);
        groupWinScreen.SetActive(false);
        groupFailScreen.SetActive(false);
        
        minigameCamera.Lens.NearClipPlane = -100f;
        Host_CameraController.Instance.SwitchCameraPriority(minigameCamera);

        yield return new WaitForSecondsRealtime(camMoveDelay);

        Host_PlayerListController.Instance.CloseModal(false);
        
        //actually open minigame ui
        minigameUI.OpenModal(false); 
    }

    protected virtual IEnumerator Fail()
    {
        groupFailScreen.SetActive(true);
        
        playingScreen.SetActive(false);
        
        yield return new WaitForSecondsRealtime(timeToHoldResults/2);
        
        TrashHeistAudioController.Instance.PlayAudio(exitVO, 0f, 1f);
        
        yield return new WaitForSecondsRealtime(timeToHoldResults/2);

        minigameUI.CloseModal(false);
        
        Host_PlayerListController.Instance.OpenModal(false);
        
        //back to regular gameplay view here
        
        if (heldVelocity.magnitude > Host_AnimalSpawner.Instance.AnimalDataSO.velocityToEndTurnPlayback)
        {
            Host_CameraController.Instance.CameraFollowTarget(heldPlayer.gameObject);
            yield return new WaitForSecondsRealtime(0.5f);
        }
        
        ContinuePlayerPlayback(true);
    }
    
    protected virtual IEnumerator Succeed(PlayerRef winner, FP winningScore)
    {
        yield return TaskRoutine.Start(ShowResultsAndCloseUI(winner, winningScore)).Await();

        yield return TaskRoutine.Start(ZoomOutAndGiveStarToWinner(winner)).Await();
    }
    
    protected virtual IEnumerator ShowResultsAndCloseUI(PlayerRef winner, FP winningScore)
    {
        UpdateAvatarToPlayer(winAvatar, winAvatarBackground, winner, EmotionType.Evil);
        
        winTitle.text = $"{winTitlePrefix}{QuantumHelper.GetPlayerNickname(winner)}{winTitleMidfix}{winningScore.AsInt}{winTitlePostfix}";
        
        groupWinScreen.SetActive(true);
        
        playingScreen.SetActive(false);
        
        yield return new WaitForSecondsRealtime(timeToHoldResults/2);
        
        TrashHeistAudioController.Instance.PlayAudio(exitVO, 0f, 1f);
        
        yield return new WaitForSecondsRealtime(timeToHoldResults/2);

        yield return new WaitForSecondsRealtime(2f);
        
        minigameUI.CloseModal(false);
        
        Host_PlayerListController.Instance.OpenModal(false);
    }

    protected virtual IEnumerator ZoomOutAndGiveStarToWinner(PlayerRef winner)
    {
        // make star visible
        star.gameObject.SetActive(true);
        starToScale.SetActive(true);
        starToScale.transform.localScale = Vector3.one * 1.2f;

        yield return new WaitForSecondsRealtime(0.5f);

        Host_CameraController.Instance.GoToDefaultCamera();

        yield return new WaitForSecondsRealtime(1f);

        if (!Host_AnimalSpawner.Instance.TryGetAnimalForPlayer(winner, out Host_SpawnedAnimal winningAnimal))
            yield break;

        //StartCoroutine(TrashHeistBackgroundAudio.Instance.PauseBackgroundAndPlayOneShot("COLLECTSTAR2", 6f));
        TrashHeistAudioController.Instance.PlayAudio("COLLECTSTAR2", 0f, 1f);

        //star come out of camera, give to player
        starToScale.transform.DOScale(starEndScale, starScaleDuration).OnComplete(() => star.MoveToObject(winningAnimal.gameObject, 4f));

        yield return new WaitForSecondsRealtime(starScaleDuration);
        
        yield return new WaitForSecondsRealtime(starMoveDuration);

        starToScale.SetActive(false);

        //we no longer award any stars so these are set to zero
        TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(winner, 0, false, true, false);
        Host_MissionResultsTracker.Instance?.Add(winner, ScoreType.Minigame, 0);
        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(winner, EmotionType.Happy);

        winningAnimal.GrantRainbowShotForNextTurn();
        StartCoroutine(DelayedShowItemUI(winningAnimal.Player));

        yield return new WaitForSeconds(Host_PlaybackController.Instance.timeToShowItemUI + 1.5f);

        if (heldVelocity.magnitude > Host_AnimalSpawner.Instance.AnimalDataSO.velocityToEndTurnPlayback)
        {
            Host_CameraController.Instance.CameraFollowTarget(heldPlayer.gameObject);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        ContinuePlayerPlayback();
    }

    private IEnumerator DelayedShowItemUI(PlayerRef player)
    {
        yield return new WaitForSeconds(1f);

        if (Host_PlaybackController.Instance != null)
        {
            //TODO make this award a random item and not only rainbow shot
            Host_PlaybackController.Instance.HandleRainbowItemActivation(player);
            //Host_PlaybackController.Instance.HandleItemActivation(player);
        }
    }

    #endregion

    #region Helpers

    protected bool AreMinigamesActive()
    {
        Frame f = QuantumHelper.LatestVerifiedFrame;
        
        if (!f.TryGetSingleton(out MinigameManagerSystemData sysData))
            return false;
            
        if (!f.TryFindAsset(sysData.dataAsset, out MinigameManagerData managerData))
            return false;

        return managerData.canTriggerMinigames;
    }

    protected bool InMinigame()
    {
        Frame f = QuantumHelper.LatestVerifiedFrame;
        
        if (!f.TryGetSingleton(out MinigameManagerSystemData sysData))
            return false;
        
        return sysData.inMinigame;
    }

    private List<int> AvailableMinigamesAsIntList()
    {
        List<int> intList = new List<int>();
        foreach (TrashHeistMinigame mg in availableMinigames)
        {
            intList.Add((int)mg);
        }
        return intList;
    }
    
    protected void StopPlayerPlayback(Host_SpawnedAnimal interactingAnimal)
    {
        interactingAnimal.SetInMinigame(true);
        
        heldPlayer = interactingAnimal;
        heldVelocity = interactingAnimal.Rigidbody.linearVelocity;
        interactingAnimal.Rigidbody.linearVelocity = Vector3.zero;
        heldPlayer.Rigidbody.isKinematic = true;
    }

    protected void ContinuePlayerPlayback(bool flipDirection = false)
    {
        if (!heldPlayer)
            return;
        
        heldPlayer.Rigidbody.isKinematic = false;
        
        TaskRoutine.Start(ResumeMovement(flipDirection && flipPlayerDirectionOnContinuePlayback));
    }

    private IEnumerator ResumeMovement(bool flipDirection)
    {
        yield return new WaitForEndOfFrame();
        
        heldPlayer.Rigidbody.linearVelocity = flipDirection ? -heldVelocity : heldVelocity;
        
        heldPlayer.SetInMinigame(false);
        
        heldPlayer = null;
        heldVelocity = Vector3.zero;
    }
    
    private void UpdateTimerUI(Frame f)
    {
        if (!f.TryGetSingleton(out MinigameManagerSystemData mmSysData))
            return;

        if (!mmSysData.inMinigame)
            return;

        if (!mmSysData.currentMinigame.timedMinigame)
        {
            timerText.gameObject.SetActive(false);
            return;
        }

        FP timeLeft = mmSysData.currentMinigame.minigameTimer.RemainingSeconds(f);
        
        TimeSpan time = TimeSpan.FromSeconds(timeLeft.AsFloat);

        timerText.text = $"{timerPrefix}{time.Seconds}{timerPostfix}";
    }
    
    private void UpdateCountdownUI(Frame f)
    {
        if (!f.TryGetSingleton(out MinigameManagerSystemData mmSysData))
            return;

        if (!mmSysData.inMinigame)
            return;

        FP timeLeft = mmSysData.currentMinigame.countdownTimer.RemainingSeconds(f);
        int framesLeft = mmSysData.currentMinigame.countdownTimer.RemainingFrames(f);
        
        TimeSpan time = TimeSpan.FromSeconds(timeLeft.AsFloat);

        int adjustedTime = time.Seconds;

        if (lastTimerSeconds != adjustedTime)
        {
            if (adjustedTime > 0)
            {
                countdownText.text = $"{adjustedTime}";
                TrashHeistAudioController.Instance.PlayAudio(countdownTickSFX, 0f, 1f);
                canPlayGoSFX = true;
            }
            
            lastTimerSeconds = adjustedTime;
        }
        
        if (canPlayGoSFX && framesLeft <= framesLeftToShowGo && !hasPlayedGoSFX)
        {
            countdownText.text = "GO!";
            TrashHeistAudioController.Instance.PlayAudio(countdownGoSFX, 0f, 1f);
            hasPlayedGoSFX = true;
        }
    }
    
    private void UpdateAvatarToPlayer(PlayerAvatar avatar, Image background, PlayerRef player, EmotionType emotion, bool isFail = false)
    {
        avatar.AssignPlayer(player);
        avatar.MatchAvatarColorToAssignedPlayer();
        
        ColorBackgroundToPlayer(background, player, isFail);

        Frame f = QuantumHelper.LatestVerifiedFrame;
        
        if(!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
        {
            ConsoleLog.LogError($"Unable to get turn manager system data, cannot match player avatar.");
            return;
        }
        
        AnimalClasses aClass = tmSysData.GetPlayerClass(f, player);

        if (aClass == AnimalClasses.None)
            return;
        
        avatar.MatchAvatarIconToClass(aClass);
        avatar.SwitchToDefaultAvatar(force:true);
        
        avatar.ApplyEmotions(emotion, false);
    }

    private void ColorBackgroundToPlayer(Image background, PlayerRef player, bool isFail = false)
    {
        if (!THColorPalette.TryGetDefaultTheme(out THColorPalette palette))
        {
            ConsoleLog.LogError($"Could not get TH color palette, background will not change color");
            return;
        }
        
        if (!palette.TryGetPlayerColor(player, out SmartColor color))
        {
            ConsoleLog.LogError($"Unable to get player color for player: {player}, background will not change color");
            return;
        }
        
        background.color = isFail ? Color.red : color.Color;
    }

    #endregion
}
