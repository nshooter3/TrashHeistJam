using UnityEngine;
using UnityEngine.Rendering.Universal;

public class DecalMaterialSetter : MonoBehaviour
{
    void Start()
    {
        // re-create own instance of material from original material
        DecalProjector projector = GetComponent<DecalProjector>();
        projector.material = new Material(projector.material);
    }
}
