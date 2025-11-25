using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ThrowBombsFromVan : MonoBehaviour
{
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private List<Transform> bombTargets = new List<Transform>();
    [SerializeField] private Transform startingPosition;
    [SerializeField] private Host_InteractableTestEscape escapeVan;

    private int numberOfBombsToSpawn;
    private bool _isThrowing;

    public void Throw(float delayToThrowBombs)
    {
        StartCoroutine(ThrowBombs(delayToThrowBombs));
    }

    public IEnumerator ThrowBombs(float delayToThrowBombs)
    {
        if (_isThrowing) yield break;  // prevent overlap
        _isThrowing = true;

        numberOfBombsToSpawn = bombTargets.Count;
        yield return new WaitForSeconds(delayToThrowBombs);
        float parabolicDuration = 0;
        List<GameObject> bombs = new List<GameObject>();

        for (int i = 0; i < numberOfBombsToSpawn; i++)
        {
            //instantiate
            GameObject newBomb = Instantiate(bombPrefab, startingPosition.position, Quaternion.identity);
            bombs.Add(newBomb);

            //get all needed references
            Rigidbody newBombRB = newBomb.GetComponent<Rigidbody>();
            MoveInParabolicArc newBombParabolicLogic = newBomb.GetComponent<MoveInParabolicArc>();

            if (newBombRB == null || newBombParabolicLogic == null)
            {
                Debug.LogError("Bomb Missing Rigidbody or parabolic logic!");
                yield break;
            }

            parabolicDuration = newBombParabolicLogic.ParabolaTime;
            newBombRB.isKinematic= true;
            newBombParabolicLogic.AnimateInArc(newBomb.transform, newBomb.transform, bombTargets[i].position, 1, true);
        }

        yield return new WaitForSeconds(parabolicDuration);
        foreach (var bomb in bombs)
        {
            if (!bomb) continue;
            var rb = bomb.GetComponent<Rigidbody>();
            if (!rb) continue;

            // If you used DOTween on transform, be sure it's killed so it won't fight physics:
            DG.Tweening.DOTween.Kill(bomb.transform, complete: false);

            // Hand off to physics at rest at its current pose
            StartCoroutine(EnablePhysicsAtRest(rb, rb.position, rb.rotation));
        }

        _isThrowing = false;
        escapeVan.ShowAvailableSeats();
        Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.DecideTurn);
    }

    IEnumerator EnablePhysicsAtRest(Rigidbody rb, Vector3 finalPos, Quaternion finalRot)
    {
        // 1) While kinematic, set the final pose via Rigidbody API
        rb.isKinematic = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = finalPos;
        rb.rotation = finalRot;

        // Make sure physics sees this pose right now
        Physics.SyncTransforms();

        // 2) Wait for the next physics step to avoid interpolation/impulse artifacts
        yield return new WaitForFixedUpdate();

        // 3) Now enable dynamics cleanly
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // 4) Start fully asleep
        rb.Sleep();
    }
}
