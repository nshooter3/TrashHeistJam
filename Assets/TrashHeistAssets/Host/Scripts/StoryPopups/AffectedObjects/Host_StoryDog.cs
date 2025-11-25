using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using Unity.Cinemachine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Coroutines.TaskRoutines;

public class Host_StoryDog : MonoBehaviour
{
    #region Variables
    
    [Title("Settings")] 
    
    [SerializeField]
    private Animator animator;
    
    [SerializeField]
    private string sittingStateName;
    
    [SerializeField] 
    private GameObject sitCollider;
    
    [SerializeField]
    private string barkStateName;
    
    [SerializeField] 
    private GameObject barkCollider;
    
    [SerializeField]
    private string walkStateName;

    [SerializeField] 
    private GameObject barkEffect;

    [SerializeField] 
    private float stateTransitionTime;
    
    [Title("Preview")]
    
    #endregion
    #region Unity Methods
    
    #endregion
    #region Core Methods

    [Button("Start Barking")]
    public void StartBarking()
    {
        //animator.Play(barkStateName);
        animator.CrossFadeInFixedTime(barkStateName, stateTransitionTime);
        
        UseBarkCollider();

        StartCoroutine(PlayBarksSequentially());

        barkEffect.SetActive(true);
    }

    private IEnumerator PlayBarksSequentially ()
    {
        string[] barks = { "BARK1", "BARK2", "BARK3", "BARK4", "BARK1", "BARK2", "BARK3" };
        
        yield return new WaitForSeconds(0.5f);

        foreach (var bark in barks)
        {
            TrashHeistAudioController.Instance.PlayAudio(bark, 0, 1f);
            yield return new WaitForSeconds(1f);
        }
    }

    [Button("Stop Bark Effect")]
    public void StopBarkEffect()
    {
        barkEffect.SetActive(false);
    }

    [Button("Stop Barking")]
    public void StopBarking()
    {
        StopBarkEffect();
        
        //animator.Play(sittingStateName);
        animator.CrossFadeInFixedTime(sittingStateName, stateTransitionTime);
        
        UseSitCollider();
    }
    
    [Button("Start Walking")]
    public void StartWalking()
    {
        animator.CrossFadeInFixedTime(walkStateName, stateTransitionTime);
        //animator.Play(walkStateName);
        
        UseBarkCollider();
    }

    [Button("Stop Walking")]
    public void StopWalking()
    {
        animator.CrossFadeInFixedTime(sittingStateName, stateTransitionTime);
        //animator.Play(sittingStateName);
        
        UseSitCollider();
    }

    [Button("Cross Fade In Fixed Time")]
    public void CrossFadeInFixedTime(string toState, float time)
    {
        animator.CrossFadeInFixedTime(toState, time);
    }

    #endregion
    #region Helpers

    private void UseSitCollider()
    {
        sitCollider.SetActive(true);
        barkCollider.SetActive(false);
    }

    private void UseBarkCollider()
    {
        barkCollider.SetActive(true);
        sitCollider.SetActive(false);
    }

    #endregion
}
