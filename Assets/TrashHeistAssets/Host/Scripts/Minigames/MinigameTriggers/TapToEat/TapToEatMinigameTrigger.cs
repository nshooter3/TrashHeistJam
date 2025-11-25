using System.Collections;

using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using DG.Tweening;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Photon.Deterministic;

public class TapToEatMinigameTrigger : MinigameTriggerBase
{
    #region Variables

    [Title("Tap To Eat Settings")] 
  
    [SerializeField, FoldoutGroup("Food")] 
    private GameObject foodToScale;

    [SerializeField, FoldoutGroup("Food")] 
    private Vector3 foodEndScale;

    [SerializeField, FoldoutGroup("Food")] 
    private float foodScaleDuration;

    [SerializeField, FoldoutGroup("Food")] 
    private Ease foodScaleEase;

    
    //[Title("Preview")] 

    #endregion

    #region Unity Methods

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

        Log($"Tap to Eat Minigame Started");

        TaskRoutine.Start(ZoomCameraAndShowUI(callback));
    }
    
    private void Quantum_OnMinigameFinished(EventOnMinigameFinished callback)
    {
        if (!waitingForQuantumResponse)
            return;

        waitingForQuantumResponse = false;

        Log($"Tap to Eat Minigame Finished");

        if (!callback.success)
        {
            TaskRoutine.Start(Fail);
            return;
        }

        Log($"Tap to Eat Minigame Success");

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
        //pop out food item
        foodToScale.transform.DOScale(foodEndScale, foodScaleDuration);
        
        //yield return new WaitForSecondsRealtime(foodScaleDuration);
        
        TaskRoutine.Start(base.ZoomCameraAndShowUI(callback));
        
        yield return null;
    }

    protected override IEnumerator Fail()
    {
        TaskRoutine.Start(base.Fail);
        
        yield return null;
    }

    private IEnumerator Succeed(PlayerRef winner, FP winningScore)
    {
        yield return TaskRoutine.Start(base.ShowResultsAndCloseUI(winner, winningScore)).Await();
        
        foodToScale.gameObject.SetActive(false);

        yield return TaskRoutine.Start(base.ZoomOutAndGiveStarToWinner(winner)).Await();
    }

    #endregion

    #region Helpers



    #endregion
}
