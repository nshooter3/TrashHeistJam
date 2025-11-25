using System;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using TMPro;

using Devhouse.Tools.UI.Modals;
using Devhouse.Tools.Utilities;
using SomethingSpecial.TrashHeist;

public class Host_TraitorController : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Settings")] 
    
    [SerializeField]
    private float timeToShowTraitorAssigned;
    
    [SerializeField]
    private float timeToPausePlayerOnTraitorRevealed;
    
    [SerializeField, FoldoutGroup("Popup")] 
    private TimedModal traitorRevealedPopup;
    
    [SerializeField, FoldoutGroup("Popup")] 
    private PlayerAvatar stealingPlayerAvatar;
    
    [SerializeField, FoldoutGroup("Popup")] 
    private PlayerAvatar stolenPlayerAvatar;
    
    [SerializeField, FoldoutGroup("Popup")] 
    private TextMeshProUGUI numStarsStolenText;

    [SerializeField, FoldoutGroup("Popup")]
    private GameObject traitorRevealedText;

    [SerializeField, FoldoutGroup("Popup")]
    private GameObject starStolenText;

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private bool traitorAssignedShown;

    [SerializeField, ReadOnly]
    public bool hasTraitorBeenRevealedOnce;

    #endregion
    #region Unity Methods

    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
        
        //QuantumEvent.Subscribe<EventOnTraitorRevealed>(this, Quantum_OnTraitorRevealed);
        
        QuantumEvent.Subscribe<EventOnPlayerStoleObjective>(this, Quantum_OnPlayerStoleObjective);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    #region Quantum Callbacks
    
    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;

        if (!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            return;
        
        switch (callback.newState)
        {
            case TrashHeistGameState.LoadMission:
                traitorAssignedShown = false;
                hasTraitorBeenRevealedOnce = false;
                break;
            
            case TrashHeistGameState.DecideTurn:
                
                // if(tmSysData.IsTraitorActive && !traitorAssignedShown)
                //     HandleTraitorActivation();
                // else
                    Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.DecideTurn);
                
                break;
            
            default:
                break;
        }
    }

    private void Quantum_OnTraitorRevealed(EventOnTraitorRevealed callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        HandleTraitorRevealed(f, callback.traitor, callback.hitPlayer);
    }
    
    private void Quantum_OnPlayerStoleObjective(EventOnPlayerStoleObjective callback)
    {
        Frame f = callback.Game.Frames.Verified;
        
        //HandleTraitorRevealed(f, callback.gainingPlayer, callback.losingPlayer);
    }

    #endregion
    #region Core Methods

    public void HandleTraitorActivation()
    {
        Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.Traitor);
        
        traitorAssignedShown = true;

        TrashHeistAudioController.Instance.PlayAudio("TRAITORACTIVATED", 0, 3f);

        //delay VO 
        float delayBeforeVO = 3f;
        TaskRoutine.Delay(delayBeforeVO, () =>
        {
            TrashHeistAudioController.Instance.PlayAudio("TRAITORREVEALEDVO", 0, 1f);
        });

        TaskRoutine.Delay(timeToShowTraitorAssigned, () =>
        {
            Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.DecideTurn);
            TrashHeistAudioController.Instance.PlayAudio("TRAITORCLEAR", 0, 1f);
        });
    }

    public void HandleTraitorRevealed(Frame f, PlayerRef traitor, PlayerRef hitPlayer)
    {
        AssignTraitorRevealedPopup(f, traitor, hitPlayer);

        if (!Host_AnimalSpawner.Instance.TryGetAnimalForPlayer(traitor, out Host_SpawnedAnimal traitorAnimal))
            return;

        if (!Host_AnimalSpawner.Instance.TryGetAnimalForPlayer(traitor, out Host_SpawnedAnimal hitAnimal))
            return;

        traitorAnimal.SetIsRevealingTraitor(true);
        hitAnimal.SetIsRevealingTraitor(true);
        
        // if (!hasTraitorBeenRevealedOnce)
        // {
        //     traitorRevealedText.SetActive(true);
        //     starStolenText.SetActive(false);
        // }
        // else
        // {
        traitorRevealedText.SetActive(false);
        starStolenText.SetActive(true);
        //}
        
        traitorRevealedPopup.OpenModal(false);

        hasTraitorBeenRevealedOnce = true;

        TrashHeistAudioController.Instance.PlayAudio("TRAITORACTIVATED", 0, 3f);

        TaskRoutine.Delay(timeToPausePlayerOnTraitorRevealed, () => RestorePlayerMovement(traitorAnimal, hitAnimal));
    }

    private void RestorePlayerMovement(Host_SpawnedAnimal traitorAnimal, Host_SpawnedAnimal hitAnimal)
    {
        traitorAnimal.SetIsRevealingTraitor(false);
        hitAnimal.SetIsRevealingTraitor(false);
    }

    #endregion
    #region Helpers

    [Button("Open Revealed Popup")]
    private void TestRevealedPopup(PlayerRef traitor, PlayerRef hitPlayer)
    {
        Frame f = QuantumHelper.LatestVerifiedFrame;
        AssignTraitorRevealedPopup(f, traitor, hitPlayer);
        traitorRevealedPopup.OpenModal(false);
    }

    private void AssignTraitorRevealedPopup(Frame f, PlayerRef traitor, PlayerRef hitPlayer)
    {
        if(!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
        {
            LogError($"Unable to get turn manager system data, cannot match player avatar.");
            return;
        }
        
        AnimalClasses traitorClass = tmSysData.GetPlayerClass(f, traitor);
        AnimalClasses hitClass = tmSysData.GetPlayerClass(f, hitPlayer);

        if (stealingPlayerAvatar)
        {
            stealingPlayerAvatar.AssignPlayer(traitor);
            stealingPlayerAvatar.MatchAvatarColorToAssignedPlayer();
            stealingPlayerAvatar.MatchAvatarIconToClass(traitorClass);
            stealingPlayerAvatar.SwitchToDefaultAvatar(true);
            stealingPlayerAvatar.ApplyEmotions(EmotionType.Evil, false);
        }

        if (stolenPlayerAvatar)
        {
            stolenPlayerAvatar.AssignPlayer(hitPlayer);
            stolenPlayerAvatar.MatchAvatarColorToAssignedPlayer();
            stolenPlayerAvatar.MatchAvatarIconToClass(hitClass);
            stolenPlayerAvatar.SwitchToDefaultAvatar(true);
            stolenPlayerAvatar.ApplyEmotions(EmotionType.Hurt, false);
        }
    }

    #endregion
}
