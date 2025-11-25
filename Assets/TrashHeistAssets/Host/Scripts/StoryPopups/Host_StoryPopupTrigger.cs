using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

using Sirenix.OdinInspector;
using SomethingSpecial.TrashHeist;

public class Host_StoryPopupTrigger : MonoBehaviour
{
    #region Variables

    [Title("Base Trigger Settings")] 
    
    [SerializeField] 
    private THStoryPopups popupToTrigger;

    [SerializeField]
    protected bool stopAnimalMovementOnTrigger;
    
    [SerializeField]
    protected bool openPopupUI;

    [Title("Base Trigger Preview")] 
    
    [SerializeField, ReadOnly]
    protected bool triggered;
    
    [SerializeField, ReadOnly]
    protected Host_SpawnedAnimal triggeringAnimal;

    public bool IsTriggered => triggered;

    #endregion
    #region Unity Methods

    

    #endregion
    #region Core Methods

    //[Button("Trigger Story Popup")]
    public virtual bool TryTriggerStoryPopup(Host_SpawnedAnimal animalTriggering)
    {
        if (triggered)
            return false;

        if (!Host_StoryPopupController.Instance.CanPlayPopup(popupToTrigger))
            return false;
        
        if(openPopupUI)
            Host_StoryPopupController.Instance.PlayStoryPopup(popupToTrigger);
        
        Host_AnimalSpawner.Instance.FadePlayerNames(false);
        
        triggered = true;

        return true;
    }

    #endregion
    #region Helpers

    #endregion
}
