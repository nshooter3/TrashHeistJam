using Quantum;
using UnityEngine;

[CreateAssetMenu(fileName = "ItemDefinition", menuName = "Trash Heist/Scriptable Objects/Item Definition", order = 1)]
public class ItemDefinition : ScriptableObject
{
    public string itemName;
    public Sprite itemSprite;
    public TrashHeistNamingItem itemEnum;
}
