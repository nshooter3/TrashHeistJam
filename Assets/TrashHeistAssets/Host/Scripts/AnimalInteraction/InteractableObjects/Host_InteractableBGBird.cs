using Quantum;
using Sirenix.OdinInspector;
using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using SomethingSpecial.TrashHeist;
using MinMaxSliderAttribute = Sirenix.OdinInspector.MinMaxSliderAttribute;

public class Host_InteractableBGBird : Host_BaseInteractableObject
{
    private Dictionary<Transform, (Vector3 pos, Quaternion rot)> _startStates
        = new Dictionary<Transform, (Vector3, Quaternion)>();

    [Header("Bird Setup")]
    [Tooltip("All birds perched on the dolly. Each should have an Animator.")]
    [SerializeField] private List<Transform> birdRoots = new List<Transform>();
    [SerializeField] private string flyBoolName = "IsFlying";   // Animator bool to enter fly loop
    [SerializeField] private string flyTriggerName = "Fly";     // Animator trigger to start takeoff
    [SerializeField] private string idleStateName = "Idle";     // Animator idle state (used as fallback)
    [SerializeField] private List<string> idleAnimationStates = new List<string>();

    [Header("Idle Shuffle")]
    [MinMaxSlider(0.5f, 10f, true)]
    [SerializeField] private Vector2 idleShuffleInterval = new Vector2(2f, 4f);
    [SerializeField, Range(0f, 1f)] private float idleShuffleCrossfade = 0.2f;

    [Header("Animator Speed Randomization")]
    [MinMaxSlider(0.25f, 2.5f, true)]
    [SerializeField] private Vector2 speedRange = new Vector2(0.9f, 1.15f);
    [SerializeField] private bool randomizeSpeedOnStart = true;
    [SerializeField] private bool randomizeSpeedEveryShuffle = false;

    [Header("Flight Settings")]
    [MinMaxSlider(1, 5f, true)]
    [SerializeField] private Vector2 flightAnimationSpeedRange = new Vector2(2, 4);
    [SerializeField] private float flightSpeed = 7.5f;               // units per second
    [SerializeField] private float upwardBias = 0.35f;               // 0..1, minimum Y component of direction
    [SerializeField, Range(0f, 30f)] private float yawJitterDeg = 12f;  // small sideways jitter per attempt
    [SerializeField] private Vector2 takeoffHorizRange = new Vector2(6f, 12f); // horizontal reach along takeoff dir
    [SerializeField] private Vector2 takeoffHeightRange = new Vector2(4f, 10f); // extra lift during takeoff leg
    [SerializeField, Range(0f, 1f)] private float takeoffCurveMidLerp = 0.45f; // where to place takeoff mid control

    [Header("Offscreen Exit")]
    [SerializeField] private Camera viewCam;                // if null, falls back to Camera.main
    [SerializeField, Range(0.01f, 0.2f)]
    private float viewportOvershoot = 0.08f;                // how far beyond the edge to aim
    [SerializeField, Range(0.0f, 0.2f)]
    private float offscreenDetectMargin = 0.04f;            // how far outside viewport counts as gone
    private Camera Cam => viewCam != null ? viewCam : Camera.main;

    [Header("Formation / Variety")]
    [SerializeField] private Vector2 startDelayRange = new Vector2(0f, 0.6f);
    [SerializeField] private Vector2 speedJitter01 = new Vector2(0.9f, 1.15f);
    [SerializeField] private float lateralSpread = 5f;     // how far paths spread sideways
    [SerializeField] private float verticalJitter = 2f;    // per-bird extra arc height

    // Internal
    private readonly List<Animator> _anims = new List<Animator>();
    private readonly List<Coroutine> _idleCoroutines = new List<Coroutine>();
    private bool _hasFlown = false;

    private void Start()
    {
        CacheAnimators();
        if (randomizeSpeedOnStart) RandomizeAnimationSpeed();
        ShuffleIdleAnimations(); // starts one coroutine per bird

        foreach (var t in birdRoots)
        {
            if (!t) continue;
            _startStates[t] = (t.position, t.rotation);
        }
    }

    private void OnDisable()
    {
        StopAllIdleCoroutines();
    }

    private void CacheAnimators()
    {
        _anims.Clear();
        foreach (var t in birdRoots)
        {
            if (!t) continue;
            if (t.TryGetComponent<Animator>(out var a)) _anims.Add(a);
            else LogWarning($"Bird root '{t.name}' has no Animator. It will be skipped.");
        }
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!Host_AnimalSpawner.Instance.AnimalDataSO.CanClassInteract(interactingAnimal.AnimalClass, interactType))
        {
            LogError($"Animal is not allowed to interact with this object, interaction will not be processed");
            return false;
        }

        FlyBirdsAway();
        return true;
    }

    private void StopAllIdleCoroutines()
    {
        foreach (var c in _idleCoroutines)
        {
            if (c != null) StopCoroutine(c);
        }
        _idleCoroutines.Clear();
    }

    // Starts idle shuffle loops
    private void ShuffleIdleAnimations()
    {
        StopAllIdleCoroutines();

        foreach (var anim in _anims)
        {
            if (!anim) continue;
            var c = StartCoroutine(Co_IdleShuffle(anim));
            _idleCoroutines.Add(c);
        }
    }

    private IEnumerator Co_IdleShuffle(Animator anim)
    {
        var wait = new WaitForSeconds(Random.Range(idleShuffleInterval.x, idleShuffleInterval.y));

        while (!_hasFlown) // stop shuffling once birds have flown
        {
            if (randomizeSpeedEveryShuffle) RandomizeAnimationSpeed(anim);

            string targetState = idleAnimationStates.Count > 0
                ? idleAnimationStates[Random.Range(0, idleAnimationStates.Count)]
                : idleStateName;

            if (!string.IsNullOrEmpty(targetState))
            {
                anim.CrossFadeInFixedTime(targetState, Mathf.Max(0f, idleShuffleCrossfade));
            }

            yield return wait;
            wait = new WaitForSeconds(Random.Range(idleShuffleInterval.x, idleShuffleInterval.y));
        }
    }

    private void RandomizeAnimationSpeed()
    {
        foreach (var anim in _anims)
            RandomizeAnimationSpeed(anim);
    }

    private void RandomizeAnimationSpeed(Animator anim)
    {
        if (!anim) return;
        float s = Random.Range(speedRange.x, speedRange.y);
        anim.speed = s;
    }

    [Button("Fly Birds Away")]
    private void FlyBirdsAway()
    {
        if (_hasFlown) return;
        _hasFlown = true;

        StopAllIdleCoroutines();

        for (int i = 0; i < _anims.Count; i++)
        {
            var anim = _anims[i];
            var root = i < birdRoots.Count ? birdRoots[i] : null;
            if (!anim || !root) continue;

            if (!string.IsNullOrEmpty(flyTriggerName))
                anim.SetTrigger(flyTriggerName);
            if (!string.IsNullOrEmpty(flyBoolName))
                anim.SetBool(flyBoolName, true);

            anim.speed = Random.Range(flightAnimationSpeedRange.x, flightAnimationSpeedRange.y);

            StartCoroutine(Co_FlyAway(root, anim));
        }
    }

    [Button("Reset Birds")]
    public void ResetBirds()
    {
        foreach (var t in birdRoots)
        {
            if (!t) continue;
            t.DOKill();
        }

        foreach (var kvp in _startStates)
        {
            var bird = kvp.Key;
            if (!bird) continue;

            bird.position = kvp.Value.pos;
            bird.rotation = kvp.Value.rot;
            bird.gameObject.SetActive(true);

            if (bird.TryGetComponent<Animator>(out var anim))
            {
                anim.Rebind();
                anim.Update(0f);
                if (!string.IsNullOrEmpty(flyBoolName)) anim.SetBool(flyBoolName, false);
            }
        }

        _hasFlown = false;
        ShuffleIdleAnimations();
    }

    private IEnumerator Co_FlyAway(Transform bird, Animator anim)
    {
        if (!bird) yield break;

        if (!string.IsNullOrEmpty(flyTriggerName)) anim.SetTrigger(flyTriggerName);
        if (!string.IsNullOrEmpty(flyBoolName))   anim.SetBool(flyBoolName, true);

        float startDelay = Random.Range(startDelayRange.x, startDelayRange.y);
        float speedMul   = Random.Range(speedJitter01.x, speedJitter01.y);
        while (startDelay > 0f) { startDelay -= Time.deltaTime; yield return null; if (!bird) yield break; }

        // Phase A: takeoff honoring upwardBias
        Vector3 p0 = bird.position;

        Vector3 takeoffDir = Random.insideUnitSphere;
        takeoffDir.y = Mathf.Max(takeoffDir.y, upwardBias);
        if (takeoffDir.sqrMagnitude < 1e-5f) takeoffDir = Vector3.up;
        takeoffDir.Normalize();

        Vector3 side = Vector3.Cross(Vector3.up, takeoffDir).normalized;
        if (side.sqrMagnitude < 1e-5f) side = Vector3.right;

        float horiz = Random.Range(takeoffHorizRange.x, takeoffHorizRange.y);
        float h1    = Random.Range(takeoffHeightRange.x, takeoffHeightRange.y);
        float h2    = h1 * (0.6f + Random.Range(-0.1f, 0.1f));

        float side1 = Random.Range(-lateralSpread, lateralSpread);
        float side2 = Random.Range(-lateralSpread, lateralSpread * 0.7f);

        Vector3 p1 = p0 + takeoffDir * (horiz * takeoffCurveMidLerp) + Vector3.up * h1 + side * side1;
        Vector3 p2 = p0 + takeoffDir * horiz + Vector3.up * h2 + side * side2;

        float yaw = Random.Range(-yawJitterDeg, yawJitterDeg);
        Quaternion qYaw = Quaternion.AngleAxis(yaw, Vector3.up);
        p1 = p0 + qYaw * (p1 - p0);
        p2 = p0 + qYaw * (p2 - p0);

        Vector3[] takeoffPath = new Vector3[] { p0, p1, p2 };

        float takeoffLen = Vector3.Distance(p0, p1) + Vector3.Distance(p1, p2);
        float baseSpeed  = flightSpeed * speedMul;
        float takeoffDur = Mathf.Max(0.1f, takeoffLen / Mathf.Max(0.01f, baseSpeed));

        Vector3 faceDir = (p1 - p0).sqrMagnitude > 1e-6f ? (p1 - p0).normalized : takeoffDir;
        bird.rotation = Quaternion.LookRotation(faceDir, Vector3.up);

        var takeoffTween = bird
            .DOPath(takeoffPath, takeoffDur, PathType.CatmullRom, PathMode.Full3D)
            .SetEase(Ease.Linear)
            .SetLookAt(0.01f);

        yield return takeoffTween.WaitForCompletion();
        if (!bird) yield break;

        // Phase B: exit toward the edge that matches this bird's forward
        Camera cam = Cam;
        Vector3 startB    = bird.position;
        Vector3 targetEnd = GetEdgeOffscreenWorldPointByForward(startB, bird.forward, viewportOvershoot);

        Vector3 toEdge   = targetEnd - startB;
        Vector3 fwdEdge  = toEdge.sqrMagnitude > 1e-4f ? toEdge.normalized : bird.forward;
        Vector3 sideEdge = Vector3.Cross(Vector3.up, fwdEdge).normalized;
        if (sideEdge.sqrMagnitude < 1e-5f) sideEdge = side;

        float edgeDist = toEdge.magnitude;
        float hExit1 = Mathf.Max(6f, h1 * 0.8f) + Random.Range(-verticalJitter, verticalJitter);
        float hExit2 = hExit1 * (0.55f + Random.Range(-0.1f, 0.1f));
        float sideE1 = Random.Range(-lateralSpread, lateralSpread);
        float sideE2 = Random.Range(-lateralSpread, lateralSpread * 0.7f);

        Vector3 p3 = startB + fwdEdge * (edgeDist * 0.4f) + Vector3.up * hExit1 + sideEdge * sideE1;
        Vector3 p4 = Vector3.Lerp(startB, targetEnd, 0.7f) + Vector3.up * hExit2 + sideEdge * sideE2;

        float yawB = Random.Range(-yawJitterDeg, yawJitterDeg);
        Quaternion qYawB = Quaternion.AngleAxis(yawB, Vector3.up);
        p3 = startB + qYawB * (p3 - startB);
        p4 = startB + qYawB * (p4 - startB);

        Vector3[] exitPath = new Vector3[] { startB, p3, p4, targetEnd };

        float exitLen = 0f; for (int i = 1; i < exitPath.Length; i++) exitLen += Vector3.Distance(exitPath[i - 1], exitPath[i]);
        float exitDur = Mathf.Max(0.1f, exitLen / Mathf.Max(0.01f, baseSpeed));

        bool finished = false;
        var exitTween = bird
            .DOPath(exitPath, exitDur, PathType.CatmullRom, PathMode.Full3D)
            .SetEase(Ease.Linear)
            .SetLookAt(0.01f)
            .OnComplete(() => finished = true);

        while (bird && !finished)
        {
            if (IsOffscreen(cam, bird.position, offscreenDetectMargin)) break;
            yield return null;
        }

        if (exitTween.IsActive()) exitTween.Kill(false);

        if (bird) bird.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.25f); // uses destroyDelayAfterArrive? removed since not needed
    }

    private bool IsOffscreen(Camera cam, Vector3 worldPos, float marginVP)
    {
        if (!cam) return true;
        Vector3 vp = cam.WorldToViewportPoint(worldPos);
        if (vp.z <= 0f) return true;
        return vp.x < -marginVP || vp.x > 1f + marginVP || vp.y < -marginVP || vp.y > 1f + marginVP;
    }

    private Vector3 GetEdgeOffscreenWorldPointByForward(Vector3 worldPos, Vector3 forward, float overshootVP)
    {
        var cam = Cam;
        if (!cam) return worldPos + forward.normalized * 25f;

        Vector3 vp = cam.WorldToViewportPoint(worldPos);
        float z = Mathf.Max(0.1f, vp.z);

        var candidates = new List<Vector3>
        {
            new Vector3(-overshootVP, vp.y, z),       // left
            new Vector3(1f + overshootVP, vp.y, z),   // right
            new Vector3(vp.x, -overshootVP, z),       // bottom
            new Vector3(vp.x, 1f + overshootVP, z),   // top
        };

        Vector3 bestTarget = worldPos + forward;
        float bestDot = -999f;
        Vector3 fwd = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;

        foreach (var vpT in candidates)
        {
            Vector3 w = cam.ViewportToWorldPoint(vpT);
            Vector3 dir = (w - worldPos);
            if (dir.sqrMagnitude < 1e-6f) continue;
            float d = Vector3.Dot(fwd, dir.normalized);
            if (d > bestDot)
            {
                bestDot = d;
                bestTarget = w;
            }
        }
        return bestTarget;
    }
}
