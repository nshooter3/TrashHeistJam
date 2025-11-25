using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;
using Sirenix.OdinInspector;

[Serializable]
public class StoryBeat
{
    public string Name;

    public UnityEvent OnStart;

    [Tooltip("If set, the camera will follow/lock to this target when the beat starts.")]
    public Transform CameraTarget;

    [LabelText("Use Default Camera if No Target")]
    [Tooltip("If no Camera Target is set, switch back to the default camera at this beat.")]
    public bool UseDefaultCameraIfNoTarget = true;

    //>= 0 => follow CameraFocus for this many seconds then auto return to default
    //< 0 => hold until another beat (or sequence end) changes the camera
    [LabelText("How Long to Follow Target")]
    [Tooltip("Seconds to follow the Camera Target. Set to -1 to hold until another beat (or the sequence) changes the camera.")]
    [SuffixLabel("sec", true)]
    public float CameraFollowDuration = -1f;

    [LabelText("Delay Before This Beat")]
    [Tooltip("Wait this long before starting this beat.")]
    [SuffixLabel("sec", true)]
    [MinValue(0f)]
    public float StartDelay = 0f;

    [LabelText("Story Music (Audio ID)")]
    [Tooltip("Optional. If set, this track plays while focused on this beat. Background music is paused until focus ends.")]
    public string StoryAudioID = "";
}

public class Host_StorySequence : MonoBehaviour
{
    [Header("Sequence")]
    [SerializeField]
    private List<StoryBeat> beats = new();

    [Header("Timing")]
    [SerializeField, LabelText("Minimum Sequence Duration")]
    [Tooltip("Even if all beats finish early, the sequence will not complete before this time. Set 0 for no minimum.")]
    [SuffixLabel("sec", true)]
    private float minSequenceDuration = 0f;

    [SerializeField, LabelText("Safety Timeout")]
    [Tooltip("If the sequence somehow never finishes, force complete after this time. Set 0 or less to disable.")]
    [SuffixLabel("sec", true)]
    private float maxSequenceDurations = 30f;

    [Header("Cinematics")]
    [SerializeField, LabelText("Show Letterbox While Focused")]
    private bool useCinematicLetterbox = true;

    [Header("Behavior")]
    [SerializeField]
    private bool useUnscaledTime = true;

    [SerializeField, LabelText("Release Controls When Camera Returns To Default")]
    private bool releaseControlsOnDefaultCamera = true;

    [SerializeField] 
    private bool sendCameraToDefaultAtStart = true;

    [SerializeField] 
    private bool returnCameraToActiveAnimal = true;

    [Header("Audio")]
    [SerializeField, LabelText("Control Music On Focus")]
    private bool controlMusicOnFocus = true;

    [SerializeField, LabelText("Default Story Music (Audio ID)")]
    private string defaultStoryAudioID = "";

    int activeCinematicToken = 0;

    [Header("Events")]
    public UnityEvent OnSequenceStarted;

    public UnityEvent OnSequenceCompleted;

    public bool IsRunning { get; private set; }
    public float TotalDuration => beats != null && beats.Count > 0
        ? beats.Max(b => Mathf.Max(0f, b.StartDelay)) : 0f;

    //cached active animal freeze state
    Host_SpawnedAnimal activeAnimal;
    Vector3 savedLinearVel;
    Vector3 savedAngularVel;
    bool savedKinematic;

    Coroutine runner;

    //track per beat routines for cancel/cleanup
    readonly List<Coroutine> beatRoutines = new();
    int pendingBeats = 0;

    //camera change token to avoid stale delayed resets
    int cameraEpoch = 0;

    int lastAudioEpoch = -1;

    bool controlsFrozen;

    [ContextMenu("Play"), Button("Run Sequence")]
    public void Play()
    {
        if (IsRunning) 
            return;

        runner = StartCoroutine(RunSequence());
    }

    private void OnDisable()
    {
        StopCinematicAudioIfAny();
    }

    private void OnDestroy()
    {
        StopCinematicAudioIfAny();
    }

    [ContextMenu("Cancel")]
    public void Cancel()
    {
        if (!IsRunning) return;

        //stop main runner
        if (runner != null)
        {
            StopCoroutine(runner);
            runner = null;
        }

        //stop any scheduled beats
        foreach (var r in beatRoutines)
            if (r != null) StopCoroutine(r);
        beatRoutines.Clear();
        pendingBeats = 0;

        //release player/camera gate
        SafeUnfreezeAndRelease();

        if (useCinematicLetterbox)
            Host_StoryPopupController.Instance?.SetLetterbox(false);

        StopCinematicAudioIfAny();

        IsRunning = false;
    }

    IEnumerator RunSequence()
    {
        IsRunning = true;
        OnSequenceStarted?.Invoke();

        //find the animal whose turn is currently playing back
        activeAnimal = FindObjectsByType<Host_SpawnedAnimal>(FindObjectsSortMode.None)
            .FirstOrDefault(a => a.InPlayback);

        //gate EOT so the turnmanager waits for this sequence
        if (activeAnimal)
            activeAnimal.AddEndOfTurnInteraction();

        //freeze player + lock camera
        SafeFreezeAndLock();

        if (sendCameraToDefaultAtStart)
        {
            cameraEpoch++;
            Host_CameraController.Instance.GoToDefaultCamera();
            if (useCinematicLetterbox)
                Host_StoryPopupController.Instance?.SetLetterbox(false);
        }

        pendingBeats = beats?.Count ?? 0;
        beatRoutines.Clear();

        //start all beats
        if (pendingBeats > 0)
        {
            foreach (var beat in beats)
            {
                var r = StartCoroutine(PlayBeatAfterDelay(beat));
                beatRoutines.Add(r);
            }
        }

        float startTime = useUnscaledTime ? Time.unscaledTime : Time.time;

        if (pendingBeats > 0)
        {
            //wait for beats to finish and minimum time, bail on timeout
            while (true)
            {
                bool beatsDone = pendingBeats <= 0;
                float now = useUnscaledTime ? Time.unscaledTime : Time.time;
                float elapsed = now - startTime;

                bool minMet = elapsed >= minSequenceDuration;
                bool timedOut = maxSequenceDurations > 0f && elapsed >= maxSequenceDurations;

                if ((beatsDone && minMet) || timedOut)
                    break;

                yield return null;
            }
        }
        else
        {
            //no beats still honor min/max timing
            float now = useUnscaledTime ? Time.unscaledTime : Time.time;
            float elapsed = now - startTime;
            while ((elapsed < minSequenceDuration) && !(maxSequenceDurations > 0f && elapsed >= maxSequenceDurations))
            {
                yield return null;
                now = useUnscaledTime ? Time.unscaledTime : Time.time;
                elapsed = now - startTime;
            }
        }

        //release camera + player
        if (returnCameraToActiveAnimal && activeAnimal)
        {
            cameraEpoch++;
            Host_CameraController.Instance.CameraFollowTarget(activeAnimal.gameObject);
            if (useCinematicLetterbox)
                Host_StoryPopupController.Instance?.SetLetterbox(false);
            yield return new WaitForSecondsRealtime(0.35f);
        }
        else
        {
            cameraEpoch++;
            Host_CameraController.Instance.GoToDefaultCamera();
            if (useCinematicLetterbox)
                Host_StoryPopupController.Instance?.SetLetterbox(false);
        }

        StopCinematicAudioIfAny();
        SafeUnfreezeAndRelease();
        beatRoutines.Clear();
        OnSequenceCompleted?.Invoke();
        IsRunning = false;
        runner = null;
    }

    IEnumerator PlayBeatAfterDelay(StoryBeat beat)
    {
        float delay = Mathf.Max(0f, beat?.StartDelay ?? 0f);

        if (delay > 0f)
        {
            if (useUnscaledTime)
                yield return new WaitForSecondsRealtime(delay);
            else
                yield return new WaitForSeconds(delay);
        }
        //else: no yield => zero delay beats all fire at once this frame

        if (!IsRunning)
        {
            pendingBeats--;
            yield break;
        }

        //fire the beat safely
        try { beat?.OnStart?.Invoke(); }
        catch (Exception e) { Debug.LogException(e); }

        if (beat != null)
        {
            if (beat.CameraTarget != null)
            {
                //focus the target now
                cameraEpoch++;
                Host_CameraController.Instance.CameraFollowTarget(beat.CameraTarget.gameObject);

                //enable cinematic letterbox
                if (useCinematicLetterbox)
                    Host_StoryPopupController.Instance?.SetLetterbox(true);

                StartCinematicAudioForBeat(beat);

                //timed reset to default
                if (beat.CameraFollowDuration >= 0f)
                {
                    int thisEpoch = cameraEpoch;
                    var c = StartCoroutine(ReturnDefaultAfterSeconds(thisEpoch, beat.CameraFollowDuration));
                    beatRoutines.Add(c);
                }
            }
            else if (beat.UseDefaultCameraIfNoTarget)
            {
                //no focus assigned then go back to default now
                cameraEpoch++;
                Host_CameraController.Instance.GoToDefaultCamera();
                SafeUnfreezeAndRelease();

                if (useCinematicLetterbox)
                    Host_StoryPopupController.Instance?.SetLetterbox(false);

                StopCinematicAudioIfAny();
            }
            //else: explicitly inherit previous camera (do nothing)
        }

        pendingBeats--;
    }

    private IEnumerator ReturnDefaultAfterSeconds(int epoch, float seconds)
    {
        if (seconds <= 0f)
        {
            // immediate
        }
        else if (useUnscaledTime)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }
        else
        {
            yield return new WaitForSeconds(seconds);
        }

        if (!IsRunning) yield break;

        //only reset if nothing else has changed the camera meanwhile
        if (epoch == cameraEpoch)
        {
            Host_CameraController.Instance.GoToDefaultCamera();

            if (useCinematicLetterbox)
                Host_StoryPopupController.Instance?.SetLetterbox(false);

            SafeUnfreezeAndRelease();
            StopCinematicAudioIfAny();
        }
    }

    void SafeFreezeAndLock()
    {
        if (!activeAnimal) 
            return;

        var rb = activeAnimal.Rigidbody;
        savedKinematic = rb.isKinematic;

        activeAnimal.SetInStoryPopup(true, pauseMovement: true);
        controlsFrozen = true;
        Debug.Log("[STORY] safe freeze and lock");
    }

    void SafeUnfreezeAndRelease()
    {
        if (activeAnimal)
        {
            activeAnimal.SetInStoryPopup(false, pauseMovement: true); 
                                                                     
            activeAnimal.Rigidbody.isKinematic = savedKinematic;

            activeAnimal.BumpEndOfTurnGrace(0.25f);
            activeAnimal.CompleteEndOfTurnInteraction();
            activeAnimal = null;
            Debug.Log("[STORY] safe unfreeze and release");
        }
        savedKinematic = false;
        controlsFrozen = false; 
    }

    void SoftFreezeControls()
    {
        if (!releaseControlsOnDefaultCamera) return;
        if (!activeAnimal) return;
        if (controlsFrozen) return;

        activeAnimal.SetInStoryPopup(true, pauseMovement: true);
        controlsFrozen = true;
        Debug.Log("[STORY] soft freeze controls");
    }

    void SoftUnfreezeControls()
    {
        if (!releaseControlsOnDefaultCamera) return;
        if (!activeAnimal) return;
        if (!controlsFrozen) return;

        activeAnimal.SetInStoryPopup(false, pauseMovement: true);
        if (activeAnimal.Rigidbody) activeAnimal.Rigidbody.isKinematic = savedKinematic;

        controlsFrozen = false;
        Debug.Log("[STORY] soft unfreeze controls");
    }

    void StartCinematicAudioForBeat(StoryBeat beat)
    {
        if (!controlMusicOnFocus) return;

        if (lastAudioEpoch == cameraEpoch) return;
        lastAudioEpoch = cameraEpoch;

        string id = !string.IsNullOrEmpty(beat?.StoryAudioID) ? beat.StoryAudioID : defaultStoryAudioID;
        if (SomethingSpecial.TrashHeist.TrashHeistBackgroundAudio.Instance != null)
            activeCinematicToken = SomethingSpecial.TrashHeist.TrashHeistBackgroundAudio.Instance.BeginCinematicHold(id);
    }

    void StopCinematicAudioIfAny()
    {
        if (!controlMusicOnFocus) return;

        if (activeCinematicToken != 0 && SomethingSpecial.TrashHeist.TrashHeistBackgroundAudio.Instance != null)
            SomethingSpecial.TrashHeist.TrashHeistBackgroundAudio.Instance.EndCinematicHold(activeCinematicToken);

        activeCinematicToken = 0;
        lastAudioEpoch = -1; 
    }

}
