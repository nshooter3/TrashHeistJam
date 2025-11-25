using UnityEngine;
using TMPro;
using DG.Tweening;
using Quantum;

public interface IWorldTimerDisplay
{
    void SetValues(int current, int max);
    void Show();
    void Hide(bool hide);
    void Pulse(float scale, float seconds);
}

public class WorldTimerDisplay : MonoBehaviour, IWorldTimerDisplay
{
    [Header("References")]

    [SerializeField] 
    private Transform root;          
    
    [SerializeField] 
    private SpriteRenderer circle;    

    [SerializeField] 
    private TextMeshPro countText;

    [SerializeField]
    private GameObject introPreview;

    [SerializeField]
    private Vector3 worldOffset = new Vector3(0, 9.0f, 0);

    [Header("Visibility")]

    [SerializeField] 
    private bool hideWhenZero = true;

    [SerializeField] 
    private float showHideFade = 0.12f;

    [Header("Fill")]

    [Tooltip("If circle material supports _FillAmount (0..1), we’ll drive it.")]
    [SerializeField] 
    bool tryDriveRadialFill = false;

    int current, max;

    protected void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }

    protected void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        if (callback.newState == TrashHeistGameState.DecideCharacter)
        {
            if (introPreview != null)
            {
                introPreview.SetActive(false);
                root.localPosition = worldOffset;
            }
        }
    }

    void Reset()
    {
        if (!root) root = transform;
        if (!circle) circle = GetComponentInChildren<SpriteRenderer>(true);
        if (!countText) countText = GetComponentInChildren<TextMeshPro>(true);
    }

    public void SetValues(int current, int max)
    {
        this.current = Mathf.Max(0, current);
        this.max = Mathf.Max(1, max);

        if (countText) countText.text = this.current.ToString();

        if (tryDriveRadialFill && circle && circle.sharedMaterial && circle.sharedMaterial.HasProperty("_FillAmount"))
        {
            float t = Mathf.InverseLerp(0, this.max, this.current);
            // Using instance material so multiple timers can animate independently
            var m = circle.material;
            m.SetFloat("_FillAmount", t);
        }

        if (hideWhenZero)
        {
            bool shouldHide = this.current <= 0;
            Hide(shouldHide);
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);
        if (!circle && !countText) return;

        // quick fade up
        if (circle) FadeRenderer(circle, 1f, showHideFade);
        if (countText) FadeTMP(countText, 1f, showHideFade);
    }

    public void Hide(bool hide)
    {
        if (!circle && !countText) { gameObject.SetActive(!hide); return; }

        float target = hide ? 0f : 1f;
        if (circle) FadeRenderer(circle, target, showHideFade);
        if (countText) FadeTMP(countText, target, showHideFade);

        if (hide)
        {
            // small delay so fade completes
            DOVirtual.DelayedCall(showHideFade, () => { if (this) gameObject.SetActive(false); });
        }
        else
        {
            gameObject.SetActive(true);
        }
    }

    public void Pulse(float scale, float seconds)
    {
        if (!root) return;
        root.DOKill();
        var start = root.localScale;
        root.localScale = start;
        root.DOPunchScale(Vector3.one * (scale - 1f), seconds, vibrato: 1, elasticity: 0.5f);
    }

    void FadeRenderer(SpriteRenderer r, float target, float dur)
    {
        var c = r.color;
        r.DOKill();
        r.DOFade(target, dur);
        // keep rgb
    }

    void FadeTMP(TextMeshPro tmp, float target, float dur)
    {
        tmp.DOKill();
        tmp.DOFade(target, dur);
    }
}
