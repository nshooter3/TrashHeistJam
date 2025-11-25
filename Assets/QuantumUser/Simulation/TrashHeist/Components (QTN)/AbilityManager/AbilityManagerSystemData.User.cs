using System;
using System.Collections.Generic;
using Photon.Deterministic;
using Quantum.Collections;
using Quantum.Devhouse;
using Quantum.TrashHeist;
using UnityEditor;
using UnityEngine;

namespace Quantum
{
    public unsafe partial struct AbilityManagerSystemData
    {
        #region Core Methods
        
        internal void InitializeAbilityManager(Frame f)
        {
            if (f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig config))
            {
                dataAsset = config.abilityManagerData;
            }
        }

        #endregion
        #region Ability
        internal void StorePlayerAbility(Frame f, PlayerRef player, Ability abilityEffect)
        {
            abilityByPlayer[player] = abilityEffect;
            f.Signals.OnPlayerAbilityChanged(player, abilityEffect);
            f.Events.OnPlayerAbilityChanged(player, abilityEffect);
        }

        public bool AreAllAbilitiesChosen(Frame f)
        {
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return false;

            foreach (PlayerRef player in validPlayersList)
            {
                if (f.IsPlayerHost(player))
                    continue;

                if (abilityByPlayer[player] == null)
                    return false;
            }

            return true;
        }

        internal void EnsureHistoryListsAllocated(Frame f)
        {
            for (int i = 0; i < abilityHistoryByPlayer.Length; i++)
            {
                var hist = abilityHistoryByPlayer[i];
                if (!f.TryResolveList(hist.abilities, out _))
                {
                    hist.abilities = f.AllocateList<AssetRef<Ability>>(4);
                    abilityHistoryByPlayer[i] = hist; // write back the mutated struct
                }
            }
        }

        internal void AppendAbilityToHistory(Frame f, PlayerRef player, AssetRef<Ability> abilityRef)
        {
            var hist = abilityHistoryByPlayer[player];
            if (!f.TryResolveList(hist.abilities, out QList<AssetRef<Ability>> list))
            {
                hist.abilities = f.AllocateList<AssetRef<Ability>>(4);
                abilityHistoryByPlayer[player] = hist;
                f.TryResolveList(hist.abilities, out list);
            }
            list.Add(abilityRef);
        }

        internal void ResetAbilityHistory(Frame f)
        {
            for (int i = 0; i < abilityHistoryByPlayer.Length; i++)
            {
                var hist = abilityHistoryByPlayer[i];
                if (f.TryResolveList(hist.abilities, out QList<AssetRef<Ability>> list))
                {
                    list.Clear();
                }
            }
        }

        internal void ResetAllPlayerAbilities(Frame f)
        {
            for (int i = 0; i < abilityByPlayer.Length; i++)
            {
                abilityByPlayer[i] = null;
            }
        }

        internal bool HasBeenShownOnce(Frame f, Ability a)
        {
            if (a == null) return false;

            if (!f.TryResolveList(shownOnceAbilities, out Quantum.Collections.QList<AssetRef<Ability>> list))
                return false;

            var aref = new AssetRef<Ability>(a);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == aref.Id)
                    return true;
            }
            return false;
        }

        internal void MarkShownOnce(Frame f, Ability a)
        {
            if (a == null) return;
            if (!a.showOncePerHeist) return; 

            if (!f.TryResolveList(shownOnceAbilities, out Quantum.Collections.QList<AssetRef<Ability>> list))
                shownOnceAbilities = f.AllocateList<AssetRef<Ability>>(8);

            // re-resolve after allocate
            f.TryResolveList(shownOnceAbilities, out list);

            var aref = new AssetRef<Ability>(a);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == aref.Id)
                    return; // already recorded
            }
            list.Add(aref);
        }

        internal void ResetShownOnce(Frame f)
        {
            if (f.TryResolveList(shownOnceAbilities, out Quantum.Collections.QList<AssetRef<Ability>> list))
                list.Clear();
        }

        #endregion

    }
}
