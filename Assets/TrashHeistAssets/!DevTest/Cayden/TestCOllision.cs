using System;
using Devhouse.Tools.Logging;
using UnityEngine;

public class TestCOllision : MonoBehaviour
{
    #region Variables

    

    #endregion
    #region Unity Methods

    private void OnCollisionEnter(Collision other)
    {
        ConsoleLog.Log($"Collision Enter with {other.gameObject.name} | {gameObject.name}");
    }

    private void OnCollisionExit(Collision other)
    {
        ConsoleLog.Log($"Collision Exit with {other.gameObject.name} | {gameObject.name}");
    }

    private void OnTriggerEnter(Collider other)
    {
        ConsoleLog.Log($"Trigger Enter with {other.gameObject.name} | {gameObject.name}");
    }
    
    private void OnTriggerExit(Collider other)
    {
        ConsoleLog.Log($"Trigger Exit with {other.gameObject.name} | {gameObject.name}");
    }

    #endregion
    #region Core Methods

    

    #endregion
    #region Helpers

    

    #endregion
}
