using System.Collections;

using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;
using Photon.Deterministic;

public class ScratchCameraMinigameTrigger : MinigameTriggerBase
{
    #region Variables

    [Title("Wall Safe Settings")] 
    
    [SerializeField, FoldoutGroup("Zone")] 
    private GameObject zoneArt;
    
    [SerializeField, FoldoutGroup("Zone")] 
    private GameObject coneArt;
    
    [SerializeField, FoldoutGroup("Zone")] 
    private GameObject zoneCenter;
    

    [SerializeField, FoldoutGroup("Timings")]
    private float zoneArtDisableDelay;
    
    [SerializeField, FoldoutGroup("Timings")]
    private float postZoneArtDisableDelay;
    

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

        Log($"Scratch Camera Minigame Started");

        TaskRoutine.Start(ZoomCameraAndShowUI(callback));
    }
    
    private void Quantum_OnMinigameFinished(EventOnMinigameFinished callback)
    {
        if (!waitingForQuantumResponse)
            return;

        waitingForQuantumResponse = false;

        Log($"Scratch Camera Minigame Finished");

        if (!callback.success)
        {
            TaskRoutine.Start(Fail);
            return;
        }

        Log($"Scratch Camera Minigame Success");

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

    [Button("Debug Start Minigame")]
    protected override IEnumerator ZoomCameraAndShowUI(EventOnMinigameStarted callback)
    {
        TaskRoutine.Start(base.ZoomCameraAndShowUI(callback));

        yield break;
    }

    protected override IEnumerator Fail()
    {
        TaskRoutine.Start(base.Fail);
        
        yield return null;
    }

    protected override IEnumerator Succeed(PlayerRef winner, FP winningScore)
    {
        yield return TaskRoutine.Start(base.ShowResultsAndCloseUI(winner, winningScore)).Await();

        yield return new WaitForSecondsRealtime(zoneArtDisableDelay);

        if (zoneArt)
            zoneArt.SetActive(false);

        if (coneArt)
            coneArt.SetActive(false);

        yield return new WaitForSecondsRealtime(postZoneArtDisableDelay);

        yield return TaskRoutine.Start(base.ZoomOutAndGiveStarToWinner(winner)).Await();
    }

    #endregion

    #region Helpers



    #endregion
}
