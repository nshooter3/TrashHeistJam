using System;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;
using Quantum;
using Devhouse.Tools.Coroutines.TaskRoutines;

public interface IWorldTimerTarget
{
    void OnTimerExpired(WorldTimerTrigger src);
}

public enum WorldTimerTickMode
{
    PerPlayerTurn,
    PerRound
}

public class WorldTimerTrigger : DevhouseMonoBehaviour
{
    [Header("Timer")]
    [Min(0)] public int startingCount = 3;
    public WorldTimerTickMode tickMode = WorldTimerTickMode.PerPlayerTurn;
    public bool hideWhenIdle = true;
    public bool autoArm = true;
    public bool triggerOnce = true;

    [Header("World UI")]
    [SerializeField]
    private WorldTimerDisplay displayPrefab;

    [SerializeField]
    private Vector3 worldOffset = new Vector3(0, 2.0f, 0);

    [SerializeField]
    private bool pulseOnTick = true;

    [SerializeField]
    private float pulseScale = 1.25f;

    [SerializeField]
    private float pulseSeconds = 0.18f;

    [Header("Camera Moment")]
    [SerializeField]
    private bool zoomOnTick = false;

    [SerializeField]
    private float focusSeconds = 0.8f;

    [SerializeField]
    private bool goDefaultBeforeExpire = true;

    [SerializeField, Min(0f)]
    private float preExpireLeadSeconds = 1f;

    [SerializeField]
    private bool delayExpirationByLead = true;

    [SerializeField]
    private bool zoomInBeforeExpire = true;

    [SerializeField]
    private bool returnToDefaultAfterExpire;

    [SerializeField, Min(0f)]
    private float postExpireHoldSeconds = 1.25f;

    [Header("Signals")]
    public UnityEvent onTimerExpired;

    // state
    public int Current { get; private set; }
    public int Max { get; private set; }
    public bool Armed => Current > 0;
    private bool hasTriggered;
    private WorldTimerDisplay display;

    #region Lifecycle
    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnPlaybackTurn>(this, OnPlaybackTurn);
        QuantumEvent.Subscribe<EventOnHeistRoundReset>(this, OnHeistRoundReset);

        EnsureDisplay();
        Max = Mathf.Max(0, startingCount);

        if (autoArm)
        {
            Arm(startingCount);
        }
        else
        {
            RefreshDisplay();
        }
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
        if (display) display.Hide(hide: hideWhenIdle);
    }
    #endregion

    #region Public API
    public void Arm(int count)
    {
        Max = Mathf.Max(0, count);
        Current = Max;
        hasTriggered = false;
        EnsureDisplay();
        RefreshDisplay();
    }

    [ContextMenu("Tick (debug)")]
    public void Debug_Tick() => Tick();

    [ContextMenu("Expire (debug)")]
    public void Debug_Expire() => Expire();
    #endregion

    #region Quantum event handlers
    // per player turn tick, tick when a new playback turn starts
    private void OnPlaybackTurn(EventOnPlaybackTurn callback)
    {
        if (tickMode != WorldTimerTickMode.PerPlayerTurn) return;
        if (!Armed) return;
        Tick();
    }

    // per round tick, tick when a new round is created/reset by turnmanager
    private void OnHeistRoundReset(EventOnHeistRoundReset callback)
    {
        if (tickMode != WorldTimerTickMode.PerRound) return;
        if (!Armed) return;
        Tick();
    }
    #endregion

    #region Internals
    private void Tick()
    {
        if (Current <= 0) return;

        int next = Mathf.Max(0, Current - 1);

        // if this tick will make the timer hit 0, prep the camera first
        if (next == 0)
        {
            if (zoomInBeforeExpire)
            {
                PreExpireCameraZoomIn();
            }

            Current = next;
            RefreshDisplay();
            if (pulseOnTick) display?.Pulse(pulseScale, pulseSeconds);

            if (delayExpirationByLead && preExpireLeadSeconds > 0f)
            {
                //give the camera a short moment to settle before firing the event
                TaskRoutine.Delay(preExpireLeadSeconds, () => Expire(), realtime: true);
            }
            else
            {
                Expire();
            }
            return; // handled the expire path
        }

        // normal tick path (not expiring yet)
        Current = next;
        RefreshDisplay();

        if (zoomOnTick) PulseCameraFocus();
        if (pulseOnTick) display?.Pulse(pulseScale, pulseSeconds);

        if (Current == 0) Expire();
    }

    private void Expire()
    {
        if (hasTriggered && triggerOnce) return;

        // unity event for designers
        onTimerExpired?.Invoke();

        // call any attached timer targets 
        foreach (var t in GetComponents<IWorldTimerTarget>())
        {
            try { t.OnTimerExpired(this); } catch (Exception ex) { Debug.LogException(ex, this); }
        }

        hasTriggered = true;
        RefreshDisplay();

        if (returnToDefaultAfterExpire)
        {
            var cam = Host_CameraController.Instance;
            if (cam && postExpireHoldSeconds > 0f)
            {
                TaskRoutine.Delay(postExpireHoldSeconds, () => cam.GoToDefaultCamera(), realtime: true);
            }
            else if (cam)
            {
                cam.GoToDefaultCamera();
            }
        }
    }

    private void EnsureDisplay()
    {
        if (display != null) return;
        if (!displayPrefab)
        {
            Debug.LogWarning("[WorldTimerTrigger] No display prefab assigned; number circle won't show.");
            return;
        }
        display = Instantiate(displayPrefab, transform);
        display.transform.localPosition = worldOffset;
    }

    private void RefreshDisplay()
    {
        if (!display) return;

        if (hideWhenIdle && Current <= 0)
        {
            display.Hide(true);
            return;
        }

        display.Show();
        display.SetValues(Current, Max);
    }

    private void PulseCameraFocus()
    {
        var cam = Host_CameraController.Instance;
        if (!cam) return;

        cam.CameraFollowTarget(gameObject);
        TaskRoutine.Delay(focusSeconds, () => cam.GoToDefaultCamera(), realtime: true);
    }

    [Sirenix.OdinInspector.Button("Invoke Timer Event")]
    public void ForceEndTimer()
    {
        Current = 0;
        Expire();
    }

    private void PreExpireCameraZoomOut()
    {
        var cam = Host_CameraController.Instance;
        if (!cam) return;
        cam.GoToDefaultCamera();
    }

    private void PreExpireCameraZoomIn()
    {
        var cam = Host_CameraController.Instance;
        if (!cam) return;

        cam.CameraFollowTarget(gameObject);
    }
    #endregion
}
