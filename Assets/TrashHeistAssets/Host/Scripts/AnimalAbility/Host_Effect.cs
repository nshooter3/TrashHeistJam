using System.Collections.Generic;
using System;
using UnityEngine;
using Sirenix.OdinInspector;
using Sirenix.Serialization;

[CreateAssetMenu(fileName = "Effect", menuName = "Trash Heist/Scriptable Objects/Effect")]
public class Host_Effect : ScriptableObject
{
    [Serializable]
    public struct AttributeMultiplierEntry
    {
        public EAttributeName attribute;
        public float multiplier;
    }

    [SerializeField] private List<AttributeMultiplierEntry> multipliers = new();

    [Header("Tags (prefix matching, e.g., Tag.Buff.Size, Tag.Debuff.Slow)")]
    [SerializeField] private List<string> tags = new List<string>();

    [Header("Duration (turns)")]
    [Tooltip("-1 = infinite")]
    [SerializeField] private int initialDuration = -1;

    // runtime
    [NonSerialized] private int _remainingDuration;

    private void OnEnable()
    {
        // ScriptableObjects persist; make sure runtime fields start clean
        ResetRuntime();
    }

    public void ResetRuntime()
    {
        _remainingDuration = initialDuration;
    }

    public int RemainingDuration => initialDuration < 0 ? int.MaxValue : _remainingDuration;
    public bool IsInfinite => initialDuration < 0;

    public bool TryGetAttributeModification(EAttributeName attr, out float multiplier)
    {
        for (int i = 0; i < multipliers.Count; i++)
            if (multipliers[i].attribute == attr) { multiplier = multipliers[i].multiplier; return true; }
        multiplier = 1f;
        return false;
    }

    public bool HasTagPrefix(string prefix)
    {
        if (string.IsNullOrEmpty(prefix)) return false;
        if (tags == null || tags.Count == 0) return false;

        for (int i = 0; i < tags.Count; i++)
        {
            var t = tags[i];
            if (!string.IsNullOrEmpty(t) && t.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Reduce duration by amount (default 1). Returns true if expired and should be removed.
    /// Infinite effects never expire.
    /// </summary>
    public bool ReduceDuration(int amount = 1)
    {
        if (IsInfinite) return false;

        _remainingDuration -= Mathf.Abs(amount);
        return _remainingDuration <= 0;
    }
}
