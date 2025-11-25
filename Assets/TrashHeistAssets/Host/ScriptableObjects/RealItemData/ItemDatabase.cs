using Quantum;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "ItemDefinition", menuName = "Trash Heist/Scriptable Objects/Item Database", order = 1)]
public class ItemDatabase : ScriptableObject
{
    public List<ItemDefinition> allItems;

    private Dictionary<TrashHeistNamingItem, ItemDefinition> itemLookup;

    private void OnEnable()
    {
        var duplicates = allItems
        .GroupBy(i => i.itemEnum)
        .Where(g => g.Count() > 1)
        .ToList();

        if (duplicates.Count > 0)
        {
            Debug.LogWarning("[ItemDatabase] Duplicate itemEnums detected:\n" +
                             string.Join("\n", duplicates.Select(d => $"{d.Key}: {d.Count()} times")));
        }

        // Build dictionary for faster lookup
        itemLookup = allItems
            .Where(item => item != null)
            .GroupBy(item => item.itemEnum)
            .ToDictionary(g => g.Key, g => g.First());

        foreach (var pair in itemLookup)
        {
            Debug.Log($"[ItemDatabase] {pair.Key} mapped to item {pair.Value.itemName} with sprite {pair.Value.itemSprite}");
        }
    }

    public ItemDefinition GetItemByEnum(TrashHeistNamingItem itemEnum)
    {
        if (itemLookup == null || !itemLookup.TryGetValue(itemEnum, out var item))
        {
            Debug.LogWarning($"ItemDatabase: No ItemDefinition found for enum {itemEnum}");
            return null;
        }

        return item;
    }

    public bool TryGetDefinitionFromEnum(TrashHeistNamingItem itemEnum, out ItemDefinition item)
    {
        item = GetItemByEnum(itemEnum);
        return item != null;
    }
}
