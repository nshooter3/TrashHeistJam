using System;
using UnityEngine;

public class ForceHoldRotation : MonoBehaviour
{
    #region Variables

    public Vector3 rotationToHold;

    #endregion

    #region Unity Methods

    private void Update()
    {
        transform.rotation = Quaternion.Euler(rotationToHold);
    }

    #endregion

    #region Core Methods



    #endregion

    #region Helpers



    #endregion
}
