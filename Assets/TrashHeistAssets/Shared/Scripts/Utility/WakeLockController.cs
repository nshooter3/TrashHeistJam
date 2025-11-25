using System.Runtime.InteropServices;
using UnityEngine;

public static class WakeLockController
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void WakeLock_Request();

    [DllImport("__Internal")]
    private static extern void WakeLock_Release();
#endif

    public static void Request()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WakeLock_Request();
#else
        Debug.Log("Wake Lock not available on this platform.");
#endif
    }

    public static void Release()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WakeLock_Release();
#else
        Debug.Log("Wake Lock not available on this platform.");
#endif
    }
}
