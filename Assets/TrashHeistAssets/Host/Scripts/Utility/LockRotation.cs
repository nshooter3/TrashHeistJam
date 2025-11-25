using System;
using UnityEngine;
public class LockRotation : MonoBehaviour
{
    #region Variables

    public Quaternion rotationToLock;

    #endregion

    #region Unity Methods

    private void Update()
    {
        transform.rotation = rotationToLock;
    }

    #endregion

    #region Core Methods

    #endregion

    #region Helpers

    #endregion
}
