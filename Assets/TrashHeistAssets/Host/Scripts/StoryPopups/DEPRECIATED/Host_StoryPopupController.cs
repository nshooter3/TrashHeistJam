using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Video;

using Sirenix.OdinInspector;

using DG.Tweening;

using Devhouse.Tools.Coroutines.TaskRoutines;

public class Host_StoryPopupController : DevhouseBasicModal
{
    #region Data Structures

    [Serializable]
    public class PopupVideo
    {
        public VideoPlayer videoPlayer;
        public CanvasGroup canvasGroup;
    }

    #endregion
    #region Variables

    [Title("Settings")] 
    
    [SerializeField] 
    private Host_CinematicDataSO cinematicData;

    [SerializeField] 
    private PopupVideo topVideo;
    
    [SerializeField] 
    private PopupVideo bottomVideo;
    
    [SerializeField]
    private Vector3 cameraOffsetToApply;
    
    [SerializeField] 
    private float openDelay;

    [SerializeField] 
    private float modalTransitionDelay;

    //[SerializeField] 
    //private float preFirstVideoDelay;

    [SerializeField] 
    private float timeToFadeVideo;
    
    [SerializeField] 
    private Ease videoFadeEase;

    [Header("Letterbox")]

    [SerializeField]
    private GameObject letterBox;

    [SerializeField] private bool enableLetterbox = true;

    public bool IsLetterboxActive => letterBox != null && letterBox.activeSelf;

    [Title("Preview")] 
    
    [SerializeField, ReadOnly]
    private bool showingStory;

    [SerializeField, ReadOnly] 
    private Host_StoryPopupData currentStoryBeat;

    [SerializeField, ReadOnly] 
    private HashSet<THStoryPopups> shownPopups = new();

    [FoldoutGroup("Singleton")]
    public static Host_StoryPopupController Instance;
    
    [FoldoutGroup("Singleton")]
    public bool useDDOL;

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

        if (useDDOL)
            DontDestroyOnLoad(gameObject);
    }
    
    private void OnEnable()
    {
        bottomVideo.videoPlayer.loopPointReached += OnVideoComplete;
    }

    private void OnDisable()
    {
        bottomVideo.videoPlayer.loopPointReached -= OnVideoComplete;
    }

    #endregion
    #region Core Methods

    public bool CanPlayPopup(THStoryPopups story)
    {
        if (!cinematicData.TryGetStoryPopupFromID(story, out Host_StoryPopupData data))
            return false;

        HashSet<THStoryPopups> neededPopups = data.popupsRequiredBeforeThis.Except(shownPopups).ToHashSet();
        
        // Log($"required popups: {string.Join(" ", data.popupsRequiredBeforeThis)}" +
        //     $"\n shown popups: {string.Join(" ", shownPopups)}" +
        //     $"\n except set: {string.Join(" ", neededPopups)}");
        
        return neededPopups.Count <= 0;
    }

    [Button("Play Popup")]
    public void PlayStoryPopup(THStoryPopups story)
    {
        //get data
        if (!cinematicData.TryGetStoryPopupFromID(story, out Host_StoryPopupData data))
            return;
        
        currentStoryBeat = data;
        
        shownPopups.Add(story);

        TaskRoutine.Start(PrepareVideosAndPlay);
    }
    
    private IEnumerator PrepareVideosAndPlay()
    {
        if(!currentStoryBeat.topVideo || !currentStoryBeat.bottomVideo)
            yield break;

        //assign to video players
        topVideo.videoPlayer.clip = currentStoryBeat.topVideo;
        bottomVideo.videoPlayer.clip = currentStoryBeat.bottomVideo;
        
        topVideo.videoPlayer.Prepare();
        bottomVideo.videoPlayer.Prepare();
        
        while(!topVideo.videoPlayer.isPrepared || !bottomVideo.videoPlayer.isPrepared)
            yield return null;
        
        //camera offset
        Host_CameraController.Instance.ApplyCameraOffsetToFollowCamera(cameraOffsetToApply);
        
        yield return new WaitForSeconds(openDelay);
        
        Host_PlayerListController.Instance.CloseModal(false);
        
        //popup frame
        OpenModal(false);
        
        //wait for modal open
        yield return new WaitForSecondsRealtime(modalTransitionDelay);
        
        TaskRoutine.Start(HandlePopupOpen());
    }

    private IEnumerator HandlePopupOpen()
    {
        //delay
        yield return new WaitForSecondsRealtime(currentStoryBeat.firstVideoStartDelay);

        //play first video
        topVideo.videoPlayer.Play();
        
        //tween in canvas group
        topVideo.canvasGroup.DOFade(0, timeToFadeVideo).SetEase(videoFadeEase);

        //delay
        yield return new WaitForSecondsRealtime(currentStoryBeat.delayBetweenVideos);

        //play second video
        bottomVideo.videoPlayer.Play();
        
        //tween in canvas group
        bottomVideo.canvasGroup.DOFade(0, timeToFadeVideo).SetEase(videoFadeEase);
    }
    
    private void OnVideoComplete(VideoPlayer player)
    {
        TaskRoutine.Start(HandlePopupClose);
    }

    private IEnumerator HandlePopupClose()
    {
        yield return new WaitForSecondsRealtime(currentStoryBeat.timeToHoldEndPopup);
        
        //on end, close all
        CloseModal(false);
        
        yield return new WaitForSecondsRealtime(modalTransitionDelay);

        //reset for next popup
        ResetPopup();
        
        Host_PlayerListController.Instance.OpenModal(false);
    }

    private void ResetPopup()
    {
        Host_CameraController.Instance.RevertFollowCameraOffset();
        
        currentStoryBeat = null;
        
        topVideo.canvasGroup.alpha = 1;
        bottomVideo.canvasGroup.alpha = 1;
    }

    public void SetLetterbox(bool on)
    {
        if (!enableLetterbox || letterBox == null)
            return;

        if (on)
        {
            OpenModal(false);
            letterBox.SetActive(true);
        }
        else
        {
            letterBox.SetActive(false);
            if (currentStoryBeat == null)
                CloseModal(false);
        }
    }

    #endregion
    #region Helpers



    #endregion
}
