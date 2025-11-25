using UnityEngine;

using Sirenix.OdinInspector;

using Devhouse.Tools.Logging;
using Devhouse.Tools.UI.Modals;

public class DevhouseBasicModal : BasicModal
{
    #region Variables
    
    [SerializeField, FoldoutGroup("Logging")] 
    private string logPrefix;

    [SerializeField, FoldoutGroup("Logging")] 
    private bool enableLogging = true;
    
    [SerializeField, FoldoutGroup("Modal")] 
    private bool disableOnClose = true;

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

    public override void SetModalGameObjectActive(bool enabled)
    {
        if (!enabled && !disableOnClose)
            return;
        
        base.SetModalGameObjectActive(enabled);
    }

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

    #endregion
}
