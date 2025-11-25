using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

public class Host_InteractableDrain : Host_BaseInteractableObject
{
    [Title("Vent Specific")]

    [SerializeField]
    private GameObject ventModel;

    [SerializeField]
    private GameObject ventCollider;

    [SerializeField]
    private GameObject ventExit;
   
    [SerializeField]
    private float exitVelocity = 10f;

    [SerializeField]
    private bool isEntryVent;

    private bool isTeleporting;

    public bool IsEntryVent => isEntryVent;

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        // prevent interaction if this vent is exit only
        if (!isEntryVent)
            return false;


        if (interactingAnimal.gameObject && !isTeleporting)
        {
            StartCoroutine(TeleportPlayer(interactingAnimal));
        }

        return true;
    }
    private IEnumerator TeleportPlayer(Host_SpawnedAnimal player)
    {
        if (player.IsTeleporting)
            yield break;

        isTeleporting = true;
        player.SetTeleporting(true);

        // disable footprint IK visuals
        QuadrupedIK ik = player.GetComponentInChildren<QuadrupedIK>();
        if (ik != null) ik.allowFootprints = false;

        // cache/disable all colliders under this player (triggers + solids)
        var disabledColliders = new List<Collider>(16);
        foreach (var col in player.GetComponentsInChildren<Collider>(true))
        {
            if (!col.enabled) continue;
            disabledColliders.Add(col);
            col.enabled = false;
        }

        // freeze physics influence + collisions
        Rigidbody rb = player.Rigidbody;
        var prevKinematic = rb.isKinematic;
        var prevDetect = rb.detectCollisions;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.detectCollisions = false;

        // save/animate size
        Vector3 entrySize = player.transform.localScale;
        player.transform.DOScale(Vector3.zero, 1f);
        yield return new WaitForSeconds(1f);

        // face the exit, then move there
        player.transform.rotation = Quaternion.LookRotation(ventExit.transform.forward);

        Tween moveTween = rb.DOMove(ventExit.transform.position, 2f);
        yield return moveTween.WaitForCompletion();

        // scale back up
        player.transform.DOScale(entrySize, 1f);

        // restore physics & collisions
        rb.isKinematic = prevKinematic;
        rb.detectCollisions = prevDetect;

        // re enable colliders after we are in final position/scale
        foreach (var c in disabledColliders)
            if (c) c.enabled = true;

        // add exit impulse
        rb.linearVelocity = ventExit.transform.forward * exitVelocity;

        // reenable footprint visuals
        if (ik != null) ik.allowFootprints = true;

        yield return new WaitForSeconds(2f);

        player.SetTeleporting(false);
        isTeleporting = false;
    }

    public void TeleportImmediately(Host_SpawnedAnimal player)
    {
        if (player == null || player.IsTeleporting)
            return;

        var rb = player.Rigidbody;
        if (!rb)
            return;

        // mark state so other systems respect it
        player.SetTeleporting(true);

        // clear weird velocity from the bottom of the hole
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // make sure physics is actually driving this body
        rb.isKinematic = false;
        rb.detectCollisions = true;

        // snap to exit position / facing
        player.transform.position = ventExit.transform.position;
        player.transform.rotation = Quaternion.LookRotation(ventExit.transform.forward);

        // give them the same "spit out" velocity as the animated version
        rb.linearVelocity = ventExit.transform.forward * exitVelocity;

        // small grace so “I just got spit out” doesn’t insta-end the turn
        player.BumpEndOfTurnGrace(0.25f);

        player.SetTeleporting(false);
    }
}
