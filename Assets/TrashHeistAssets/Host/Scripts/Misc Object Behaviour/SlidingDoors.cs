using UnityEngine;
using DG.Tweening;

public class SlidingDoors : MonoBehaviour
{
    [Header("Door References")]
    [SerializeField] private Transform leftDoor;
    [SerializeField] private Transform rightDoor;

    [Header("Settings")]
    [Tooltip("Distance each door slides when opening.")]
    [SerializeField] private float amountToOpen = 1.5f;

    [Tooltip("Seconds to fully open or close the doors.")]
    [SerializeField] private float openDuration = 1f;

    [Tooltip("Ease type for door motion.")]
    [SerializeField] private Ease easeType = Ease.InOutQuad;

    private bool doorsOpen;
    private Vector3 leftClosedPos;
    private Vector3 rightClosedPos;
    private Tween leftTween, rightTween;

    void Awake()
    {
        if (!leftDoor || !rightDoor)
        {
            Debug.LogError("SlidingDoors: Assign both left and right door transforms!");
            enabled = false;
            return;
        }

        leftClosedPos = leftDoor.localPosition;
        rightClosedPos = rightDoor.localPosition;
    }

    public void ToggleDoors()
    {
        if (doorsOpen)
            CloseDoors();
        else
            OpenDoors();
    }

    public void OpenDoors()
    {
        if (doorsOpen) return;
        doorsOpen = true;

        // Kill any existing tweens to prevent overlap
        leftTween?.Kill();
        rightTween?.Kill();

        // Move each door away from the center along its local X axis
        leftTween = leftDoor.DOLocalMoveX(leftClosedPos.x - amountToOpen, openDuration)
            .SetEase(easeType)
            .SetLink(gameObject);

        rightTween = rightDoor.DOLocalMoveX(rightClosedPos.x + amountToOpen, openDuration)
            .SetEase(easeType)
            .SetLink(gameObject);
    }

    public void CloseDoors()
    {
        if (!doorsOpen) return;
        doorsOpen = false;

        leftTween?.Kill();
        rightTween?.Kill();

        // Move each door back to its original closed position
        leftTween = leftDoor.DOLocalMoveX(leftClosedPos.x, openDuration)
            .SetEase(easeType)
            .SetLink(gameObject);

        rightTween = rightDoor.DOLocalMoveX(rightClosedPos.x, openDuration)
            .SetEase(easeType)
            .SetLink(gameObject);
    }
}
