using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting.Dependencies.NCalc;
using LayerMask = UnityEngine.LayerMask;
using System.Collections;

public class Host_InteractableDamagingHazard : Host_BaseInteractableObject
{
    # region Variables

    [SerializeField] private float knockBackForce;

    [Header("Bomb")]

    [SerializeField] 
    private float timeToWaitToEnableVFX = 2;

    [SerializeField]
    private bool allowExplosion;

    [SerializeField]
    private float explosionRadius = 4f;

    [SerializeField]
    private LayerMask layerMask;

    [SerializeField]
    private GameObject explosionVFX;

    [SerializeField]
    private GameObject zoneVFX;

    [SerializeField]
    private float vfxLifetime = 3f;

    [SerializeField]
    private bool destroyAfterExplode;

    [Header("Debug")]

    [SerializeField] 
    private bool debugShowRadius = true;

    [SerializeField] 
    private bool debugAlways = false;     
    
    [SerializeField] 
    private float debugYOffset = 0.15f;

    [SerializeField] 
    private Color debugColor = new Color(1f, 0.25f, 0.1f, 0.85f);

    [SerializeField] 
    private bool debugFilled = false;

    [Header("Bomb Touch Mode")]

    [SerializeField] private bool touchSpeedsUpTimer = false;

    [SerializeField] private WorldTimerTrigger timer;

    [Header("Pre-Explosion Flash")]
    [SerializeField] private bool preFlashEnabled = true;

    [SerializeField, Tooltip("Seconds of flashing before the explosion actually happens")]
    private float preFlashSeconds = 1.0f;

    [SerializeField, Tooltip("Blink frequency at the start of the ramp")]
    private float preFlashHzStart = 8f;

    [SerializeField, Tooltip("Blink frequency at the end of the ramp")]
    private float preFlashHzEnd = 18f;

    [SerializeField, Tooltip("Use unscaled time for the flash")]
    private bool preFlashUseUnscaledTime = true;

    [SerializeField, Tooltip("If set, only this subroot will blink. If null, the whole bomb object blinks")]
    private Transform flashRootOverride;

    private bool inPreFlash;
    private Coroutine preFlashRoutine;

    [SerializeField, Tooltip("Flash color before exploding")]
    private Color preFlashColor = Color.red;

    [SerializeField, Tooltip("Additive boost for emission punch")]
    private float preFlashEmissionBoost = 1.5f;

    //expose a read for the collision handler gate
    public bool DamagesOnTouch => !touchSpeedsUpTimer;

    private bool alreadyExploded;

    private Quaternion initialRotation;

    #endregion Variables

    private void Awake()
    {
        if (!timer)
            timer = GetComponent<WorldTimerTrigger>() ?? GetComponentInParent<WorldTimerTrigger>();
    }
    private void Start()
    {
        if (zoneVFX != null)
            initialRotation = zoneVFX.transform.rotation;
    }

    private void OnEnable()
    {
        if(zoneVFX)
            zoneVFX.SetActive(false);
        if(timer)
            timer.enabled = false;

        StartCoroutine(DelayedEnableOfVFX());
    }

    private void ChaoticFallSimulation()
    {
        float fallMultiplier = Random.Range(-400, -400);
        var rb = GetComponent<Rigidbody>();
        var cf = GetComponent<ConstantForce>();
        rb.rotation = Quaternion.Euler(Random.Range(-10, 10), 0, Random.Range(-10, 10));

        cf.force = Physics.gravity * Random.Range(1.1f, 1.8f)  // per-bomb gravity scale
                 + new Vector3(Random.Range(-2f, 2f), fallMultiplier, Random.Range(-2f, 2f)); // slight lateral
    }

    void LateUpdate()
    {
        if (zoneVFX != null)
            zoneVFX.transform.rotation = initialRotation;
    }

    private IEnumerator DelayedEnableOfVFX()
    {
        ChaoticFallSimulation();

        yield return new WaitForSeconds(timeToWaitToEnableVFX);
        if (zoneVFX)
            zoneVFX.SetActive(true);
        if (timer)
            timer.enabled = true;
        ConstantForce cf = GetComponent<ConstantForce>();
        if(cf)
            cf.enabled = false;

    }
    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType)) return false;
        if (!interactingAnimal) return false;

        if (touchSpeedsUpTimer && timer && interactType == THInteractable.DamagingHazard)
        {
            // if the timer is armed, a tick will either just decrement or expire (if it was 1)
            if (timer.Armed)
            {
                timer.Debug_Tick(); // uses the timers own visuals/pulse/zoom
            }
            return true;
        }


        if (!interactingAnimal.TryGetComponent(out Rigidbody otherRb)) return false;

        Vector3 knockBackDirection = (interactingAnimal.transform.position - transform.position).normalized;
        otherRb.AddForce(knockBackDirection * knockBackForce, ForceMode.Impulse);

        return true;
    }

    public void ExplodeNow()
    {
        if (!allowExplosion || alreadyExploded) return;

        // If preflash is enabled and not already flashing, run it then explode
        if (preFlashEnabled && !inPreFlash)
        {
            if (preFlashRoutine != null) StopCoroutine(preFlashRoutine);
            preFlashRoutine = StartCoroutine(PreFlashThenExplode());
            return;
        }

        // If we're already in the flash window, ignore duplicate triggers
        if (inPreFlash) return;

        DoExplodeImmediate();
    }

    private IEnumerator PreFlashThenExplode()
    {
        inPreFlash = true;

        GameObject blinkRoot = flashRootOverride ? flashRootOverride.gameObject : gameObject;

        if (Host_GameSceneController.Instance && preFlashSeconds > 0f)
        {
            //start red flash ramp
            Host_GameSceneController.Instance.StartColorFlashRamp(
                blinkRoot,
                preFlashSeconds,
                preFlashHzStart,
                preFlashHzEnd,
                preFlashColor,
                preFlashEmissionBoost,
                preFlashUseUnscaledTime,
                includeInactiveChildren: true,
                restoreAtEnd: true
            );

            if (preFlashUseUnscaledTime)
                yield return new WaitForSecondsRealtime(preFlashSeconds);
            else
                yield return new WaitForSeconds(preFlashSeconds);

            //ensure we clear any overrides
            Host_GameSceneController.Instance.StopColorFlash(blinkRoot, restore: true);
        }
        else
        {
            //just wait if controller missing
            if (preFlashUseUnscaledTime)
                yield return new WaitForSecondsRealtime(preFlashSeconds);
            else
                yield return new WaitForSeconds(preFlashSeconds);
        }

        inPreFlash = false;
        DoExplodeImmediate();
    }

    private void DoExplodeImmediate()
    {
        if (!allowExplosion || alreadyExploded) return;
        alreadyExploded = true;

        if (explosionVFX)
        {
            var vfx = Instantiate(explosionVFX, transform.position, Quaternion.identity);
            Destroy(vfx, vfxLifetime);
        }

        // find all animals in range and reuse our existing TryInteract logic so knockback is consistent
        var hits = Physics.OverlapSphere(transform.position, explosionRadius, layerMask, QueryTriggerInteraction.Collide);
        foreach (var hit in hits)
        {
            Host_SpawnedAnimal animal = hit.GetComponentInParent<Host_SpawnedAnimal>();
            Host_Interactable_BreakableWall wall = hit.GetComponentInParent<Host_Interactable_BreakableWall>();
            Rigidbody rigidbody = hit.GetComponentInParent<Rigidbody>();

            if (animal)
            {
                ApplyExplosionKnockback(animal);
                animal.animalCollisionHandler?.ApplyDamagingHazardEffects();
            }
            else if (wall)
            {
                wall.LaunchPieces(transform);
            }
            else if (rigidbody)
            {
                print("Launching " + hit.gameObject.name);
                rigidbody.AddExplosionForce(10000, transform.position, explosionRadius);
            }
        }

        if (destroyAfterExplode)
            Destroy(gameObject);
    }

    private void ApplyExplosionKnockback(Host_SpawnedAnimal target)
    {
        if (!target || !target.Rigidbody) return;
        Vector3 dir = (target.transform.position - transform.position).normalized;
        target.Rigidbody.AddForce(dir * knockBackForce, ForceMode.Impulse);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (debugShowRadius && debugAlways) DrawRadiusGizmo();
    }
    private void OnDrawGizmosSelected()
    {
        if (debugShowRadius && !debugAlways) DrawRadiusGizmo();
    }

    private void DrawRadiusGizmo()
    {
        var pos = transform.position + Vector3.up * debugYOffset;

        // Handles gives you a proper 2D disc in 3D space.
        UnityEditor.Handles.color = debugColor;
        UnityEditor.Handles.DrawWireDisc(pos, Vector3.up, explosionRadius);

        if (debugFilled)
        {
            var fill = debugColor; fill.a = Mathf.Clamp01(debugColor.a * 0.2f);
            UnityEditor.Handles.color = fill;
            UnityEditor.Handles.DrawSolidDisc(pos, Vector3.up, explosionRadius);
        }

        // Optional: a label with the radius
        var labelCol = Color.white; labelCol.a = 0.9f;
        var style = new GUIStyle(UnityEditor.EditorStyles.boldLabel) { normal = { textColor = labelCol } };
        UnityEditor.Handles.Label(pos + Vector3.up * 0.25f, $"R = {explosionRadius:0.##}", style);
    }
#endif
}
