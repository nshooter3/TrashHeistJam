using System;
using System.Collections;
using System.Collections.Generic;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Photon.Client;
using Photon.Realtime;
using Quantum;
using Quantum.Menu;
using Sirenix.OdinInspector;
using UnityEngine;

public class Host_GameSceneController : DevhouseMonoBehaviour
{
    #region Variables
    
    [Title("Settings")]
    
    [FoldoutGroup("Singleton")]
    public static Host_GameSceneController Instance;
    
    [FoldoutGroup("Singleton")]
    public bool useDDOL;


    [Title("Preview")]
    
    private bool waitingForTimeScale;

    private readonly Dictionary<GameObject, Coroutine> activeBlinks = new();

    private readonly Dictionary<GameObject, Coroutine> activeColorFlashes = new();

    static readonly int _BaseColorId = Shader.PropertyToID("_BaseColor"); 
    static readonly int _ColorId = Shader.PropertyToID("_Color");   
    static readonly int _EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private readonly Dictionary<Renderer, Material[]> _origMats = new();
    private Material _sharedFlashMat;

    // Try several safe transparent shaders that exist in URP projects.
    private static readonly string[] _flashShaderTryOrder = new[] {
    "Universal Render Pipeline/Particles/Unlit",
    "Universal Render Pipeline/Unlit",
    "Particles/Standard Unlit",
    "Unlit/Color",
    "Sprites/Default"
    };
    #endregion
    #region Unity Methods

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (useDDOL)
            DontDestroyOnLoad(gameObject);
    }
    
    private void OnEnable()
    {
        QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
    }

    private void OnDisable()
    {
        QuantumEvent.UnsubscribeListener(this);
    }

    #endregion
    #region Quantum Callbacks
    
    private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
    {
        Frame f = callback.Game.Frames.Verified;

        if (callback.newState == TrashHeistGameState.DemoComplete)
        {
            HandleDemoOver();
        }
    }
    
    

    #endregion
    #region Core Methods

    public void TrySlowTime(float minTimeScale, float originalTimeScale, float transitionTime, float slowDuration, Action onSlowComplete = null)
    {
        if (waitingForTimeScale)
            return;

        TaskRoutine.Start(SlowDownTime(minTimeScale, originalTimeScale, transitionTime, slowDuration, onSlowComplete));
    }

    private IEnumerator SlowDownTime(float minTimeScale, float originalTimeScale, float transitionTime, float slowDuration, Action onSlowComplete = null)
    {
        waitingForTimeScale = true;

        float t = 0f;

        while (t < transitionTime)
        {
            Time.timeScale = Mathf.Lerp(originalTimeScale, minTimeScale, t / transitionTime);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = minTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        yield return new WaitForSecondsRealtime(slowDuration);

        t = 0f;
        while (t < transitionTime)
        {
            Time.timeScale = Mathf.Lerp(minTimeScale, originalTimeScale, t / transitionTime);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = originalTimeScale;
        Time.fixedDeltaTime = 0.02f;
        waitingForTimeScale = false;

        onSlowComplete?.Invoke();
    }

    //starts blinking all Renderers 
    public Coroutine StartBlink(GameObject root, float seconds, float hz, bool useUnscaledTime = true, bool forceVisibleAtEnd = true, bool includeInactiveChildren = true)
    {
        if (!root) return null;

        // stop any existing blink on this root
        StopBlink(root, forceVisibleAtEnd);

        var renderers = includeInactiveChildren
            ? root.GetComponentsInChildren<Renderer>(true)
            : root.GetComponentsInChildren<Renderer>(false);

        var co = StartCoroutine(BlinkRoutine(root, renderers, seconds, hz, useUnscaledTime, forceVisibleAtEnd));
        activeBlinks[root] = co;
        return co;
    }

    //stops an active blink on 
    public void StopBlink(GameObject root, bool forceVisible = true)
    {
        if (!root) return;

        if (activeBlinks.TryGetValue(root, out var co) && co != null)
        {
            StopCoroutine(co);
        }
        activeBlinks.Remove(root);

        if (forceVisible)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (r) r.enabled = true;
        }
    }

    private IEnumerator BlinkRoutine(GameObject root, Renderer[] renderers, float seconds, float hz, bool unscaled, bool forceVisibleEnd)
    {
        if (renderers == null || renderers.Length == 0) yield break;

        float halfPeriod = 0.5f / Mathf.Max(0.01f, hz);
        float elapsed = 0f;
        bool visible = true;

        // consider the blink "alive" if root is null OR the root is active
        bool RootAlive() => root == null || (root && root.activeInHierarchy);

        while (elapsed < seconds && RootAlive())
        {
            visible = !visible;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].enabled = visible;

            float wait = Mathf.Min(halfPeriod, seconds - elapsed);
            if (unscaled) yield return new WaitForSecondsRealtime(wait);
            else yield return new WaitForSeconds(wait);
            elapsed += wait;
        }

        if (forceVisibleEnd)
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].enabled = true;
    }

    public Coroutine StartBlinkOnRenderers(
    Renderer[] renderers, float seconds, float hz,
    bool useUnscaledTime = true, bool forceVisibleAtEnd = true)
    {
        if (renderers == null || renderers.Length == 0) return null;
        return StartCoroutine(BlinkRoutine(null, renderers, seconds, hz, useUnscaledTime, forceVisibleAtEnd));
    }

    public Coroutine StartBlinkRamp(GameObject root, float seconds, float hzStart, float hzEnd, bool useUnscaledTime = true,
            bool forceVisibleAtEnd = true, bool includeInactiveChildren = true)
    {
        if (!root) return null;

        // stop any existing blink for this root
        StopBlink(root, forceVisibleAtEnd);

        var renderers = includeInactiveChildren
            ? root.GetComponentsInChildren<Renderer>(true)
            : root.GetComponentsInChildren<Renderer>(false);

        var co = StartCoroutine(BlinkRampRoutine(
            root, renderers, seconds, hzStart, hzEnd, useUnscaledTime, forceVisibleAtEnd));

        activeBlinks[root] = co;
        return co;
    }

    private IEnumerator BlinkRampRoutine(
      GameObject root, Renderer[] renderers, float seconds,
      float hzStart, float hzEnd, bool unscaled, bool forceVisibleEnd)
    {
        if (renderers == null || renderers.Length == 0) yield break;

        float elapsed = 0f;
        bool visible = true;
        bool RootAlive() => root == null || (root && root.activeInHierarchy);

        while (elapsed < seconds && RootAlive())
        {
            float a = seconds > 0f ? Mathf.Clamp01(elapsed / seconds) : 1f;
            float hz = Mathf.Lerp(hzStart, hzEnd, a);
            float halfPeriod = 0.5f / Mathf.Max(0.01f, hz);

            visible = !visible;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].enabled = visible;

            float wait = Mathf.Min(halfPeriod, seconds - elapsed);
            if (unscaled) yield return new WaitForSecondsRealtime(wait);
            else yield return new WaitForSeconds(wait);

            elapsed += wait;
        }

        if (forceVisibleEnd)
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].enabled = true;
    }

    public Coroutine StartFlashRedRamp(
   GameObject root, float seconds, float hzStart, float hzEnd,
   bool useUnscaledTime = true, bool includeInactiveChildren = true, bool restoreAtEnd = true
)
    {
        return StartColorFlashRamp(
           root, seconds, hzStart, hzEnd, Color.red, 1.5f,
           useUnscaledTime, includeInactiveChildren, restoreAtEnd
        );
    }

    // Generic color flash (toggles between "original" and the given color)
    public Coroutine StartColorFlashRamp(
       GameObject root, float seconds, float hzStart, float hzEnd, Color flashColor,
       float emissionBoost = 1.0f, bool useUnscaledTime = true, bool includeInactiveChildren = true, bool restoreAtEnd = true
    )
    {
        if (!root) return null;

        StopColorFlash(root, restoreAtEnd);

        var renderers = includeInactiveChildren
           ? root.GetComponentsInChildren<Renderer>(true)
           : root.GetComponentsInChildren<Renderer>(false);

        var co = StartCoroutine(ColorFlashRampRoutine(
           root, renderers, seconds, hzStart, hzEnd, flashColor, emissionBoost,
           useUnscaledTime, restoreAtEnd
        ));
        activeColorFlashes[root] = co;
        return co;
    }

    public void StopColorFlash(GameObject root, bool restore = true)
    {
        if (!root) return;

        if (activeColorFlashes.TryGetValue(root, out var co) && co != null)
            StopCoroutine(co);

        activeColorFlashes.Remove(root);

        if (restore)
        {
            // Clear any overrides so original material colors show again
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (r) r.SetPropertyBlock(null);
        }
    }

    private IEnumerator ColorFlashRampRoutine(
   GameObject root, Renderer[] renderers, float seconds,
   float hzStart, float hzEnd, Color flashColor, float emissionBoost,
   bool unscaled, bool restoreEnd)
    {
        if (renderers == null || renderers.Length == 0) yield break;

        float elapsed = 0f;
        bool on = false;
        bool RootAlive() => root == null || (root && root.activeInHierarchy);

        while (elapsed < seconds && RootAlive())
        {
            float a = seconds > 0f ? Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, seconds)) : 1f;
            float hz = Mathf.Lerp(hzStart, hzEnd, a);
            float halfPeriod = 0.5f / Mathf.Max(0.01f, hz);

            on = !on;

            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!r) continue;

                if (on) PushFlashOverlay(r, flashColor);
                else PopFlashOverlay(r);
            }

            float wait = Mathf.Min(halfPeriod, seconds - elapsed);
            if (unscaled) yield return new WaitForSecondsRealtime(wait);
            else yield return new WaitForSeconds(wait);
            elapsed += wait;
        }

        if (restoreEnd)
            for (int i = 0; i < renderers.Length; i++)
                PopFlashOverlay(renderers[i]);
    }

    private Material GetOrCreateFlashMat(Color c)
    {
        if (_sharedFlashMat != null) { SetFlashMatColor(_sharedFlashMat, c); return _sharedFlashMat; }

        // URP Unlit is reliable and present in URP projects
        var chosen = Shader.Find("Universal Render Pipeline/Unlit");
        if (!chosen) chosen = Shader.Find("Unlit/Color");
        if (!chosen) { Debug.LogWarning("Flash: no suitable shader found"); return null; }

        var m = new Material(chosen);
        // Force OPAQUE + depth write to fully replace surface color
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f); // 0 = Opaque
        m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 1);
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;

        SetFlashMatColor(m, c);
        _sharedFlashMat = m;
        return _sharedFlashMat;
    }

    private void SetFlashMatColor(Material m, Color c)
    {
        if (m.HasProperty(_BaseColorId)) m.SetColor(_BaseColorId, c);
        else if (m.HasProperty(_ColorId)) m.SetColor(_ColorId, c);
        else m.color = c;
    }

    private void PushFlashOverlay(Renderer r, Color c)
    {
        if (!r || _origMats.ContainsKey(r)) return;

        // Optional: skip VFX so particles don’t flash
        if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) return;

        var flash = GetOrCreateFlashMat(c);
        if (!flash) return;

        var src = r.materials;          // keep exact instances to restore 1:1
        _origMats[r] = src;             // cache originals

        var repl = new Material[src.Length];
        for (int i = 0; i < repl.Length; i++) repl[i] = flash; // every submesh = red
        r.materials = repl;
    }

    private void PopFlashOverlay(Renderer r)
    {
        if (!r) return;
        if (_origMats.TryGetValue(r, out var orig))
        {
            r.materials = orig; // restore normal look
            _origMats.Remove(r);
        }
    }

    #endregion
    #region Helpers

    //this is disgusting but I cant find a better way at the moment
    //without rewriting the main menu again - will come back at some point
    private void HandleDemoOver()
    {
        //disconnect from quantum
        var connection = FindFirstObjectByType<QuantumMenuConnectionBehaviourSDK>();

        if (connection == null)
            return;
        
        connection.Client.Disconnect();

        //application restart
        //ApplicationRestarter.Instance.RestartApplication();
    }

    #endregion
}
