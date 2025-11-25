using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public class WallSafePicture : MonoBehaviour
{
    #region Variables

    [SerializeField]
    private List<Rigidbody> pictureShards;
    
    [SerializeField]
    private List<Rigidbody> mirrorShards;

    [SerializeField] private Vector3 mirrorShardForce;

    #endregion

    #region Unity Methods



    #endregion

    #region Core Methods
    
    public void PictureShatter()
    {
        foreach (Rigidbody shard in pictureShards)
        {
            shard.isKinematic = false;
        }
    }

    [Button("Mirror Shatter")]
    public void MirrorShatter()
    {
        foreach (Rigidbody shard in mirrorShards)
        {
            shard.isKinematic = false;
            
            shard.AddForce(mirrorShardForce, ForceMode.Impulse);
            
            if(shard.TryGetComponent(out Collider shardCollider))
                shardCollider.enabled = true;
        }
    }

    #endregion

    #region Helpers



    #endregion
}
