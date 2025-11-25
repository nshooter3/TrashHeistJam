using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

public class Host_InteractableCrane : MonoBehaviour
{
    [SerializeField]
    Transform craneUpperBody;
    private Vector3 originalCraneArmRotation;
    public float durationOfSwing;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        originalCraneArmRotation = craneUpperBody.localEulerAngles;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    [Button("Swing Crane"), FoldoutGroup("Debug Functions")]
    public void SwingCrane(float endingRotation)
    {
        Vector3 target = new Vector3(craneUpperBody.localEulerAngles.x, endingRotation, craneUpperBody.localEulerAngles.z);

        craneUpperBody.DOLocalRotate(target, durationOfSwing).SetEase(Ease.InOutCubic).OnComplete(()=> 
        craneUpperBody.DOLocalRotate(originalCraneArmRotation, durationOfSwing * 3).SetDelay(1).SetEase(Ease.InOutCubic));
    }
}
