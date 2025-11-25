using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;

public class DevhouseQuantumCallbacks : QuantumCallbacks
{
    #region Variables

    [SerializeField, FoldoutGroup("Logging")] 
    private string logPrefix;

    [SerializeField, FoldoutGroup("Logging")] 
    private bool enableLogging;

    #endregion
    #region Unity Methods

    protected override void OnEnable()
    {
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
    }

    #endregion
    #region Core Methods

    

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

    #endregion
}
