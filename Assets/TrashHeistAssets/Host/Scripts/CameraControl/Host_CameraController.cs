using System;
using System.Collections;
using Quantum;

using UnityEngine;

using Unity.Cinemachine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using DG.Tweening;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Logging;
using Devhouse.Tools.UI.Modals;
using Photon.Deterministic;
using Random = UnityEngine.Random;

public class Host_CameraController : DevhouseMonoBehaviour
{
    #region Variables

    [Title("Settings")] 
    
    [SerializeField] 
    private Camera mainCamera;
    
    [SerializeField]
    private CinemachineCamera defaultCamera;

    [SerializeField, FoldoutGroup("Follow Cam")] 
    private CinemachineCamera followCamera;

    [SerializeField, FoldoutGroup("Follow Cam")]
    private CinemachineFollow followCamScript;

    [SerializeField] 
    private CinemachineCamera missionIntroCamera;
    
    [SerializeField]
    private BasicModal fadeToBlackModal;
    
    [FoldoutGroup("Singleton")]
    public static Host_CameraController Instance;
    
    [FoldoutGroup("Singleton")]
    public bool useDDOL;
    
    [Title("Preview")]
    
    [SerializeField, ReadOnly]
    private CinemachineCamera currentCamera;

    [SerializeField, ReadOnly]
    private Quaternion originalRotation;

    [SerializeField, ReadOnly] 
    private Vector3 followCamOriginalOffset;

    [SerializeField, ReadOnly]
    private bool isPaused;

    // Host_CameraController fields
    private Tween _offsetShakeTween;
    private Tween _lensTween;
    private Transform _offsetProxy;

    // cache per effect so switching cameras mid-effect won�t drift
    private CinemachineCamera _shakeVcam;
    private float _baseFOV;
    private float _baseOrtho;
    private Vector3 _baseFollowOffset;
    
    /// <summary>
    /// Event fired when the camera changes TO or FROM the default camera.
    /// Passes true if switched TO default camera, false otherwise.
    /// </summary>
    public event Action<bool> OnCameraZoomOut;

    private bool _isUsingDefaultCamera;

    //QUERIES

    public Camera MainCamera => mainCamera;

    public CinemachineCamera MissionIntroCamera => missionIntroCamera;

    public CinemachineCamera DefaultCamera => defaultCamera;
    
    public CinemachineCamera FollowCamera => followCamera;

    public GameObject CurrentFollowTarget => followCamera.Target.TrackingTarget?.gameObject;

    private int pauseDepth;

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

    private void Start()
    {
        SwitchCameraPriority(defaultCamera);

        followCamOriginalOffset = followCamScript.FollowOffset;

        originalRotation = followCamera.transform.localRotation;
    }

    #endregion
    
    #region Core Methods

    /// <summary>
    /// Switch camera to another virtual camera
    /// </summary>
    /// <param name="camera"></param>
    [Button("Switch Camera Priority")]
    public void SwitchCameraPriority(CinemachineCamera camera)
    {
        if (!camera)
        {
            LogError($"Specified camera to switch to is null, camera will not change");
            return;
        }

        if (currentCamera && camera == currentCamera)
        {
            LogError($"Cannot switch camera to same camera | camera: {camera.name}");
            return;
        }
        
        camera.Priority.Value = 1000;
        
        if(currentCamera)
            currentCamera.Priority.Value = 1;
        
        if(!camera.gameObject.activeInHierarchy)
            camera.gameObject.SetActive(true);
        
        if(currentCamera && currentCamera.gameObject.activeInHierarchy)
            currentCamera.gameObject.SetActive(false);
        
        currentCamera = camera;

        // if we're in a paused window and we just switched to the follow cam,
        // ensure the follow component stays disabled so the camera remains frozen
        if (isPaused && currentCamera == followCamera && followCamScript)
            followCamScript.enabled = false;
        
        if(currentCamera == defaultCamera)
            OnCameraZoomOut?.Invoke(true);
        else 
            OnCameraZoomOut?.Invoke(false);
    }

    /// <summary>
    /// Switch camera priority back to default camera
    /// </summary>
    [Button("Go To Default Camera")]
    public void GoToDefaultCamera()
    {
        SwitchCameraPriority(defaultCamera);
    }
    
    /// <summary>
    /// Make camera follow a target object
    /// </summary>
    /// <param name="target"> Object for camera to follow </param>
    [Button("Camera Follow Target")]
    public void CameraFollowTarget(GameObject target)
    {
        followCamera.Lens.NearClipPlane = -100;
        followCamera.Target.TrackingTarget = target.transform;
        
        SwitchCameraPriority(followCamera);
    }

    /// <summary>
    /// Make camera display map intro
    /// </summary>
    [Button("Camera Follow Target")]
    public void PlayMissionIntro()
    {
        SwitchCameraPriority(missionIntroCamera);
    }

    /// <summary>
    /// Shake current camera
    /// </summary>
    /// <param name="duration"> Length of shake [Recommended: 0.5] </param>
    /// <param name="shakeStrength"> Strength of shake [Recommended: 5] </param>
    /// <param name="vibrato"> How much will shake vibrate? [Recommended: 10] </param>
    /// <param name="randomness"> How much shake is random? (0 = in one direction, range: 0-90) [Recommended: 50] </param>
    [Button("Shake Camera")]
    public void ShakeCamera(float duration, Vector3 shakeStrength, int vibrato, float randomness)
    {
        currentCamera.transform.DOShakeRotation(duration, shakeStrength, vibrato, randomness,
            false, ShakeRandomnessMode.Harmonic).OnComplete(() => currentCamera.transform.localRotation = originalRotation);
    }

    public void ShakeWithZoom_Ramp(
    float duration = 0.55f,
    Vector3 maxOffset = default,   // e.g., new Vector3(2f, 2f, 0f)
    float lensDelta = -2.0f,       // Ortho: +size widens, NEGATIVE zooms in. Perspective: +FOV widens.
    AnimationCurve rampCurve = null)
    {
        if (!currentCamera) return;
        if (maxOffset == default) maxOffset = new Vector3(2f, 2f, 0f);
        if (rampCurve == null) rampCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        // Kill previous runs
        _offsetShakeTween?.Kill();
        _lensTween?.Kill();

        // Bind the effect to the current vcam so we can restore even if currentCamera changes later
        _shakeVcam = currentCamera;

        // Cache lens & offset
        bool isOrtho = _shakeVcam.Lens.Orthographic;
        _baseFollowOffset = (followCamScript != null) ? followCamScript.FollowOffset : Vector3.zero;
        _baseFOV = _shakeVcam.Lens.FieldOfView;
        _baseOrtho = _shakeVcam.Lens.OrthographicSize;

        // Proxy for additive FollowOffset jitter (only if we�re on the follow cam)
        bool canShakePosition = (_shakeVcam == followCamera && followCamScript != null);
        if (canShakePosition)
        {
            if (_offsetProxy == null)
            {
                var go = new GameObject("CM_FollowOffset_ShakeProxy");
                go.hideFlags = HideFlags.HideAndDontSave;
                _offsetProxy = go.transform;
            }
            _offsetProxy.localPosition = Vector3.zero;
        }

        // Stable noise seeds
        Vector3 seed = new Vector3(Random.value * 100f, Random.value * 100f, Random.value * 100f);
        float freq = 30f;

        // One tween drives both: position jitter and lens change
        _lensTween = DOVirtual.Float(0f, 1f, duration, t =>
        {
            float ramp = Mathf.Clamp01(rampCurve.Evaluate(t)); // 0..1 intensity

            // --- Position shake via FollowOffset (only when follow cam is active)
            if (canShakePosition)
            {
                float nx = (Mathf.PerlinNoise(seed.x, Time.unscaledTime * freq) - 0.5f) * 2f;
                float ny = (Mathf.PerlinNoise(seed.y, Time.unscaledTime * freq) - 0.5f) * 2f;
                float nz = (Mathf.PerlinNoise(seed.z, Time.unscaledTime * freq) - 0.5f) * 2f;
                Vector3 jitter = new Vector3(nx * maxOffset.x, ny * maxOffset.y, nz * maxOffset.z) * ramp;

                // write to vcam follow offset (Cinemachine-friendly)
                followCamScript.FollowOffset = _baseFollowOffset + jitter;
            }

            // --- Lens ramp (write to the vcam�s Lens every update)
            if (isOrtho)
            {
                // smaller size = zoom in; so pass negative lensDelta to zoom in
                _shakeVcam.Lens.OrthographicSize = _baseOrtho + lensDelta * ramp;
            }
            else
            {
                _shakeVcam.Lens.FieldOfView = _baseFOV + lensDelta * ramp;
            }
        })
        .SetEase(Ease.Linear)  // shaping is handled by rampCurve
        .SetUpdate(true)
        .OnKill(() =>
        {
            // restore everything precisely
            if (_shakeVcam)
            {
                if (isOrtho) _shakeVcam.Lens.OrthographicSize = _baseOrtho;
                else _shakeVcam.Lens.FieldOfView = _baseFOV;
            }
            if (canShakePosition && followCamScript != null)
                followCamScript.FollowOffset = _baseFollowOffset;
            if (_offsetProxy) _offsetProxy.localPosition = Vector3.zero;
        })
        .OnComplete(() =>
        {
            // same restore path if we let it finish
            if (_shakeVcam)
            {
                if (isOrtho) _shakeVcam.Lens.OrthographicSize = _baseOrtho;
                else _shakeVcam.Lens.FieldOfView = _baseFOV;
            }
            if (canShakePosition && followCamScript != null)
                followCamScript.FollowOffset = _baseFollowOffset;
            if (_offsetProxy) _offsetProxy.localPosition = Vector3.zero;
        });
    }

    public void PopZoomBackNow(float popDuration = 0.08f)
    {
        if (!_shakeVcam) return;

        bool isOrtho = _shakeVcam.Lens.Orthographic;
        float target = isOrtho ? _baseOrtho : _baseFOV;

        // stop the ramp tween so offset is restored via OnKill
        _lensTween?.Kill();
        _lensTween = null;

        // tiny pop tween to base lens
        _lensTween = DOVirtual.Float(
            isOrtho ? _shakeVcam.Lens.OrthographicSize : _shakeVcam.Lens.FieldOfView,
            target,
            popDuration,
            v =>
            {
                if (!_shakeVcam) return;
                if (isOrtho) _shakeVcam.Lens.OrthographicSize = v;
                else _shakeVcam.Lens.FieldOfView = v;
            })
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .OnKill(() =>
            {
                if (!_shakeVcam) return;
                if (isOrtho) _shakeVcam.Lens.OrthographicSize = target;
                else _shakeVcam.Lens.FieldOfView = target;
            })
            .OnComplete(() =>
            {
                if (!_shakeVcam) return;
                if (isOrtho) _shakeVcam.Lens.OrthographicSize = target;
                else _shakeVcam.Lens.FieldOfView = target;
            });
    }

    /// <summary>
    /// Fade screen from camera to black
    /// </summary>
    /// <param name="instant"> Instant animation? </param>
    [Button("Fade To Black")]
    public void FadeToBlack(bool instant = false)
    {
        FadeBlack(true);
    }
    
    /// <summary>
    /// Fade screen from black to camera
    /// </summary>
    /// <param name="instant"> Instant animation? </param>
    [Button("Fade From Black")]
    public void FadeFromBlack(bool instant = false)
    {
        FadeBlack(false);
    }
    
    /// <summary>
    /// Fade screen to black for a specified time
    /// </summary>
    /// <param name="time"> Time to stay black </param>
    /// <param name="instant"> Instant animation? </param>
    /// <returns></returns>
    public IEnumerator FadeToBlack_Timed(float time, bool instant = false)
    {
        FadeBlack(true, instant);
        
        yield return new WaitForSecondsRealtime(time);
        
        FadeBlack(false, instant);
    }

    public void ApplyCameraOffsetToFollowCamera(Vector3 offset)
    {
        followCamScript.FollowOffset = offset;
    }

    public void RevertFollowCameraOffset()
    {
        followCamScript.FollowOffset = followCamOriginalOffset;
    }

    // ----- PAUSE CAMERA -----

    public void PauseCameraBegin()
    {
        pauseDepth++;
        if (isPaused) return;

        // Only matters if follow camera is the active one
        if (currentCamera == followCamera && followCamScript)
            followCamScript.enabled = false;

        isPaused = true;
    }

    public void PauseCameraEnd()
    {
        pauseDepth = Mathf.Max(0, pauseDepth - 1);
        if (pauseDepth > 0) return; // still paused by someone else

        // Re-enable following if we had disabled it
        if (followCamScript)
            followCamScript.enabled = true;

        isPaused = false;
    }

    // Convenience: pause for a duration (unscaled by default so UI/VFX can still use realtime)
    public Coroutine PauseCameraFor(float seconds, bool useUnscaledTime = true)
    {
        PauseCameraBegin();
        return StartCoroutine(PauseForCo(seconds, useUnscaledTime));
    }

    private IEnumerator PauseForCo(float seconds, bool useUnscaledTime)
    {
        if (useUnscaledTime) yield return new WaitForSecondsRealtime(seconds);
        else yield return new WaitForSeconds(seconds);
        PauseCameraEnd();
    }

    #endregion

    #region Helpers

    private void FadeBlack(bool fadeIn, bool instant = false)
    {
        if(fadeIn)
            fadeToBlackModal.OpenModal(instant);
        else
            fadeToBlackModal.CloseModal(instant);
    }

    #endregion
}
