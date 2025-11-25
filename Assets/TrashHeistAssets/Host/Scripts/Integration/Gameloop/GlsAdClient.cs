using System;
using System.Collections;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sirenix.OdinInspector;

[DefaultExecutionOrder(-10000)]
public sealed class GlsAdClient : MonoBehaviour
{
    public static GlsAdClient Instance { get; private set; }

    [Header("Connection")]
    [SerializeField] 
    private string host = "127.0.0.1";
    [SerializeField]
    private int port = 40712;
    [SerializeField]
    private bool connectOnAwake = true;

    [SerializeField] 
    bool sendAppReadyOnce = true;

    [SerializeField] 
    bool useAbccFraming = true;

    [FoldoutGroup("Singleton")]
    public bool useDDOL;

    [Header("Identity")]
    [SerializeField]
    private string publisherUserId = "550e8400-e29b-41d4-a716-446655440000";

    [Header("Debug")]
    [SerializeField]
    private bool verboseLogs = true;

    bool appReadySent;

    public UnityEvent OnAdStarted;
    public UnityEvent OnAdInProgress;
    public UnityEvent OnAdSkipped;
    public UnityEvent OnAdCompleted;

    public bool IsConnected => listener != null;
    public bool AdInProgress { get; private set; }

    private In_Game_Ad_Events_Messaging_POC.GlsSocketListener listener;
    private SynchronizationContext unityCtx;
    private CancellationTokenSource cts;

    private bool applicationQuitting;
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        unityCtx = SynchronizationContext.Current;

        if (useDDOL)
            DontDestroyOnLoad(gameObject);

    }
    void Start() { if (connectOnAwake) Connect(); }
    void OnDestroy()
    {
        if (Instance == this)
        {
            if (!applicationQuitting)
            {
                listener = null;
                cts = null;
            }
            Instance = null;
        }
    }

    void OnApplicationQuit()
    {
        applicationQuitting = true;
        Disconnect();  // send "close" and tear down socket once, on real exit
    }


    public void Connect()
    {
        if (listener != null) return;
        cts = new CancellationTokenSource();
        var ip = ResolveIp(host);

        listener = new In_Game_Ad_Events_Messaging_POC.GlsSocketListener(unityCtx, ip, port);
        listener.OnConnectionAccepted += () => Log("[GLS] Connected.");
        listener.OnConnectionClosed += () => Log("[GLS] Disconnected.");
        listener.OnError += ex => Log($"[GLS:ERROR] {ex.Message}");

        listener.OnFrame += (clientId, eventType, payload) => {
            if (eventType == 2) HandleApplicationPayload(payload);
        };

        listener.Start();
    }

    public async void Disconnect()
    {
        if (listener == null) return;
        try { await SendCloseAsync(); } catch { }
        listener.Dispose();
        listener = null;
        try { cts?.Cancel(); } catch { }
        cts = null;
    }

    // ======== Sending ========

    public void SendAppReadyIfNeeded()
    {
        if (sendAppReadyOnce && appReadySent)
            return;

        appReadySent = true;
        _ = SendAppReadyAsync();
    }

    public Task SendAppReadyAsync() =>
        SendJsonAsync(new { type = "appReady", publisherUserId });

    public Task SendAdOpportunityAsync(string reason, object userStatus = null) =>
        SendJsonAsync(new
        {
            type = "adOpportunity",
            reason,
            userStatus = userStatus ?? new { },
            publisherUserId
        });

    public Task SendCloseAsync() =>
        SendJsonAsync(new { type = "close", publisherUserId });

    private async Task SendJsonAsync(object obj, CancellationToken ct = default)
    {
        if (listener == null) throw new InvalidOperationException("Not connected");
        var json = JsonConvert.SerializeObject(obj, Formatting.None);
        if (verboseLogs) Log("[GLS] SENT\n" + JsonConvert.SerializeObject(obj, Formatting.Indented));

        if (useAbccFraming)
        {
            await listener.SendJsonAsync(null, obj, ct);     
        }
        else
        {
            await listener.SendRawJsonAsync(json, ct);     
        }
    }

    // ======== Receiving ========

    private void HandleApplicationPayload(byte[] payload)
    {
        string text;
        try { text = Encoding.UTF8.GetString(payload); }
        catch { return; }

        if (verboseLogs) Log("[GLS] RECV " + text);

        try
        {
            var root = JToken.Parse(text);
            var type = (string)root["type"];

            if (type == "dataChannelsReady")
            {
                SendAppReadyIfNeeded();
                return;
            }

            if (type == "adMessage")
            {
                var message = (string)root["message"];
                DispatchAdMessage(message);
            }
        }
        catch (Exception ex)
        {
            Log("[GLS] Parse error: " + ex.Message);
        }
    }

    private void DispatchAdMessage(string msg)
    {
        switch (msg)
        {
            case "ads.started":
                AdInProgress = true; OnAdStarted?.Invoke(); break;
            case "ads.inProgress":
                OnAdInProgress?.Invoke(); break;
            case "ads.skipped":
                AdInProgress = false; OnAdSkipped?.Invoke(); break;
            case "ads.completed":
                AdInProgress = false; OnAdCompleted?.Invoke(); break;
        }
    }

    public IEnumerator RunAdBreak(string reason, object userStatus = null, float timeoutSec = 20f)
    {
        yield return SendAdOpportunityAsync(reason, userStatus).AsCoroutine();
        float t = 0f;
        while (t < timeoutSec)
        {
            if (!AdInProgress) { yield return null; t += Time.unscaledDeltaTime; }
            else
            {
                yield return new WaitUntil(() => !AdInProgress);
                break;
            }
        }
    }

    private static IPAddress ResolveIp(string hostOrIp)
    {
        if (IPAddress.TryParse(hostOrIp, out var ip)) return ip;
        var all = Dns.GetHostAddresses(hostOrIp);
        foreach (var a in all) if (a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) return a;
        return all.Length > 0 ? all[0] : IPAddress.Loopback;
    }

    private void Log(string s) 
    { 
        if (verboseLogs) 
            Debug.Log(s); 
    }

}

static class TaskExt
{
    public static IEnumerator AsCoroutine(this Task t)
    {
        while (!t.IsCompleted) yield return null;
        if (t.IsFaulted) Debug.LogException(t.Exception);
    }
}
