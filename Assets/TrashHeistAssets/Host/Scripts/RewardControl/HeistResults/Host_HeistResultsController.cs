using System.Collections;
using Devhouse.Tools.Coroutines.TaskRoutines;
using DG.Tweening;
using Quantum;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ReadOnlyAttribute = Sirenix.OdinInspector.ReadOnlyAttribute;

public class Host_HeistResultsController : DevhouseBasicModal
{
    #region Variables

    [Title("Settings")]

    [SerializeField, FoldoutGroup("Render Area")]
    public Host_WinningPlayerRender_Area renderArea;

    [SerializeField, FoldoutGroup("Stat")]
    public GameObject statScreen;

    [SerializeField, FoldoutGroup("Stat")]
    public TextMeshProUGUI playerTotalNumOfStars;

    [SerializeField, FoldoutGroup("Stat")]
    public TextMeshProUGUI playerHeistNumOfStars;

    [SerializeField, FoldoutGroup("Stat")]
    public TextMeshProUGUI playerMinigameNumOfStars;

    [SerializeField, FoldoutGroup("Stat")]
    public TextMeshProUGUI playerStoryBeatsCollected;

    [SerializeField, FoldoutGroup("Thank You")]
    public Image thankYouScreen;
    
    [SerializeField, FoldoutGroup("Timings")]
    public float animalRoamTime;

    [SerializeField, FoldoutGroup("Timings")]
    public float timeToShowStatScreen;

    [SerializeField, FoldoutGroup("Timings")]
    public float timeToFadeThankYou;
    
    [SerializeField, FoldoutGroup("Timings")]
    public float timeToShowDemoComplete;
    
    [SerializeField, FoldoutGroup("Timings")]
    public float fadeToBlackDelay;

    [Title("Preview")]

    [SerializeField, ReadOnly]
    int totalAllStars = 0;

    [SerializeField, ReadOnly]
    int totalHeistStars = 0;

    [SerializeField, ReadOnly]
    int totalMinigames = 0;

    #endregion
    #region Unity Methods

    protected override void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
            
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    #region Quantum Callbacks

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        if (callback.newState == TrashHeistGameState.HeistResults)
        {
            TaskRoutine.Start(HandleHeistResults());
        }
    }

    #endregion
    #region Core Methods

    public IEnumerator HandleHeistResults()
    {
        Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.HeistResults);
        
        renderArea.SpawnAnimalsInScoreOrder();
        
        yield return new WaitForSeconds(1.5f);
        
        // HEISTEND_START
        TrashHeistAudioController.Instance.PlayAudio("HEISTEND_START", 0f, 1f);
        
        yield return new WaitForSeconds(animalRoamTime);
        
        yield return renderArea.PickupPlayersInScoreOrder();

        // Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.Black);
        //
        // yield return new WaitForSeconds(fadeToBlackDelay);
        StatTracking();

        statScreen.SetActive(true);

        yield return new WaitForSeconds(timeToShowStatScreen);
        
        thankYouScreen.gameObject.SetActive(true);

        thankYouScreen.DOFade(1, timeToFadeThankYou);
        
        yield return new WaitForSeconds(timeToFadeThankYou);
        
        yield return new WaitForSeconds(timeToShowDemoComplete);
        
        HeistResultsCompleted();
    }

    private void HeistResultsCompleted()
    {
        TrashHeistCommandDispatcher.SendHeistResultsSequenceCompleteCommand();
    }

    private void StatTracking()
    {
        Frame f = QuantumHelper.LatestVerifiedFrame;

        if (!f.TryGetSingleton(out ObjectiveManagerSystemData omSysData))
            return;

        if (!f.TryGetSingleton(out StatTrackingManagerSystemData statSysData))
            return;

        var allScores = renderArea.GetCurrentScores();

        int heistStars = 0;

        int minigameCompleted = 0;

        totalHeistStars = statSysData.totalHeistStarsInCurrentHeist;
        totalMinigames = statSysData.totalMinigamesInCurrentHeist;

        foreach (var score in allScores)
        {
            totalAllStars += omSysData.GetTotalObjectivesForPlayer(score.player);
            heistStars += statSysData.GetHeistStarsCollected(score.player);
            minigameCompleted += statSysData.GetMinigamesCompleted(score.player);
        }

        // assign to UI
        playerTotalNumOfStars.text = $"x{totalAllStars}";

        playerHeistNumOfStars.text = $"{heistStars}";

        playerMinigameNumOfStars.text = $"{minigameCompleted}";

        Debug.Log($"[STAT] total heist star: {totalHeistStars}");
        Debug.Log($"[STAT] total minigame: {totalMinigames}");
    }

    #endregion
    #region Helpers
    
    
    
    #endregion
}
