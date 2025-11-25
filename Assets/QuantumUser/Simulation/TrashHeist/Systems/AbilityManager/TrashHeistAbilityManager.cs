using System;
using System.Collections.Generic;
using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine;
using UnityEngine.Scripting;

namespace Quantum.TrashHeist
{
    [Preserve]
    public unsafe class TrashHeistAbilityManager : SystemMainThread, ISignalOnGameStateChanged, ISignalSetPlayerAbility
    {
        #region Core Methods
        
        public override void OnInit(Frame f)
        {
            AbilityManagerSystemData* abilityManagerData;
            
            if (f.TryGetSingletonEntityRef<AbilityManagerSystemData>(out EntityRef entityRef))
            {
                f.Global->abilityManager = entityRef;
                abilityManagerData = f.Unsafe.GetPointer<AbilityManagerSystemData>(f.Global->abilityManager);
            }
            else
            {
                f.Global->abilityManager = f.Create();
                abilityManagerData = f.Unsafe.GetOrAddSingletonPointer<AbilityManagerSystemData>(f.Global->abilityManager);
            }

            abilityManagerData->InitializeAbilityManager(f);
        }
        
        public override void Update(Frame f)
        {

        }
        
        #endregion
        #region Quantum Callbacks
         
        public void OnGameStateChanged(Frame f, TrashHeistGameState newState)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out AbilityManagerSystemData* sysData))
                return;
            
            switch (newState)
            {
                // TODO: uncomment this when we have a level progression, this is to reset the abilities per heist
                //case TrashHeistGameState.HeistIntro:
                //    sysData->ResetAbilityHistory(f);
                //    sysData->ResetShownOnce(f);
                //    break;
                case TrashHeistGameState.LoadMission:
                    //sysData->ResetAllPlayerClasses(f);
                    sysData->ResetAllPlayerAbilities(f);
                    break;

                case TrashHeistGameState.DecideAbility:
                    Log.Info("[ABILITY] Entered decide ability");
                    if (!f.TryFindAsset(sysData->dataAsset.Id, out AbilityManagerData data))
                    {
                        Log.Info("[ABILITY] can't find ability data asset");
                        return;
                    }

                    // if abilities can't be triggered, skip
                    if (!data.canTriggerAbility)
                    {
                        Log.Info("[ABILITY] Ability selection disabled, skipping.");
                        if (f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                        {
                            gmSysData->TryProgressToNextState(f);
                        }
                        return;
                    }

                    // resolve Quantum list handle declared on AbilityManagerSystemData (.qtn)
                    var allAbilitiesHandle = sysData->allAbilities;
                    if (!f.TryResolveList(allAbilitiesHandle, out var allAbilitiesList))
                    {
                        Log.Info("[ABILITY] can't resolve list");
                        return;
                    }

                    allAbilitiesList.Clear();

                    // make a deterministic pool from data.availableAbilities (asset)
                    var abilitiesPool = new List<Ability>(data.allAbilities);
                    abilitiesPool.RemoveAll(x => x == null);

                    // filter out once-per-heist abilities that were already shown
                    abilitiesPool.RemoveAll(a => a != null && a.showOncePerHeist && sysData->HasBeenShownOnce(f, a));

                    // deterministic Fisher–Yates with Quantum RNG
                    for (int i = abilitiesPool.Count - 1; i > 0; i--)
                    {
                        int j = f.RNG->Next(0, i + 1);
                        (abilitiesPool[i], abilitiesPool[j]) = (abilitiesPool[j], abilitiesPool[i]);
                    }

                    // pick up to 3
                    Ability option1 = abilitiesPool.Count > 0 ? abilitiesPool[0] : null;
                    Ability option2 = abilitiesPool.Count > 1 ? abilitiesPool[1] : null;
                    Ability option3 = abilitiesPool.Count > 2 ? abilitiesPool[2] : null;

                    // record what's been offered this heist
                    if (option1 != null) sysData->MarkShownOnce(f, option1);
                    if (option2 != null) sysData->MarkShownOnce(f, option2);
                    if (option3 != null) sysData->MarkShownOnce(f, option3);

                    // store chosen in list for debugging/inspection
                    if (option1 != null) allAbilitiesList.Add(option1);
                    if (option2 != null) allAbilitiesList.Add(option2);
                    if (option3 != null) allAbilitiesList.Add(option3);

                    Log.Info($"[ABILITY] Options: {option1}, {option2}, {option3}");

                    // Broadcast to everyone (synced event)
                    f.Signals.OnShowAbilityOptions(option1, option2, option3);
                    f.Events.OnShowAbilityOptions(option1, option2, option3);
                    break;
                
                default:
                    break;
            }
        }

        public void SetPlayerAbility(Frame f, PlayerRef player, Ability abilityEffect)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out AbilityManagerSystemData* sysData))
                return;

            sysData->StorePlayerAbility(f, player, abilityEffect);

            // append current pick to cumulative history
            var chosenRef = sysData->abilityByPlayer[player];
            sysData->AppendAbilityToHistory(f, player, chosenRef);

            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;

            if (gmSysData->currentState.state != TrashHeistGameState.DecideAbility)
                return;

            if (sysData->AreAllAbilitiesChosen(f))
            {
                f.Signals.OnAllPlayerAbilitiesSelected();
                f.Events.OnAllPlayerAbilitiesSelected();

                gmSysData->TryProgressToNextState(f);
            }
        }
        #endregion
        #region Helpers

        #endregion
    }
}
