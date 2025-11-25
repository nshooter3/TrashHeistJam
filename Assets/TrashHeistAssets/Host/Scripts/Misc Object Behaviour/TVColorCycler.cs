using System.Collections;
using UnityEngine;
using Sirenix.OdinInspector;

[DisallowMultipleComponent]
public class TVColorCycler : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] Renderer targetRenderer;

    [Header("Property")]
    [SerializeField] string colorPropertyName = "_Primary";

    [Header("Cycle Settings")]
    [SerializeField]
    Color[] palette = new Color[] {
        new Color(1f, 0.2f, 0.2f), // red-ish
        new Color(0.2f, 0.6f, 1f), // blue-ish
        new Color(0.3f, 1f, 0.4f), // green-ish
        new Color(1f, 0.9f, 0.3f), // yellow-ish
        new Color(0.8f, 0.4f, 1f)  // purple-ish
    };
    [SerializeField, Min(0f)] float transitionTime = 0.25f;
    [SerializeField, Min(0f)] float minHoldTime = 0.2f;
    [SerializeField, Min(0f)] float maxHoldTime = 1.2f;
    [SerializeField] bool randomOrder = true;

    [Header("TV Feel")]
    [SerializeField, Range(0f, 1f)] float flickerAmount = 0.06f; // small brightness flicker
    [SerializeField, Min(0f)] float flickerSpeed = 25f;

    int _propId;
    Coroutine _runner;
    MaterialPropertyBlock _mpb;
    Color _current;
    int _index;

    void Reset()
    {
        targetRenderer = GetComponent<Renderer>();
    }

    void Awake()
    {
        if (!targetRenderer) targetRenderer = GetComponent<Renderer>();
        _propId = Shader.PropertyToID(colorPropertyName);
        _mpb = new MaterialPropertyBlock();

        // Initialize current color from material if possible
        var mat = targetRenderer ? targetRenderer.sharedMaterial : null;
        _current = mat && mat.HasProperty(_propId) ? mat.GetColor(_propId) : palette[0];
        ApplyColor(_current);
    }

    // --- Public controls ---

    [Button("Start Cycle")]
    public void StartCycling()
    {
        if (_runner != null) return;
        _runner = StartCoroutine(CycleRoutine());
    }

    public void StopCycling()
    {
        if (_runner != null)
        {
            StopCoroutine(_runner);
            _runner = null;
        }
    }

    // One quick “channel change” you can call manually.
    public void StepOnce()
    {
        if (palette == null || palette.Length == 0) return;
        var next = GetNextColor();
        StartCoroutine(LerpTo(next, transitionTime));
    }

    public void SetSpeed(float newTransitionTime, float newMinHold, float newMaxHold)
    {
        transitionTime = Mathf.Max(0f, newTransitionTime);
        minHoldTime = Mathf.Max(0f, newMinHold);
        maxHoldTime = Mathf.Max(minHoldTime, newMaxHold);
    }

    // --- Internals ---

    IEnumerator CycleRoutine()
    {
        if (palette == null || palette.Length == 0)
            yield break;

        while (true)
        {
            var next = GetNextColor();
            yield return LerpTo(next, transitionTime);

            // Hold with subtle flicker
            float hold = Random.Range(minHoldTime, maxHoldTime);
            float t = 0f;
            while (t < hold)
            {
                t += Time.deltaTime;
                // tiny Perlin/Time flicker around the base color
                float k = 1f + (Mathf.PerlinNoise(Time.time * flickerSpeed, 0.123f) - 0.5f) * 2f * flickerAmount;
                ApplyColor(_current * k);
                yield return null;
            }
            // restore base after flicker
            ApplyColor(_current);
        }
    }

    IEnumerator LerpTo(Color target, float time)
    {
        Color start = _current;
        float t = 0f;
        float duration = Mathf.Max(0.0001f, time);
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.SmoothStep(0f, 1f, t / duration);
            _current = Color.LerpUnclamped(start, target, a);
            ApplyColor(_current);
            yield return null;
        }
        _current = target;
        ApplyColor(_current);
    }

    void ApplyColor(Color c)
    {
        if (!targetRenderer) return;
        targetRenderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(_propId, c);
        targetRenderer.SetPropertyBlock(_mpb);
    }

    Color GetNextColor()
    {
        if (randomOrder)
        {
            // Avoid repeating same color
            Color next;
            do { next = palette[Random.Range(0, palette.Length)]; }
            while (next == _current && palette.Length > 1);
            return next;
        }
        else
        {
            _index = (_index + 1) % palette.Length;
            return palette[_index];
        }
    }
}