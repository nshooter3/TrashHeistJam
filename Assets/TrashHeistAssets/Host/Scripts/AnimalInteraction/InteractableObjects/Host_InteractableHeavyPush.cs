using Quantum;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting.Dependencies.NCalc;
using DG.Tweening;

public class Host_InteractableHeavyPush : Host_BaseInteractableObject
{
    # region Variables

    [Header("Knockback")]
    [SerializeField] private float knockBackForce = 6000f;

    [Header("Visual Feedback")]
    [SerializeField] private Transform visual;
    [SerializeField] private float popScaleAmount = 1.2f; // 1.2 = 20% larger
    [SerializeField] private float popDuration = 0.15f;
    [SerializeField] private Ease popEase = Ease.OutBack;

    [Title("Clone Specific")]

    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    private List<GameObject> clonesGenerated;

    private Vector3 _originalScale;
    private Tween _currentPopTween;

    void Awake()
    {
        if (!visual) visual = transform;
        _originalScale = visual.localScale;
    }
    #endregion Variables

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType)) return false;
        if (!interactingAnimal) return false;
        if (!interactingAnimal.TryGetComponent(out Rigidbody otherRb)) return false;

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }

        Host_AnimalCollisionHandler animalCollisionHandler = interactingAnimal.animalCollisionHandler;

        if(animalCollisionHandler != null)
        {
            var animator = interactingAnimal.GetComponentInChildren<Animator>();
            animalCollisionHandler.StartHitAnimation(interactingAnimal, animator, interactingAnimal.myClass, interactingAnimal.Rigidbody);
        }

        Vector3 up = Vector3.up; // or your ground normal
        Vector3 delta = interactingAnimal.transform.position - transform.position;
        Vector3 dir = Vector3.ProjectOnPlane(delta, up).normalized;
        if (dir.sqrMagnitude > 1e-6f)
        {

            otherRb.AddForce(dir * knockBackForce, ForceMode.Impulse);

            //nuke upward pop
            Vector3 v = otherRb.linearVelocity;
            otherRb.linearVelocity = new Vector3(v.x, Mathf.Min(v.y, 0f), v.z); // prevent gaining upward velocity
            PunchScale();

        }


        return true;
    }

    private void PunchScale()
    {
        if (_currentPopTween != null && _currentPopTween.IsActive())
            _currentPopTween.Kill(true);

        visual.localScale = _originalScale;

        _currentPopTween = visual.DOScale(_originalScale * popScaleAmount, popDuration * 0.5f)
            .SetEase(popEase)
            .OnComplete(() =>
            {
                visual.DOScale(_originalScale, popDuration * 0.5f).SetEase(Ease.InOutQuad);

            });
    }
}
