using System.Collections.Generic;

using Quantum;

using UnityEngine;

using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Coroutines.TaskRoutines;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.Events;

[Serializable]
public class AttributeChangedEvent : UnityEvent<EAttributeName, float> { }

public class Host_AttributeSet : DevhouseMonoBehaviour
{
    [SerializeField]
    private Dictionary<EAttributeName, float> baseAttributes = new Dictionary<EAttributeName, float> {};

    // Runtime cache of computed values (base * multipliers from Effects)
    private readonly Dictionary<EAttributeName, float> modifiedAttributes =
        new Dictionary<EAttributeName, float>();

    public AttributeChangedEvent OnAttributeValueChanged = new AttributeChangedEvent();

    public void InitializeIfNeeded()
    {
        foreach (EAttributeName name in Enum.GetValues(typeof(EAttributeName)))
        {
            if (!baseAttributes.ContainsKey(name))
                baseAttributes[name] = 1f;

            if (!modifiedAttributes.ContainsKey(name))
                modifiedAttributes[name] = baseAttributes[name];
        }
    }

    public bool TryGetAttribute(EAttributeName attr, out float value)
    {
        InitializeIfNeeded();

        if (modifiedAttributes.TryGetValue(attr, out value))
            return true;

        // Shouldn’t happen, but keep it safe.
        value = 1f;
        return false;
    }

    public float GetAttribute(EAttributeName attr)
    {
        InitializeIfNeeded();
        return modifiedAttributes.TryGetValue(attr, out var v) ? v : 1f;
    }

    /// <summary>
    /// Recompute modified values from base × (all effect multipliers).
    /// Call this any time effects are added/removed/updated.
    /// </summary>
    public void RecalculateFromEffects(IReadOnlyList<Host_Effect> effects)
    {
        InitializeIfNeeded();

        foreach (var kvp in baseAttributes)
        {
            var attr = kvp.Key;
            float previous = modifiedAttributes[attr];
            float current = kvp.Value;

            if (effects != null)
            {
                for (int i = 0; i < effects.Count; i++)
                {
                    var eff = effects[i];
                    if (eff != null && eff.TryGetAttributeModification(attr, out float mult))
                        current *= mult;
                }
            }

            if (!Mathf.Approximately(previous, current))
            {
                modifiedAttributes[attr] = current;
                OnAttributeValueChanged?.Invoke(attr, current);
            }
            else
            {
                modifiedAttributes[attr] = current;
            }
        }
    }

    /// <summary> Helper for inspectors / authoring. </summary>
    public void SetBase(EAttributeName attr, float value)
    {
        baseAttributes[attr] = value;
        if (!modifiedAttributes.ContainsKey(attr))
            modifiedAttributes[attr] = value;
    }

    public float GetBase(EAttributeName attr)
    {
        return baseAttributes.TryGetValue(attr, out var v) ? v : 1f;
    }
}
