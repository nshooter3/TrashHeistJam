using System.Collections.Generic;
using Devhouse.Tools.Extensions;
using NUnit.Framework;
using Quantum;
using Quantum.Physics2D;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Rendering.DebugUI.Table;
using LayerMask = UnityEngine.LayerMask;
using ReadOnlyAttribute = Sirenix.OdinInspector.ReadOnlyAttribute;

public class Host_BounceTrajectoryRenderer : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private LineRenderer line;

    [SerializeField]
    private Host_SpawnedAnimal animal;

    [Header("Settings")]
    [SerializeField]
    private float maxDistance = 20f;
    [SerializeField]
    private float bounceDisplayLength = 10f;
    [SerializeField] 
    private Material originalMaterial;

    [SerializeField]
    private Material rainbowMaterial;

    [SerializeField]
    private Material landingMarkMaterial;

    [SerializeField]
    private LayerMask raycastMask;

    [SerializeField] 
    private LayerMask ignoreWhenOnBridgeMask;

    [SerializeField]
    private LayerMask ventMask;

    [SerializeField]
    private float bridgeHeightThreshold;

    [SerializeField]
    private float maxTraversalAngle = 60;

    [Header("Power")]
    [SerializeField]
    private float powerEpsilon = 0.001f;

    [SerializeField, UnityEngine.Range(0f, 1f), Sirenix.OdinInspector.ReadOnly] 
    private float power01 = 0f;

    [Header("Visual")]
    [SerializeField, Tooltip("How many texture repeats per world meter. Tweak until the arrow looks right.")]
    private float repeatsPerMeter = 1.0f;

    [SerializeField, Tooltip("Prevents crazy tiling at tiny powers.")]
    private float minDisplayedLength = 0.25f;

    [Header("Prediction")]

    [SerializeField]
    private bool useLandingPrediction = true;

    [SerializeField]
    private float previewLengthCap = 0f;

    [SerializeField]
    private float rainbowPreviewLengthCap = 12f;

    [SerializeField, UnityEngine.Range(0.5f, 1f)]
    private float bounceEnergyRetention = 0.95f;

    [SerializeField]
    private float predictionScale = 1f;

    [SerializeField]
    private float constantDecel = 0f;

    [SerializeField]
    private bool deriveDecelFromFriction = false;

    [SerializeField]
    private UnityEngine.PhysicsMaterial groundMaterial;

    [SerializeField]
    private float frictionScale = 1f;

    [SerializeField]
    private float fadeTriggerPaddingMeters = 0.015f;

    [SerializeField]
    private float offset01;

    [SerializeField]
    private float length01;

    [SerializeField]
    private float fadeNegAtStart = -0.05f;

    [SerializeField]
    private float fadeNegAtFull = -1.0f;

    [SerializeField]
    [UnityEngine.Range(0f, 2f)]
    private float fadeRampExponent = 1f;

    [Header("Landing Marker")]

    [SerializeField] 
    private bool showLandingMarker = true;

    [SerializeField] 
    private float landingMarkerRadius = 0.5f;  // try Collider.radius

    [SerializeField, UnityEngine.Range(12, 128)] 
    private int landingMarkerSegments = 48;

    [SerializeField]
    private float landingMarkerOffset = 0.015f;

    [SerializeField]
    private bool landingSnapToGround = true;

    [SerializeField] 
    private LayerMask landingGroundMask;

    [SerializeField] 
    private float landingSnapMaxDistance = 5f;

    [SerializeField]
    private float landingMarkerExtend01;

    [SerializeField]
    private float landingMarkerGap = 0.02f;

    [SerializeField]
    private bool autoGapFromWidths = true;

    [Header("Preview")]
    [SerializeField, ReadOnly]
    private bool canRenderTrajectory = true;
    
    [SerializeField, ReadOnly]
    private bool shouldRenderTrajectory;
    
    [SerializeField, ReadOnly] 
    private Material alteredMaterial;

    [SerializeField, ReadOnly]
    private Material currentMaterial;

    [SerializeField, ReadOnly]
    private float playerColliderRadius;

    [SerializeField, ReadOnly] 
    private Vector3 lastLandingPos;

    [SerializeField, ReadOnly] 
    private Vector3 lastLandingNormal = Vector3.up;

    [SerializeField, ReadOnly]
    private bool isFading;

    [SerializeField, ReadOnly]
    private bool usingRainbow;

    public bool showFullBounceChain;

    //created at runtime
    private LineRenderer landingRing;
    private Material rainbowInstance;

    private Material landingMaterialClone;

    DrawCircleWithLineRenderer birdGustRangeVFXLogic;
    private LineRenderer _birdCircleLR;

    // Layers
    [SerializeField] private LayerMask wallMask;    // MUST NOT include floors/ramps/terrain
    [SerializeField] private LayerMask groundMask;  // floors/ramps/terrain only

    // Path + sampling
    [SerializeField] private float groundSampleStep = 0.25f; // meters between ground probes
    [SerializeField] private float groundRayUp = 5f;         // how far above we start the down ray
    [SerializeField] private float groundRayDown = 20f;      // how far down we look for ground
    [SerializeField] private float wallAngleDeg = 85f;       // >= this is considered a wall (near-vertical)
    [SerializeField] private float lineHeightOffset = 0.02f; // lift in meters above ground
    [SerializeField] private float maxClimbHeight = 0.5f;
    [SerializeField] private float wallProbeSkin = 1; // small lift so the sphere does not scrape floors

    //protections
    [SerializeField] private int maxCastIterations = 512;
    [SerializeField] private float minProgress = 0.01f;  // meters of forced advance when stuck
    [SerializeField] private float stuckNudge = 0.02f;  // meters to nudge away along escape dir

    private bool raycastCurrentlyOnRamp = false;
    private Vector3 lastRampNormal = Vector3.up;



    private float EffectiveTravelDistance => useLandingPrediction
        ? Mathf.Max(0f, PredictStopDistanceMeters()) : maxDistance * power01;

    private float EffectiveMaxDistance => maxDistance * power01;
    private float EffectiveBounceLength => bounceDisplayLength * power01;

    private bool ShouldShowCircles() =>
    canRenderTrajectory && shouldRenderTrajectory && (power01 > powerEpsilon) && showLandingMarker && !isFading;

    private static readonly int ID_LineColor = Shader.PropertyToID("_Line_Color");
    private static readonly int ID_FadeOffset = Shader.PropertyToID("_Opacity_Fadout_Offset");
    private static readonly int ID_FadeLength = Shader.PropertyToID("_Opacity_Fadout_Length");
    private static readonly int ID_FadeStrength = Shader.PropertyToID("_Opacity_Fadeout_Effect_Strength");

    void Awake()
    {
        if (line == null)
            line = GetComponent<LineRenderer>();

        line.textureMode = LineTextureMode.Stretch;

        if (animal && animal.Collider && landingMarkerRadius <= 0f)
            landingMarkerRadius = animal.Collider.radius * 0.9f;

        SetBirdCircleVisible(false);
    }

    private void Start()
    {
        if (animal != null && animal.Collider != null)
        {
            playerColliderRadius = animal.Collider.radius;
        }
        else
        {
            Debug.LogWarning("Animal or its Collider is not set! Trajectory may be inaccurate.");
        }

        if (deriveDecelFromFriction && groundMaterial != null)
        {
            constantDecel = groundMaterial.dynamicFriction * Physics.gravity.magnitude * frictionScale;
        }
    }

    // Make sure we have live refs; refresh if swapped during runtime
    private void EnsureBirdCircleRefs()
    {
        if (animal == null || animal.myClass != AnimalClasses.Scout) return;
        var go = animal.birdGustPreviewZoneVFX;
        if (!go) { birdGustRangeVFXLogic = null; _birdCircleLR = null; return; }

        if (birdGustRangeVFXLogic == null || birdGustRangeVFXLogic.gameObject != go)
            birdGustRangeVFXLogic = go.GetComponent<DrawCircleWithLineRenderer>();

        if (_birdCircleLR == null || _birdCircleLR.gameObject != go)
            _birdCircleLR = go.GetComponent<LineRenderer>();
    }


    void Update()
    {
        if (shouldRenderTrajectory && power01 > powerEpsilon)
            CastAndDraw();
        else if (line != null)
            line.positionCount = 0;
    }

    public void SetCanRenderTrajectory(bool active)
    {
        canRenderTrajectory = active;
        UpdateLineEnabled();
    }

    [Button("Set Render Trajectory")]
    public void SetRenderTrajectory(bool active)
    {
        if (!canRenderTrajectory)
        {
            line.enabled = false;
            if (landingRing) landingRing.enabled = false;
            shouldRenderTrajectory = false;
            return;
        }

        bool wantRainbow = active && (
            animal.lastTurnBoost ||
            animal.IsRainbowShotActiveThisTurn ||
            animal.HasRainbowShotQueued 
        );

        bool activeChanged = (shouldRenderTrajectory != active);
        bool rainbowChanged = (usingRainbow != wantRainbow);

        bool wrongMat = false;
        if (line && line.material)
        {
            if (wantRainbow)
                wrongMat = (rainbowMaterial && line.material.shader != rainbowMaterial.shader);
            else
                wrongMat = (rainbowMaterial && line.material.shader == rainbowMaterial.shader);
        }

        shouldRenderTrajectory = active;
        line.enabled = shouldRenderTrajectory;

        if (active && (rainbowChanged || wrongMat || activeChanged))
        {
            // choose the correct material
            if (wantRainbow)
            {
                if (!rainbowMaterial)
                {
                    Debug.LogWarning("[Trajectory] Rainbow material not assigned; falling back to original.");
                    line.material = alteredMaterial ? alteredMaterial : originalMaterial;
                    usingRainbow = false;
                }
                else
                {
                    if (rainbowInstance == null) rainbowInstance = new Material(rainbowMaterial);
                    line.material = rainbowInstance;
                    usingRainbow = true;
                    ChangeLineScrollSpeed(line.material, 6);
                }
            }
            else
            {
                line.material = alteredMaterial ? alteredMaterial : originalMaterial;
                usingRainbow = false;
                ChangeLineScrollSpeed(line.material, 1.5f);
            }

            currentMaterial = line.material;

            TryEnableVertexColorsOn(currentMaterial);
            EnsureLandingRing();
            SyncLandingMaterial();

            // dont tint the rainbow shader
            if (!usingRainbow)
                SyncTrajectoryColorToLanding();
        }
        else if (activeChanged)
        {
            currentMaterial = line.material;
            TryEnableVertexColorsOn(currentMaterial);
            EnsureLandingRing();
            SyncLandingMaterial();
            if (!usingRainbow)
                SyncTrajectoryColorToLanding();
        }

        UpdateLineEnabled();
    }

    private void SetBirdCircleVisible(bool visible)
    {
        EnsureBirdCircleRefs();
        if (animal == null || animal.myClass != AnimalClasses.Scout) return;

        var go = animal.birdGustPreviewZoneVFX;
        if (!go) return;

        // IMPORTANT: Activate GO so scripts can run
        if (go.activeSelf != visible) go.SetActive(visible);

        // Also flip its LineRenderer in case the script doesn’t
        if (_birdCircleLR) _birdCircleLR.enabled = visible;

        // Keep the existing logic in sync if you’re using it
        if (birdGustRangeVFXLogic) birdGustRangeVFXLogic.ToggleCircleVisiblity(visible);
    }

    [Button("Set Line Color")]
    public void SetLineMaterialColor(Color color)
    {
        alteredMaterial = new Material(originalMaterial);
        alteredMaterial.SetColor("_Line_Color", color);

        line.material = alteredMaterial;
        currentMaterial = line.material;

        TryEnableVertexColorsOn(currentMaterial);
        EnsureLandingRing();
        SyncLandingMaterial();

        if (landingMaterialClone) SetAnyColor(landingMaterialClone, color, includeAlpha: false);
    }
    
    [Button("Set Depth Check")]
    public void SetLineDepthCheck(bool obscured)
    {
        if(currentMaterial.HasProperty("_MyZTest"))
        {
            currentMaterial.SetInt("_MyZTest", obscured ? (int)CompareFunction.Always : (int)CompareFunction.LessEqual);
        }
            
        if (currentMaterial.HasProperty("_EnableDarken"))
        {
            currentMaterial.SetFloat("_EnableDarken", obscured ? 1 : 0);
        }

        currentMaterial.renderQueue = obscured ? 5000 : 3000;

        SetLandingDepthCheck(obscured);
    }

    [Button("Set Line Lengths")]
    public void SetLineLengths(float firstLegLength, float bounceLength)
    {
        maxDistance = firstLegLength;
        bounceDisplayLength = bounceLength;
    }

    [Button("Set Layer Mask")]
    public void SetLayerMask(LayerMask layerMask)
    {
        raycastMask = layerMask;
        wallMask= layerMask;
    }

    private void CastAndDraw()
    {
        // --- WORLD‐SPACE RAYCAST SETUP ---
        Vector3 worldOrigin = line.transform.position;
        Vector3 worldDir = animal ? animal.transform.forward : line.transform.up;

        // debug draw the full ray in world space
        Debug.DrawRay(worldOrigin, worldDir * EffectiveTravelDistance, Color.yellow);

        // dynamic mask
        LayerMask effectiveMask = raycastMask;
        if (IsPlayerOnBridge())
        {
            effectiveMask &= ~ignoreWhenOnBridgeMask;
        }

        // prepare our local space points list
        List<Vector3> localPoints = new();

        if (showFullBounceChain)
            CastAndDrawFullLength(worldOrigin, worldDir, effectiveMask);
        else
            CastAndDrawFirstBounceOnly(worldOrigin, worldDir, localPoints, effectiveMask);
    }

    private void CastAndDrawFullLength(Vector3 worldOrigin, Vector3 worldDir, LayerMask _unusedEffectiveMask)
    {
        // 1) Build XZ-only travel with 90° wall bounces
        var groundHugPts = new List<Vector3>();

        // Start exactly at character height (avoid snapping up to bridge tops)
        Vector3 startXZ = new Vector3(worldOrigin.x, 0f, worldOrigin.z);
        float startY = worldOrigin.y;
        Vector3 pos = new Vector3(startXZ.x, startY, startXZ.z);

        // Flatten the input direction to XZ for horizontal planning
        Vector3 fwd = Horizontal(worldDir).normalized;
        if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.forward;

        float remaining = EffectiveTravelDistance;

        // Add starting point
        groundHugPts.Add(pos);
        // keep a probeY that follows the displayed path height
        // keep a probeY that follows the displayed path height
        float probeY = groundHugPts.Count > 0 ? groundHugPts[groundHugPts.Count - 1].y : pos.y;

        int iter = 0;
        while (remaining > 0f && iter++ < maxCastIterations)
        {
            // SphereCast origin rides the current line height
            Vector3 castOrigin = new Vector3(
                pos.x,
                probeY + playerColliderRadius + wallProbeSkin,  // small lift
                pos.z
            );

            // Vent check (includes triggers)
            bool ventHit = Physics.SphereCast(castOrigin, playerColliderRadius, fwd,
                                              out RaycastHit ventRH, remaining, ventMask,
                                              QueryTriggerInteraction.Collide);

            // Wall check (ignores triggers)
            bool wallHit = Physics.SphereCast(castOrigin, playerColliderRadius, fwd,
                                              out RaycastHit wallRH, remaining, wallMask,
                                              QueryTriggerInteraction.Ignore);

            if (ventHit && (!wallHit || ventRH.distance <= wallRH.distance))
            {
                float d = ventRH.distance;
                Vector3 flatTarget = pos + fwd * d;

                // hug ground up to the vent face
                SampleGroundAlong(pos, flatTarget, groundHugPts);

                remaining = 0f;
                pos = flatTarget;
                if (groundHugPts.Count > 0) probeY = groundHugPts[^1].y;
                break; // stop the chain at the vent
            }

            // debug the wall probe
            Debug.DrawRay(castOrigin, fwd * remaining, Color.magenta);

            if (Physics.SphereCast(castOrigin, playerColliderRadius, fwd, out var hit, remaining, wallMask, QueryTriggerInteraction.Ignore))
            {
                float d = hit.distance;

                // STUCK GUARD: if progress is tiny, nudge away and force progress
                if (d < minProgress)
                {
                    // try moving slightly along the reflected direction, fall back to step back
                    Vector3 escape = ReflectHorizontally(fwd, hit.normal);
                    if (escape.sqrMagnitude < 1e-6f) escape = -fwd;

                    pos += escape * stuckNudge;
                    remaining = Mathf.Max(0f, remaining - stuckNudge);

                    // refresh probe height from last sampled point if available
                    if (groundHugPts.Count > 0)
                        probeY = groundHugPts[groundHugPts.Count - 1].y;

                    continue; // try again next iteration
                }

                Vector3 flatTarget = pos + fwd * d;

                // build the visual path along ground
                SampleGroundAlong(pos, flatTarget, groundHugPts);

                // reflect only on real walls
                if (IsWall(hit.normal))
                    fwd = ReflectHorizontally(fwd, hit.normal);

                // advance
                remaining -= d;
                pos = flatTarget;

                // update the riding height for the next probe
                if (groundHugPts.Count > 0)
                    probeY = groundHugPts[groundHugPts.Count - 1].y;

                // energy loss
                remaining *= Mathf.Clamp01(bounceEnergyRetention);
                continue;
            }

            // no wall in range: finish straight ahead
            Vector3 endFlat = pos + fwd * remaining;
            SampleGroundAlong(pos, endFlat, groundHugPts);
            remaining = 0f;

            if (groundHugPts.Count > 0)
                probeY = groundHugPts[groundHugPts.Count - 1].y;
        }

        // 2) Prepare points for rendering (trim, clamp rendered Y only)
        float worldLen = PolylineLength(groundHugPts);

        float drawLen = worldLen;
        if (usingRainbow && rainbowPreviewLengthCap > 0f)
            drawLen = Mathf.Min(drawLen, rainbowPreviewLengthCap);

        IList<Vector3> drawPoints = groundHugPts;
        if (drawLen < worldLen)
            drawPoints = TrimPolylineToLength(groundHugPts, drawLen);

        // Clamp upward climb for the rendered line only
        var displayPts = new List<Vector3>(drawPoints);
        for (int i = 1; i < displayPts.Count; i++)
        {
            float prevY = displayPts[i - 1].y;
            float dy = displayPts[i].y - prevY;
            if (dy > maxClimbHeight)
            {
                Debug.DrawLine(displayPts[i - 1], displayPts[i], Color.cyan);
                displayPts[i] = new Vector3(displayPts[i].x, prevY, displayPts[i].z);
            }
        }

        // Retract end by landing ring radius so the line tip never overlaps the circle
        RetractEndForRing(displayPts);

        // Push to LR (add hover offset)
        var localPts = new Vector3[displayPts.Count];
        for (int i = 0; i < displayPts.Count; i++)
        {
            Vector3 worldP = displayPts[i] + Vector3.up * lineHeightOffset;
            localPts[i] = line.transform.InverseTransformPoint(worldP);
        }

        line.positionCount = localPts.Length;
        line.SetPositions(localPts);

        // Use displayed length for tiling and fading
        float displayLen = PolylineLength(displayPts);
        ApplyTilingForLength(currentMaterial, displayLen);

        // 3) Landing ring and fade:
        // base landing distance along the true path
        float landingDistanceWorld = (previewLengthCap > 0f) ? Mathf.Min(previewLengthCap, worldLen) : worldLen;

        // push the ring forward from the visible tip toward the true landing by a factor
        // 0 => at visible tip; 1 => at true landing; >1 => slightly past
        float ringDistanceWorld = displayLen + (landingDistanceWorld - displayLen) * landingMarkerExtend01;
        ringDistanceWorld = Mathf.Clamp(ringDistanceWorld, 0f, worldLen);

        // Use the ground hugging polyline so the ring stays on the terrain/under bridges
        Vector3 ringPoint = PointAtDistance(groundHugPts, ringDistanceWorld) + Vector3.up * lineHeightOffset;
        lastLandingPos = ringPoint;
        lastLandingNormal = Vector3.up; 

        // for the lines fade, keep it relative to the *visible* length so we dont force extra line
        float fadeLandingForDisplay = Mathf.Clamp(ringDistanceWorld, 0f, displayLen);
        UpdateFadeRegionFor(currentMaterial, displayLen, fadeLandingForDisplay);

        DrawLandingMarker();
    }




    private void CastAndDrawFirstBounceOnly(Vector3 worldOrigin, Vector3 worldDir, List<Vector3> localPoints, LayerMask effectiveMask)
    {
        bool hitVent = Physics.SphereCast(worldOrigin, playerColliderRadius, worldDir,
                                  out RaycastHit ventHit, EffectiveMaxDistance, ventMask,
                                  QueryTriggerInteraction.Collide);

        bool hitWall = Physics.SphereCast(worldOrigin, playerColliderRadius, worldDir,
                                          out RaycastHit hit, EffectiveMaxDistance, effectiveMask,
                                          QueryTriggerInteraction.Ignore);

        if (hitVent && (!hitWall || ventHit.distance <= hit.distance))
        {
            // STOP at vent, do NOT bounce
            DrawClampedTo(worldOrigin, ventHit.point);
            return;
        }
        else if (hitWall)
        {
            Debug.DrawRay(worldOrigin, worldDir * hit.distance, Color.green);

            Vector3 worldBounceEnd = hit.point + Vector3.Reflect(worldDir, hit.normal) * EffectiveBounceLength;

            // Clamp upward pitch after the bounce
            Vector3 flat = Horizontal(worldBounceEnd - hit.point);
            float maxRise = Mathf.Tan(maxTraversalAngle * Mathf.Deg2Rad) * flat.magnitude;
            float allowedY = hit.point.y + maxRise;
            if (worldBounceEnd.y > allowedY)
            {
                Debug.DrawLine(worldBounceEnd, new Vector3(worldBounceEnd.x, allowedY, worldBounceEnd.z), Color.cyan);
                worldBounceEnd.y = allowedY;
            }

            Debug.DrawRay(hit.point, Vector3.Reflect(worldDir, hit.normal) * EffectiveBounceLength, Color.red);

            var worldPts = new List<Vector3> { worldOrigin, hit.point, worldBounceEnd };
            float worldLen = PolylineLength(worldPts);

            // cap what we draw if rainbow is active
            float drawLen = worldLen;
            if (usingRainbow && rainbowPreviewLengthCap > 0f)
                drawLen = Mathf.Min(drawLen, rainbowPreviewLengthCap);

            IList<Vector3> drawPoints = worldPts;
            if (drawLen < worldLen)
                drawPoints = TrimPolylineToLength(worldPts, drawLen);

            var displayPts = new List<Vector3>(drawPoints);
            RetractEndForRing(displayPts);

            // feed to LR
            var localPts = new Vector3[displayPts.Count];
            for (int i = 0; i < displayPts.Count; i++)
            {
                Vector3 worldP = displayPts[i] + Vector3.up * lineHeightOffset;
                localPts[i] = line.transform.InverseTransformPoint(worldP);
            }
            line.positionCount = localPts.Length;
            line.SetPositions(localPts);

            float displayLen = PolylineLength(displayPts);
            ApplyTilingForLength(currentMaterial, displayLen);

            // landing position from the true path 
            float landingDistanceWorld = (previewLengthCap > 0f) ? Mathf.Min(previewLengthCap, worldLen) : worldLen;
            float ringDistanceWorld = drawLen + (landingDistanceWorld - drawLen) * landingMarkerExtend01;
            ringDistanceWorld = Mathf.Clamp(ringDistanceWorld, 0f, worldLen);

            lastLandingPos = PointAtDistance(worldPts, ringDistanceWorld);
            lastLandingNormal = Vector3.up;

            // optional snap stays the same
            if (landingSnapToGround && landingGroundMask.value != 0)
            {
                Vector3 probeStart = lastLandingPos + Vector3.up * (landingSnapMaxDistance * 0.5f);
                if (Physics.Raycast(probeStart, Vector3.down, out var groundHit, landingSnapMaxDistance, landingGroundMask, QueryTriggerInteraction.Ignore))
                {
                    lastLandingPos = groundHit.point;
                    lastLandingNormal = groundHit.normal;
                }
            }

            // For fade, clamp to the visible length so we don't force more line
            float fadeLandingForDisplay = Mathf.Clamp(ringDistanceWorld, 0f, displayLen);
            UpdateFadeRegionFor(currentMaterial, displayLen, fadeLandingForDisplay);
            DrawLandingMarker();
        }
        else
        {
            // straight line (no hit)
            Vector3 worldEnd = worldOrigin + worldDir * EffectiveTravelDistance;
            Debug.DrawRay(worldOrigin, worldDir * EffectiveTravelDistance, Color.red);

            var worldPtsNoHit = new List<Vector3> { worldOrigin, worldEnd };
            float worldLen = PolylineLength(worldPtsNoHit);

            float drawLen = worldLen;
            if (usingRainbow && rainbowPreviewLengthCap > 0f)
                drawLen = Mathf.Min(drawLen, rainbowPreviewLengthCap);

            IList<Vector3> drawPoints = worldPtsNoHit;
            if (drawLen < worldLen)
                drawPoints = TrimPolylineToLength(worldPtsNoHit, drawLen);

            var displayPts = new List<Vector3>(drawPoints);
            RetractEndForRing(displayPts);

            var localPts = new Vector3[displayPts.Count];
            for (int i = 0; i < displayPts.Count; i++)
            {
                Vector3 worldP = displayPts[i] + Vector3.up * lineHeightOffset;
                localPts[i] = line.transform.InverseTransformPoint(worldP);
            }
            line.positionCount = localPts.Length;
            line.SetPositions(localPts);

            float displayLen = PolylineLength(displayPts);
            ApplyTilingForLength(currentMaterial, displayLen);

            float landingDistanceWorld = (previewLengthCap > 0f) ? Mathf.Min(previewLengthCap, worldLen) : worldLen;
            float ringDistanceWorld = drawLen + (landingDistanceWorld - drawLen) * landingMarkerExtend01;
            ringDistanceWorld = Mathf.Clamp(ringDistanceWorld, 0f, worldLen);

            lastLandingPos = PointAtDistance(worldPtsNoHit, ringDistanceWorld);
            lastLandingNormal = Vector3.up;

            // optional snap stays the same
            if (landingSnapToGround && landingGroundMask.value != 0)
            {
                Vector3 probeStart = lastLandingPos + Vector3.up * (landingSnapMaxDistance * 0.5f);
                if (Physics.Raycast(probeStart, Vector3.down, out var groundHit, landingSnapMaxDistance, landingGroundMask, QueryTriggerInteraction.Ignore))
                {
                    lastLandingPos = groundHit.point;
                    lastLandingNormal = groundHit.normal;
                }
            }

            // For fade, clamp to the visible length so we don't force more line
            float fadeLandingForDisplay = Mathf.Clamp(ringDistanceWorld, 0f, displayLen);
            UpdateFadeRegionFor(currentMaterial, displayLen, fadeLandingForDisplay);
            DrawLandingMarker();
        }
    }

    private bool IsPlayerOnBridge()
    {
        return animal != null && animal.transform.position.y > bridgeHeightThreshold;
    }

    public void SetPower01(float normalized)
    {
        power01 = Mathf.Clamp01(normalized);
        UpdateLineEnabled();
    }

    public void SetPowerFromForce(float force, float minForce, float maxForce)
    {
        SetPower01(Mathf.InverseLerp(minForce, maxForce, force));
    }

    private void UpdateLineEnabled()
    {
        if (!line) return;
        bool show = canRenderTrajectory && shouldRenderTrajectory && (power01 > powerEpsilon);
        line.enabled = show;
        if (!show) line.positionCount = 0; // clear ghost line

        if (landingRing)
            landingRing.enabled = show && showLandingMarker && !isFading;

        if(animal.myClass == AnimalClasses.Scout)
        {
            SetBirdCircleVisible(ShouldShowCircles());
        }
    }

    private static float PolylineLength(IList<Vector3> pts)
    {
        float len = 0f;
        for (int i = 1; i < pts.Count; i++) len += Vector3.Distance(pts[i - 1], pts[i]);
        return len;
    }

    private void ChangeLineScrollSpeed(Material mat, float newSpeed)
    {
        if (!mat) return;

        if (mat.HasProperty("_Marching_Speed"))
        {

            if (animal.myClass == AnimalClasses.Hacker)
                mat.SetFloat("_Marching_Speed", 5);
            else
                mat.SetFloat("_Marching_Speed", newSpeed);
        }
    }

    private void ApplyTilingForLength(Material mat, float worldLength)
    {
        if (!mat) return;

        // clamp tiny lengths so pattern doesn't blow up
        worldLength = Mathf.Max(worldLength, minDisplayedLength);

        // how many dashes per meter we want (tune repeatsPerMeter in the inspector)
        float repeats = Mathf.Max(0.0001f, worldLength * repeatsPerMeter);

        // SG_MarchingAnts_01 is procedural and uses this to scale UV.x internally
        if (mat.HasProperty("_Line_Length"))
        {
            mat.SetFloat("_Line_Length", repeats);
        }
        else
        {
            // fallback for any texture based materials
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", new Vector2(repeats, 1f));
            else if (mat.HasProperty("_MainTex")) mat.mainTextureScale = new Vector2(repeats, 1f);

            var main = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.mainTexture;
            if (main && main.wrapMode != TextureWrapMode.Repeat) main.wrapMode = TextureWrapMode.Repeat;
        }
    }

    private float PredictInitialSpeed()
    {
        if (animal == null || animal.Rigidbody == null)
            return 0f;

        // previously set power01 from SetPowerFromForce(force, min, max).
        // reconstruct the same force we used to set power01
        float force = Mathf.Lerp(animal.MinLaunchForce, animal.MaxLaunchForce, power01);

        float baseline = animal.BaseLaunchSpeed;
        float speedMult = animal.CurrentLaunchSpeedMultiplier;
        float lastTurnMul = animal.lastTurnBoost ? animal.LastTurnSpeedMultiplier : 1f;

        // LaunchAnimal(): rb.AddForce(forward * force * (baseline*speedMult*lastTurnMul), Impulse)
        float impulse = force * baseline * speedMult * lastTurnMul;

        float mass;
        if (animal.isSlowed)
            mass = Mathf.Max(0.0001f, animal.SlowedMass);
        else
            mass = Mathf.Max(0.0001f, animal.LaunchMass);
        return impulse / mass; 
    }

    private float PredictStopDistanceMeters()
    {
        if (animal == null || animal.Rigidbody == null)
            return maxDistance * power01;

        float v = PredictInitialSpeed();
        float vend = Mathf.Max(animal.EndPlaybackSpeedThreshold, animal.HardStopSpeed);
        if (v <= vend) return 0f;

        float dt = Time.fixedDeltaTime;

        // multiplicative damping per step
        float m_custom = Mathf.Clamp01(1f - dt * animal.VelocityDecayRate);
        float m_drag = Mathf.Clamp01(1f - dt * animal.LaunchLinearDamping);
        float m_total = Mathf.Clamp(m_custom * m_drag, 0.0f, 1.0f);

        // constant, speed independent decel (m/s^2)
        float a = Mathf.Max(0f, constantDecel);

        float dist = 0f;
        int steps = 0, maxSteps = 4096;

        // simple forward integration
        while (v > vend && steps++ < maxSteps)
        {
            // apply per step damping first
            v *= m_total;

            // then subtract constant decel
            v = Mathf.Max(0f, v - a * dt);

            // advance distance (use current v, midpoint is overkill here)
            dist += v * dt;
        }

        //if (previewLengthCap > 0f) dist = Mathf.Min(dist, previewLengthCap);
        //dist *= Mathf.Max(0.01f, predictionScale);

        dist *= Mathf.Max(0.01f, predictionScale);
        return Mathf.Max(0f, dist);
    }

    // ------- LANDING RING -------

    private void EnsureLandingRing()
    {
        if (landingRing) return;

        var go = new GameObject("LandingMarker");
        go.transform.SetParent(transform, false);
        landingRing = go.AddComponent<LineRenderer>();

        // match look/feel
        landingRing.alignment = LineAlignment.View; //line.alignment;
        landingRing.widthMultiplier = line.widthMultiplier;
        landingRing.numCornerVertices = line.numCornerVertices;
        landingRing.numCapVertices = line.numCapVertices;
        landingRing.textureMode = LineTextureMode.Stretch;  
        landingRing.loop = true;
        landingRing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        landingRing.receiveShadows = false;
        landingRing.useWorldSpace = true;

        SyncLandingMaterial(); // set material clone
    }

    private void SyncLandingMaterial()
    {
        if (!landingRing || !line) return;

        // ensure we dont destroy the asset and we always use our own instance
        if (landingMaterialClone == null || landingMaterialClone.shader != landingMarkMaterial.shader)
        {
            // clean up an old instance (but never the asset)
            if (landingMaterialClone && landingMaterialClone != landingMarkMaterial)
                Destroy(landingMaterialClone);

            landingMaterialClone = new Material(landingMarkMaterial);
        }

        landingRing.material = landingMaterialClone;
        TryEnableVertexColorsOn(landingMaterialClone);
        SyncTrajectoryColorToLanding();
    }

    private void SetLandingDepthCheck(bool obscured)
    {
        if (!landingMaterialClone) return;

        if (landingMaterialClone.HasProperty("_MyZTest"))
            landingMaterialClone.SetInt("_MyZTest", obscured ? (int)CompareFunction.Always : (int)CompareFunction.LessEqual);

        if (landingMaterialClone.HasProperty("_EnableDarken"))
            landingMaterialClone.SetFloat("_EnableDarken", obscured ? 1 : 0);

        landingMaterialClone.renderQueue = obscured ? 5000 : 3000;
    }

    private void DrawLandingMarker()
    {
        if (!showLandingMarker || isFading || !shouldRenderTrajectory || power01 <= powerEpsilon)
        {
            if (landingRing) landingRing.enabled = false;

            if (animal.myClass == AnimalClasses.Scout)
            {
                if (birdGustRangeVFXLogic != null)
                    birdGustRangeVFXLogic.ToggleCircleVisiblity(false);
            }
            return;
        }

        EnsureLandingRing();
        landingRing.enabled = true;

        int seg = Mathf.Max(12, landingMarkerSegments);
        landingRing.positionCount = seg;

        // build an orthonormal basis for the circle plane
        Vector3 n = lastLandingNormal.sqrMagnitude > 0.001f ? lastLandingNormal.normalized : Vector3.up;
        Vector3 t = Vector3.Cross(n, Vector3.up);
        if (t.sqrMagnitude < 1e-4f) t = Vector3.Cross(n, Vector3.right);
        t.Normalize();
        Vector3 b = Vector3.Cross(n, t);

        float r = Mathf.Max(0.001f, landingMarkerRadius);
        Vector3 center = lastLandingPos + n * landingMarkerOffset;

        float twoPi = Mathf.PI * 2f;
        for (int i = 0; i < seg; i++)
        {
            float a = twoPi * i / seg;
            Vector3 p = center + (Mathf.Cos(a) * t + Mathf.Sin(a) * b) * r;
            landingRing.SetPosition(i, p);
            landingRing.transform.rotation = Quaternion.FromToRotation(Vector3.up, lastLandingNormal);
        }

        if (animal.myClass == AnimalClasses.Scout && animal.birdGustPreviewZoneVFX)
        {
            var circle = animal.birdGustPreviewZoneVFX.GetComponent<DrawCircleWithLineRenderer>();
            if (circle)
            {
                circle.UpdateCircleTransform(center, landingRing.transform.rotation);
            }
        }

        // tile the dots around the circle's circumference
        float circumference = twoPi * r;
        //ApplyTilingForLength(landingMaterialClone, circumference);
    }

    private void SyncTrajectoryColorToLanding()
    {
        if (!currentMaterial || !landingMaterialClone) return;
        if (TryGetAnyColor(landingMaterialClone, out var c))
        {
            // Always tint the *current instance* (could be alteredMaterial or rainbowInstance)
            SetAnyColor(currentMaterial, c, includeAlpha: false);
        }
    }

    public void OnLaunchStarted() => HideAllImmediate();

    private void HideAllImmediate()
    {
        shouldRenderTrajectory = false;
        UpdateLineEnabled();
        if (line) line.positionCount = 0;
    }

    // ----- FADING -----

    private void TryEnableVertexColorsOn(Material m)
    {
        if (!m) return;

        if (m.HasProperty("_UseVertexColor")) m.SetFloat("_UseVertexColor", 1f);
        if (m.HasProperty("_EnableVertexColor")) m.SetFloat("_EnableVertexColor", 1f);
        if (m.HasProperty("_VertexColorMultiply")) m.SetFloat("_VertexColorMultiply", 1f);

        m.EnableKeyword("VERTEX_COLOR_ON");
        m.EnableKeyword("USE_VERTEX_COLOR");
    }

    // get a point along a polyline at distance d from the start clamped
    private static Vector3 PointAtDistance(IList<Vector3> pts, float d)
    {
        if (pts == null || pts.Count == 0) return Vector3.zero;
        if (pts.Count == 1) return pts[0];

        d = Mathf.Max(0f, d);
        float acc = 0f;

        for (int i = 1; i < pts.Count; i++)
        {
            float segLen = Vector3.Distance(pts[i - 1], pts[i]);
            if (acc + segLen >= d)
            {
                float t = segLen > 1e-6f ? (d - acc) / segLen : 0f;
                return Vector3.Lerp(pts[i - 1], pts[i], t);
            }
            acc += segLen;
        }
        return pts[pts.Count - 1];
    }

    private static List<Vector3> TrimPolylineToLength(IList<Vector3> pts, float targetLen)
    {
        var result = new List<Vector3>();
        if (pts == null || pts.Count == 0) return result;
        if (targetLen <= 0f) { result.Add(pts[0]); return result; }

        result.Add(pts[0]);
        float acc = 0f;

        for (int i = 1; i < pts.Count; i++)
        {
            float seg = Vector3.Distance(pts[i - 1], pts[i]);
            if (acc + seg >= targetLen)
            {
                float t = (targetLen - acc) / Mathf.Max(seg, 1e-6f);
                result.Add(Vector3.Lerp(pts[i - 1], pts[i], t));
                break;
            }
            else
            {
                result.Add(pts[i]);
                acc += seg;
            }
        }
        return result;
    }

    private void UpdateFadeRegionFor(Material mat, float worldLength, float landingDistance)
    {
        if (!mat) return;

        worldLength = Mathf.Max(worldLength, 1e-4f);
        landingDistance = Mathf.Clamp(landingDistance, 0f, worldLength);

        float remainder = worldLength - landingDistance;
        bool pastLanding = remainder > Mathf.Max(1e-4f, fadeTriggerPaddingMeters);

        isFading = pastLanding;

        if (pastLanding)
        {
            // start fading at the landing mark:
            offset01 = landingDistance / worldLength;

            float t = Mathf.Clamp01(remainder / worldLength);

            // easing
            if (!Mathf.Approximately(fadeRampExponent, 1f))
                t = Mathf.Pow(t, Mathf.Max(0.0001f, fadeRampExponent));

            // interpolate to a NEGATIVE fade length (shader expects negative)
            length01 = Mathf.Lerp(fadeNegAtStart, fadeNegAtFull, t);

            if (mat.HasProperty(ID_FadeOffset)) mat.SetFloat(ID_FadeOffset, offset01);
            if (mat.HasProperty(ID_FadeLength)) mat.SetFloat(ID_FadeLength, length01);
            if (mat.HasProperty(ID_FadeStrength)) mat.SetFloat(ID_FadeStrength, 1f);
        }
        else
        {
            // not past the landing mark: no fading yet
            if (mat.HasProperty(ID_FadeStrength)) mat.SetFloat(ID_FadeStrength, 0f);

            // keep values sane so reenabling produces stable results
            if (mat.HasProperty(ID_FadeOffset)) mat.SetFloat(ID_FadeOffset, 1f);
            if (mat.HasProperty(ID_FadeLength)) mat.SetFloat(ID_FadeLength, 0f);
        }
    }

    private static bool TryGetAnyColor(Material m, out Color c)
    {
        c = Color.white;
        if (!m) return false;

        if (m.HasProperty(ID_LineColor)) { c = m.GetColor(ID_LineColor); return true; }

        // last ditch 
        try { c = m.color; return true; } catch { }
        return false;
    }

    private static void SetAnyColor(Material m, Color src, bool includeAlpha = false)
    {
        if (!m) return;

        // preserve target alpha unless explicitly told not to
        Color target;
        if (m.HasProperty(ID_LineColor))
        {
            target = m.GetColor(ID_LineColor);
            if (!includeAlpha) src.a = target.a;
            m.SetColor(ID_LineColor, src);
            return;
        }

        // fallback
        try
        {
            target = m.color;
            if (!includeAlpha) src.a = target.a;
            m.color = src;
        }
        catch { }
    }

    private static Vector3 Horizontal(Vector3 v) => new Vector3(v.x, 0f, v.z);
    private bool IsWall(Vector3 normal) => Vector3.Angle(normal, Vector3.up) >= wallAngleDeg;

    // Reflect forward direction using only the horizontal component of the wall normal
    private Vector3 ReflectHorizontally(Vector3 fwd, Vector3 wallNormal)
    {
        Vector3 n = Horizontal(wallNormal).normalized;
        if (n.sqrMagnitude < 1e-6f) return -fwd; // degenerate, just flip
        return Vector3.Reflect(fwd, n).normalized;
    }

    // Sample ground along a flat XZ segment, adding points to 'outPts' that hug the surface
    private void SampleGroundAlong(Vector3 fromXZ, Vector3 toXZ, List<Vector3> outPts)
    {
        float segLen = Vector3.Distance(fromXZ, toXZ);
        if (segLen <= 1e-4f)
            return;

        int steps = Mathf.Max(1, Mathf.CeilToInt(segLen / groundSampleStep));
        Vector3 stepDir = (toXZ - fromXZ) / steps;

        for (int i = 1; i <= steps; i++)
        {
            Vector3 probeXZ = fromXZ + stepDir * i;
            Vector3 probeStart = probeXZ + Vector3.up * groundRayUp;

            if (Physics.Raycast(probeStart, Vector3.down, out var gHit, groundRayUp + groundRayDown, groundMask, QueryTriggerInteraction.Ignore))
            {
                outPts.Add(gHit.point);
            }
            else
            {
                // No ground found: stay level with previous point if any, otherwise use the XZ position
                if (outPts.Count > 0)
                {
                    var last = outPts[outPts.Count - 1];
                    outPts.Add(new Vector3(probeXZ.x, last.y, probeXZ.z));
                }
                else
                {
                    outPts.Add(probeXZ);
                }
            }
        }
    }

    private float GroundYAt(Vector3 xz)
    {
        Vector3 start = new Vector3(xz.x, xz.y + groundRayUp, xz.z);
        if (Physics.Raycast(start, Vector3.down, out var gHit, groundRayUp + groundRayDown, groundMask, QueryTriggerInteraction.Ignore))
            return gHit.point.y;
        return xz.y; // fallback: keep current y
    }

    private float RequiredBackDistance()
    {
        float ringHalf = (landingRing != null) ? landingRing.widthMultiplier * 0.5f : 0f;
        float lineHalf = (line != null) ? line.widthMultiplier * 0.5f : 0f;
        float widths = autoGapFromWidths ? (ringHalf + lineHalf) : 0f;
        // radius + (half widths if enabled) + extra user gap
        return Mathf.Max(0f, landingMarkerRadius + widths + landingMarkerGap);
    }

    private void RetractEndForRing(List<Vector3> pts)
    {
        if (pts == null || pts.Count < 2) return;

        float back = RequiredBackDistance();
        const float EPS = 1e-5f;

        int last = pts.Count - 1;
        while (back > EPS && last > 0)
        {
            Vector3 a = pts[last - 1];
            Vector3 b = pts[last];
            Vector3 seg = b - a;
            float segLen = seg.magnitude;

            if (segLen <= EPS)
            {
                // degenerate segment, drop the last point
                pts.RemoveAt(last);
                last--;
                continue;
            }

            if (segLen > back)
            {
                // retract inside this final segment
                Vector3 dir = seg / segLen;
                pts[last] = b - dir * back;
                back = 0f;
            }
            else
            {
                // we need to retract more than this segment length: remove it and continue
                pts.RemoveAt(last);
                last--;
                back -= segLen;
            }
        }

        // ensure at least 2 points remain
        if (pts.Count < 2) {}
    }

    private static bool IsLayerInMask(int layer, LayerMask mask) => (mask.value & (1 << layer)) != 0;

    // draw a single segment to a stop point (used for vent stops & straight shots)
    private void DrawClampedTo(Vector3 worldOrigin, Vector3 worldStop)
    {
        var worldPts = new List<Vector3> { worldOrigin, worldStop };
        var displayPts = new List<Vector3>(worldPts);
        RetractEndForRing(displayPts);

        var localPts = new Vector3[displayPts.Count];
        for (int i = 0; i < displayPts.Count; i++)
            localPts[i] = line.transform.InverseTransformPoint(displayPts[i] + Vector3.up * lineHeightOffset);

        line.positionCount = localPts.Length;
        line.SetPositions(localPts);

        float displayLen = PolylineLength(displayPts);
        ApplyTilingForLength(currentMaterial, displayLen);

        // landing marker sits right at the stop
        lastLandingPos = worldStop;
        lastLandingNormal = Vector3.up; // or hit.normal if you prefer ring oriented to surface
        UpdateFadeRegionFor(currentMaterial, displayLen, displayLen);
        DrawLandingMarker();
    }

}
