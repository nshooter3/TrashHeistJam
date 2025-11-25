using Quantum;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

public class Host_AnimalAbilityHandler : MonoBehaviour, IAbilityOwner
{
    [Title("Attributes")]
    [SerializeField] private Host_AttributeSet attributeSet = new Host_AttributeSet();

    [Title("Runtime State")]
    [SerializeField] private List<Host_Effect> currentEffects = new List<Host_Effect>();     // runtime instances
    [SerializeField] private List<Ability> currentAbilities = new List<Ability>();

    public Host_AttributeSet Attributes => attributeSet;
    public IReadOnlyList<Host_Effect> CurrentEffects => currentEffects;
    public IReadOnlyList<Ability> CurrentAbilities => currentAbilities;

    // flight ability
    private bool hasFlightAbility = false;
    public bool HasFlightAbility => hasFlightAbility;

    // immoveable ability (opossum special ability)
    private bool hasImmovableAbility = false;
    public bool HasImmovableAbility => hasImmovableAbility;

    // clone ability (roach special ability)
    private bool hasCloneAbility = false;
    public bool HasCloneAbility => hasCloneAbility;

    public int currentSpeedStat { get; private set; }
    public int currentStrengthStat { get; private set; }
    public int currentDefenseStat { get; private set; }

    // --- Stat overrides (ability-driven, not class data) ---
    private int? defenseOverride = null;
    private const string TAG_DEFENSE_ZERO = "Tag.Override.Defense.Zero";
    private const string TAG_ABILITY_FLIGHT = "Tag.Ability.Flight";
    private const string TAG_ABILITY_IMMOVABLE = "Tag.Ability.Immovable";
    private const string TAG_ABILITY_CLONE = "Tag.Ability.Clone";

    private void Awake()
    {
        attributeSet.InitializeIfNeeded();
        attributeSet.RecalculateFromEffects(currentEffects);
        ApplyEffectDrivenOverrides();
    }

    // ===== Interface bridge for abilities =====
    public bool TryGrantEffectToOwner(ScriptableObject effect)
    {
        if (effect is Host_Effect e)
        {
            GrantEffectToOwner(e);
            return true;
        }
        return false;
    }

    // -------- Effects --------

    /// <summary>Add an effect to the owner and recompute attributes.</summary>
    public void GrantEffectToOwner(Host_Effect effectAsset)
    {
        if (!effectAsset) return;

        // Clone to get per-owner runtime duration/state
        var instance = Instantiate(effectAsset);
        instance.ResetRuntime();

        currentEffects.Add(instance);
        attributeSet.RecalculateFromEffects(currentEffects);
        ApplyEffectDrivenOverrides();
    }

    /// <summary>Tick durations; remove expired; recompute attributes if anything changed.</summary>
    public void DecrementEffectDurationsAndCleanup(int amount = 1)
    {
        bool changed = false;
        for (int i = currentEffects.Count - 1; i >= 0; i--)
        {
            var eff = currentEffects[i];
            if (eff == null) { currentEffects.RemoveAt(i); changed = true; continue; }

            if (eff.ReduceDuration(amount))
            {
                currentEffects.RemoveAt(i);
                changed = true;
            }
        }

        if (changed)
        {
            attributeSet.RecalculateFromEffects(currentEffects);
            ApplyEffectDrivenOverrides();
        }
    }

    private void ApplyEffectDrivenOverrides()
    {
        bool forceZeroDefense = false;
        bool flight = false;
        bool immovable = false;
        bool clone = false;

        for (int i = 0; i < currentEffects.Count; i++)
        {
            var e = currentEffects[i];
            if (e == null) continue;

            if (e.HasTagPrefix(TAG_DEFENSE_ZERO)) forceZeroDefense = true;
            if (e.HasTagPrefix(TAG_ABILITY_FLIGHT)) flight = true;
            if (e.HasTagPrefix(TAG_ABILITY_IMMOVABLE)) immovable = true;
            if (e.HasTagPrefix(TAG_ABILITY_CLONE)) clone = true;
        }

        defenseOverride = forceZeroDefense ? 0 : (int?)null;
        hasFlightAbility = flight;
        hasImmovableAbility = immovable;
        hasCloneAbility = clone;
    }

    public bool ContainsTag(string tagPrefix)
    {
        if (string.IsNullOrEmpty(tagPrefix)) return false;
        for (int i = 0; i < currentEffects.Count; i++)
        {
            var e = currentEffects[i];
            if (e != null && e.HasTagPrefix(tagPrefix))
                return true;
        }
        return false;
    }

    public bool TryGetAttributeValue(EAttributeName attr, out float value)
    {
        return attributeSet.TryGetAttribute(attr, out value);
    }

    // -------- Abilities --------

    public void AddAbility(Ability ability)
    {
        if (!ability) return;

        if (!currentAbilities.Contains(ability))
            currentAbilities.Add(ability);

        ability.OnGranted(this);
    }

    public void RemoveAbility(Ability ability)
    {
        if (!ability) return;

        if (currentAbilities.Remove(ability))
        {
            ability.OnAbilityRemoved(this);
        }
    }

    // Fan-out hooks can call from animal scripts or game flow:
    public void NotifyRoundStart(int roundNumber)
    {
        for (int i = 0; i < currentAbilities.Count; i++)
            currentAbilities[i]?.OnRoundStart(roundNumber);
    }

    public void NotifyRoundEnd(int roundNumber)
    {
        for (int i = 0; i < currentAbilities.Count; i++)
            currentAbilities[i]?.OnRoundEnd(roundNumber);
    }


    private void CallExecuteOnObjectForAllAbilities()
    {
        foreach (Ability ability in currentAbilities)
        {
            ability.ExecuteOnObject(gameObject);
        }
    }

    public void UpdateStats(int newSpeed, int newStrength, int newDefense)
    {
        currentSpeedStat = newSpeed;
        currentStrengthStat = newStrength;
        currentDefenseStat = newDefense;
    }

    /// <summary>returns the current LaunchPower attribute multiplier (items/effects). Defaults to 1.</summary>
    public float GetLaunchPowerAttributeMultiplier()
    {
        if (attributeSet.TryGetAttribute(EAttributeName.LaunchPower, out float v))
            return v;
        return 1f;
    }

    public float GetStrengthAttributeMultiplier()
    {
        return attributeSet.TryGetAttribute(EAttributeName.Strength, out float v) ? v : 1f;
    }

    public float GetDefenseAttributeMultiplier()
    {
        return attributeSet.TryGetAttribute(EAttributeName.Defense, out float v) ? v : 1f;
    }

    /// <summary>
    /// Total launch-speed multiplier = stat-driven multiplier x attribute-driven multiplier.
    /// Keep stats as baseline; effects live in attributes.
    /// </summary>
    public float GetTotalLaunchSpeedMultiplier()
    {
        float attrMul = GetLaunchPowerAttributeMultiplier();
        //Debug.Log($"[ABILITY] FOR LAUNCH SPEED stat mult is {currentSpeedStat} | ability mult is {attrMul}");
        return currentSpeedStat * attrMul;
    }

    public void SetDefenseOverride(int? value)
    {
        defenseOverride = value;     // null = no override, otherwise use provided value
    }
}
