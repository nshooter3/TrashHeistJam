using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using Unity.VisualScripting;

public class Host_Interactable_CollectableTrash : Host_BaseInteractableObject
{

    [SerializeField]
    private float maxVelocity;

    [SerializeField]
    private int starValue = 5;

    [SerializeField, FoldoutGroup("VFX")]
    private GameObject starsVFX;

    [SerializeField, FoldoutGroup("SFX")]
    private THAudioSO starCollectSound;

    private bool hasBeenCollected;

    private MeshRenderer[] meshRenderers;
    private Collider[] colliders;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        meshRenderers = GetComponentsInChildren<MeshRenderer>();
        colliders = GetComponentsInChildren<Collider>();
    }

    private void FixedUpdate()
    {
        ClampVelocity();
    }

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        if (hasBeenCollected)
            return false;

        hasBeenCollected = true;

        foreach (var renderer in meshRenderers)
            renderer.enabled = false;
        foreach (var collider in colliders)
            collider.enabled = false;

        //spawn explosive particle effect
        TryInstantiateVFX(starsVFX);
        TrashHeistAudioController.Instance.PlayAudio(starCollectSound, 0, 1f);

        TrashHeistCommandDispatcher.SendUpdatePlayerObjectivesCommand(interactingAnimal.Player, starValue, false, true, true);
        Host_MissionResultsTracker.Instance?.Add(interactingAnimal.Player, ScoreType.MinorStar, starValue);

        //yield return new WaitForSeconds(star.ParabolaTime);
        Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Happy);
        return true;
    }

    private void ClampVelocity()
    {
        if (rb.linearVelocity.magnitude > maxVelocity)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxVelocity;
        }
    }

    void TryInstantiateVFX(GameObject vfx)
    {
        if (vfx != null)
            Instantiate(vfx, transform.position, Quaternion.identity);
    }
}
