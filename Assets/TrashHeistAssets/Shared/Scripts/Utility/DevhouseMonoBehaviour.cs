using UnityEngine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;

/// <summary>
/// Global inheritor for devhousian logic.
/// </summary>
/// <remarks>
/// Would suggest composing modules instead when applicable, as you can only inherit from one class.
/// Example: <see cref="DevhouseLogger"/>.
/// </remarks>
public class DevhouseMonoBehaviour : MonoBehaviour
{
    #region Variables
    
    [SerializeField, FoldoutGroup("Logging")] 
    private string logPrefix;

    [SerializeField, FoldoutGroup("Logging")] 
    private bool enableLogging = true;

    #endregion

    #region Helpers

    protected void Log(string message)
    {
        if (!enableLogging)
            return;
        
        ConsoleLog.Log($"{logPrefix} | {message}");
    }

    protected void LogError(string message)
    {
        if (!enableLogging)
            return;
        
        ConsoleLog.LogError($"{logPrefix} | {message}");;
    }
    
    protected void LogWarning(string message)
    {
        if (!enableLogging)
            return;
        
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

    protected void AssertWarn(bool condition, string message)
    {
        if (!enableLogging) return;
        ConsoleLog.AssertWarn(condition, $"{logPrefix} | {message}");
    }

    #endregion
}
