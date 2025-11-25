using Quantum;

using System.Collections.Generic;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.Logging;

public class Host_InteractableWall : Host_BaseInteractableObject
{
    #region Variables
    
    [Title("Wall Specific")]

    private float duration = 0.25f;

    private int vibrato = 10;

    private float randomness = 90f;

    [SerializeField]
    private StoryBeatDirector storyBeatDirector;
    
    [SerializeField] 
    private MinigameTriggerBase minigameTrigger;
    
    [SerializeField, FoldoutGroup("Picture")]
    private WallSafePicture picture;
    
    [SerializeField, FoldoutGroup("Picture")]
    private Rigidbody pictureFrame;

    [SerializeField, FoldoutGroup("Picture")]
    private Transform pictureFrameStart;

    [SerializeField, FoldoutGroup("Picture")]
    private Vector3 pictureDropForce;
    
    [SerializeField, FoldoutGroup("Picture")]
    private Vector3 pictureTorqueForce;

    [SerializeField, ReadOnly] 
    private bool pictureDropped;

    [Title("Clone Specific")]

    [SerializeField]
    private GameObject playerClonePrefab;

    [SerializeField]
    private int numberOfClones = 3;

    private List<GameObject> clonesGenerated;
    
    #endregion
    
    #region Core Methods

    public override bool TryInteract(Host_SpawnedAnimal interactingAnimal, THInteractable interactType)
    {
        if (!base.TryInteract(interactingAnimal, interactType))
            return false;

        ConsoleLog.Log($"Inherited Object Interact | {gameObject.name} | {nameof(Host_InteractableWall)}");

        if (pictureFrame)
            DropPicture();

        if (!storyBeatDirector)
        {
            if (minigameTrigger)
            {
                if (!minigameTrigger.TryTriggerMinigame(interactingAnimal))
                    ShakeCamera(interactingAnimal);
            }
            else
                ShakeCamera(interactingAnimal);
        }
        else
        {
            storyBeatDirector.TriggerStoryBeat(interactingAnimal);
        }

        if (interactingAnimal.myClass == AnimalClasses.Wildcard)
        {
            CloneUtility.SpawnPlayerClones(interactingAnimal, playerClonePrefab, numberOfClones, clonesGenerated);
        }

        return true;
    }
    
    #endregion
    
    #region Helpers

    private void ShakeCamera(Host_SpawnedAnimal interactingAnimal)
    {
        float impactVelocity = interactingAnimal.Rigidbody.linearVelocity.magnitude;
        Vector3 shakeStrength = GetShakeStrengthFromVelocity(impactVelocity);

        if (interactingAnimal.realtimePlayback)
        {
            Host_PlayerListController.Instance?.ApplyEmotionToPlayer(interactingAnimal.Player, EmotionType.Hurt);

            Host_CameraController.Instance.ShakeCamera(duration, shakeStrength, vibrato, randomness);
        }
    }

    private Vector3 GetShakeStrengthFromVelocity(float velocityMagnitude, float maxShake = 5f, float maxVelocity = 50f)
    {
        float normalized = Mathf.InverseLerp(1f, maxVelocity, velocityMagnitude);
        float strength = normalized * maxShake;
        return new Vector3(strength, strength, strength);
    }

    [Button("Drop Picture Frame")]
    private void DropPicture()
    {
        pictureFrame.useGravity = true;

        if (!pictureDropped)
        {
            picture.MirrorShatter();
            
            pictureFrame.AddForce(pictureDropForce, ForceMode.Impulse);
            pictureFrame.AddTorque(pictureTorqueForce, ForceMode.Impulse);
        }

        pictureDropped = true;
    }

    [Button("Reset Picture Frame")]
    private void ResetPictureFrame()
    {
        pictureDropped = false;
        pictureFrame.useGravity = false;
        pictureFrame.linearVelocity = Vector3.zero;
        pictureFrame.angularVelocity = Vector3.zero;
        pictureFrame.transform.SetPositionAndRotation(pictureFrameStart.position, pictureFrameStart.rotation);
    }
    
    #endregion
}
