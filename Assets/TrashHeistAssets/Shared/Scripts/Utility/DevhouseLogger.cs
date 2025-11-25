using Devhouse.Tools.Logging;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// composable module for when we need to inherit from a different
/// monobehaviour than <see cref="DevhouseMonoBehaviour"/>
/// </summary>
public class DevhouseLogger
{
    [SerializeField, FoldoutGroup("Logging")]
    public string logPrefix;

    [SerializeField, FoldoutGroup("Logging")]
    public bool enableLogging = true;

    /// <summary>
    /// Wraps ConsoleLog.Log with logger content
    /// </summary>
    /// <param name="condition"></param>
    /// <param name="message"></param>
    protected void Log(string message)
    {
        if (!enableLogging) return;
        ConsoleLog.Log($"{logPrefix} | {message}");
    }
    /// <summary>
    /// Wraps ConsoleLog.LogError with logger content
    /// </summary>
    /// <param name="condition"></param>
    /// <param name="message"></param>
    protected void LogError(string message)
    {
        if (!enableLogging) return;
        ConsoleLog.LogError($"{logPrefix} | {message}");;
    }

    /// <summary>
    /// Wraps ConsoleLog.LogWarning with logger content
    /// </summary>
    /// <param name="condition"></param>
    /// <param name="message"></param>
    protected void LogWarning(string message)
    {
        if (!enableLogging) return;
        ConsoleLog.LogWarning($"{logPrefix} | {message}");;
    }

    /// <summary>
    /// Wraps ConsoleLog.Assert with logger content
    /// </summary>
    /// <param name="condition"></param>
    /// <param name="message"></param>
    protected void Assert(bool condition, string message)
    {
        if (!enableLogging) return;
        ConsoleLog.Assert(condition, $"{logPrefix} | {message}");
    }
    /// <summary>
    /// Wraps ConsoleLog.AssertWarn with logger content
    /// </summary>
    /// <param name="condition"></param>
    /// <param name="message"></param>
    protected void AssertWarn(bool condition, string message)
    {
        if (!enableLogging) return;
        ConsoleLog.AssertWarn(condition, $"{logPrefix} | {message}");
    }
}
