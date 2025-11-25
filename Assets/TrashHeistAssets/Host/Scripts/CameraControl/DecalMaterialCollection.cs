using UnityEngine;

[CreateAssetMenu(fileName = "DecalMaterials", menuName = "Materials/Decal Material Collection")]
public class DecalMaterialCollection : ScriptableObject
{
    [Tooltip("All decal materials in this collection")]
    public Material[] decalMaterials;
}
