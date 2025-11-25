using System.Collections;
using System.Collections.Generic;

using Quantum;

using UnityEngine;
using Random = UnityEngine.Random;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;

using DG.Tweening;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using Photon.Deterministic;

public class WallSafeMinigameTrigger : MinigameTriggerBase
{
    #region Variables

    [Title("Wall Safe Settings")] 
    
    [SerializeField] 
    private List<TMP_Text> instructionStickyTexts;
    
    [SerializeField] 
    private List<TMP_Text> uiStickyTexts;

    [SerializeField] 
    private List<TMP_Text> worldStickyTexts;
    

    [SerializeField, FoldoutGroup("Safe")]
    private float openSafeDelay;
    
    [SerializeField, FoldoutGroup("Safe")] 
    private GameObject safeDoorHinge;

    [SerializeField, FoldoutGroup("Safe")] 
    private float safeDoorOpenAngle;

    [SerializeField, FoldoutGroup("Safe")] 
    private float safeDoorOpenDuration;

    [SerializeField, FoldoutGroup("Safe")] 
    private Ease safeDoorOpenEase;

    [Title("Preview")] 

    [SerializeField, ReadOnly] 
    private int correctSticky;

    #endregion

    #region Unity Methods

    private void Start()
    {
        //set stick note numbers
        RandomizeStickyNotesTexts();
        
        correctSticky = Random.Range(0, uiStickyTexts.Count);
    }

    private void OnEnable()
    {
        base.OnEnable();
        
        QuantumEvent.Subscribe<EventOnMinigameStarted>(this, Quantum_OnMinigameStarted);
        QuantumEvent.Subscribe<EventOnMinigameFinished>(this, Quantum_OnMinigameFinished);
    }

    private void OnDisable()
    {
        base.OnDisable();
        
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    
    #region Quantum Callbacks
    
    private void Quantum_OnMinigameStarted(EventOnMinigameStarted callback)
    {
        Log($"Minigame Started");

        if (!waitingForQuantumResponse)
            return;

        Log($"Wall Safe Minigame Started");

        TaskRoutine.Start(ZoomCameraAndShowUI(callback));
    }
    
    private void Quantum_OnMinigameFinished(EventOnMinigameFinished callback)
    {
        if (!waitingForQuantumResponse)
            return;

        waitingForQuantumResponse = false;

        Log($"Wall Safe Minigame Finished");

        if (!callback.success)
        {
            TaskRoutine.Start(Fail);
            return;
        }

        Log($"Wall Safe Minigame Success");

        hasBeenCompleted = true;

        TaskRoutine.Start(Succeed(callback.winningPlayer, callback.winningScore));
    }
    
    #endregion

    #region Core Methods

    [Button("Try Trigger Minigame")]
    public override bool TryTriggerMinigame(Host_SpawnedAnimal triggeringPlayer)
    {
        return base.TryTriggerMinigame(triggeringPlayer);
    }

    protected override IEnumerator ZoomCameraAndShowUI(EventOnMinigameStarted callback)
    {
        Frame f = callback.Game.Frames.Verified;

        if (!f.TryGetSingleton(out MinigameManagerSystemData mmSysData))
            yield break;

        //set correct number
        SetCorrectStickyNote(mmSysData.currentMinigame.minigamePatternToMatch);
        
        TaskRoutine.Start(base.ZoomCameraAndShowUI(callback));
    }

    protected override IEnumerator Fail()
    {
        TaskRoutine.Start(base.Fail);
        
        yield return null;
    }

    private IEnumerator Succeed(PlayerRef winner, FP winningScore)
    {
        yield return TaskRoutine.Start(base.ShowResultsAndCloseUI(winner, winningScore)).Await();
        
        yield return new WaitForSecondsRealtime(openSafeDelay);

        Quaternion endRotation = Quaternion.Euler(0, safeDoorOpenAngle, 0);
        safeDoorHinge.transform.DOLocalRotateQuaternion(endRotation, safeDoorOpenDuration).SetEase(safeDoorOpenEase);
        
        yield return new WaitForSecondsRealtime(safeDoorOpenDuration);
        
        yield return TaskRoutine.Start(base.ZoomOutAndGiveStarToWinner(winner)).Await();
    }

    #endregion

    #region Helpers

    [Button("Open Safe Door")]
    private void OpenSafeDoor()
    {
        safeDoorHinge.transform.DOLocalRotate(new Vector3(0, safeDoorOpenAngle, 0), safeDoorOpenDuration).SetEase(safeDoorOpenEase);
    }
    
    [Button("Reset Safe Door")]
    private void ResetSafeDoor()
    {
        safeDoorHinge.transform.localRotation = Quaternion.Euler(0, 0, 0);
    }

    private void RandomizeStickyNotesTexts()
    {
        foreach (TMP_Text stickyText in instructionStickyTexts)
        {
            stickyText.text = Random.Range(1000, 9999).ToString();
        }
        
        foreach (TMP_Text stickyText in uiStickyTexts)
        {
            stickyText.text = Random.Range(1000, 9999).ToString();
        }
        
        foreach (TMP_Text stickyText in worldStickyTexts)
        {
            stickyText.text = Random.Range(1000, 9999).ToString();
        }
    }

    private void SetCorrectStickyNote(int correctNumber)
    {
        ConsoleLog.Log($"Setting Correct Sticky Note: {correctNumber}");
        
        //int correctUISticky = Random.Range(0, uiStickyTexts.Count);
        //int correctWorldSticky = Random.Range(0, worldStickyTexts.Count);
        
        uiStickyTexts[correctSticky].text = correctNumber.ToString();
        //worldStickyTexts[correctWorldSticky].text = correctNumber.ToString();
    }

    #endregion
}
