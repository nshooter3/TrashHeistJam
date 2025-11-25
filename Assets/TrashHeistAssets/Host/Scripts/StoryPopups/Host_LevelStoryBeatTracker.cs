using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Devhouse.Tools.Coroutines.TaskRoutines;
using UnityEngine;
using UnityEngine.Video;

using Sirenix.OdinInspector;

using Devhouse.Tools.Utilities;
using Devhouse.Tools.DataStructures;
using Unity.Cinemachine;

public class Host_LevelStoryBeatTracker : MonoBehaviour
{
    #region Variables

    [Title("Cinematic Data")] 
    public Host_CinematicDataSO cinematicData;

    [Title("Final Story Beat")]
    public int totalBeatsThisLevel;
    public float timeToHoldOnFinalBeat;
    public CinemachineCamera finalBeatCamera;
    public THAudioSO finalBeatAudio;

    [SerializeField] 
    private List<GameObject> arrowsToBeatTriggers;

    [SerializeField, ReadOnly] 
    private HashSet<THStoryPopups> shownPopups = new();

    #endregion
    #region Unity Methods

    private void Start()
    {
        if(arrowsToBeatTriggers != null && arrowsToBeatTriggers.Count >= 1)
            arrowsToBeatTriggers[0].SetActive(true);
    }
    
    #endregion
    #region Core Methods

    public bool CanPlayPopup(THStoryPopups story)
    {
        if (!cinematicData.TryGetStoryPopupFromID(story, out Host_StoryPopupData data))
            return false;

        HashSet<THStoryPopups> neededPopups = data.popupsRequiredBeforeThis.Except(shownPopups).ToHashSet();
        
        Debug.Log($"required popups: {string.Join(" ", data.popupsRequiredBeforeThis)}" +
            $"\n shown popups: {string.Join(" ", shownPopups)}" +
            $"\n except set: {string.Join(" ", neededPopups)}");
        
        return neededPopups.Count <= 0;
    }
    
    public void PlayPopup()
    {
        if (arrowsToBeatTriggers != null && arrowsToBeatTriggers.Count > shownPopups.Count)
            arrowsToBeatTriggers[shownPopups.Count].SetActive(false);
    }

    public void PlayedPopup(THStoryPopups story)
    {
        shownPopups.Add(story);
        
        if(arrowsToBeatTriggers != null && arrowsToBeatTriggers.Count > shownPopups.Count)
            arrowsToBeatTriggers[shownPopups.Count].SetActive(true);
    }

    public IEnumerator TryCameraZoomOnFinalBeat()
    {
        if (shownPopups.Count < totalBeatsThisLevel)
            yield break;

        finalBeatCamera.Lens.NearClipPlane = -100;
        
        //do camera zoom on prop
        Host_CameraController.Instance.SwitchCameraPriority(finalBeatCamera);
        
        TrashHeistAudioController.Instance.PlayAudio(finalBeatAudio, 0f, 1f);
        
        yield return new WaitForSeconds(timeToHoldOnFinalBeat);
    }

    #endregion
    #region Helpers

    [Button("Try Final Beat")]
    private void Debug_TryFinalBeat()
    {
        TaskRoutine.Start(TryCameraZoomOnFinalBeat());
    }

    #endregion
}
