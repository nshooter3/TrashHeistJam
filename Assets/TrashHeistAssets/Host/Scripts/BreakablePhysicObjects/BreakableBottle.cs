using System;
using System.Collections.Generic;
using UnityEngine;
public class BreakableBottle : MonoBehaviour
{
    #region Data Structures

    [Serializable]
    public class BreakableBottleData
    {
        public Rigidbody bottleShard;
        public Vector3 force;
    }

    #endregion
    #region Variables
    
    [SerializeField]
    private List<BreakableBottleData> bottleShards;
    
    #endregion
    #region Unity Methods

    private void Start()
    {
        ShatterBottle();
    }

    #endregion
    #region Core Methods

    public void ShatterBottle()
    {
        foreach (BreakableBottleData data in bottleShards)
        {
            data.bottleShard.isKinematic = false;
            
            data.bottleShard.AddForce(data.force, ForceMode.Impulse);
            
            if(data.bottleShard.TryGetComponent(out Collider shardCollider))
                shardCollider.enabled = true;
        }
    }

    #endregion
    #region Helpers
    
    #endregion
}
