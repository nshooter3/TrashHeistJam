using Photon.Deterministic;
using Quantum.Collections;
using Quantum.Devhouse;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Quantum.TrashHeist
{
    [Preserve]
    public unsafe class TrashHeistStatTrackingManager : SystemMainThread, ISignalOnPlayerTriggerObjective, ISignalTriggerMinigame, ISignalOnGameStateChanged
    {
        public override void OnInit(Frame f)
        {
            StatTrackingManagerSystemData* statTrackingData;

            if (f.TryGetSingletonEntityRef<StatTrackingManagerSystemData>(out EntityRef entityRef))
            {
                f.Global->statTrackingManager = entityRef;
                statTrackingData = f.Unsafe.GetPointer<StatTrackingManagerSystemData>(f.Global->statTrackingManager);
            }
            else
            {
                f.Global->statTrackingManager = f.Create();
                statTrackingData = f.Unsafe.GetOrAddSingletonPointer<StatTrackingManagerSystemData>(f.Global->statTrackingManager);
            }

            statTrackingData->InitializeStatTrackingManager(f);
        }

        public override void Update(Frame f)
        {

        }

        public void OnPlayerTriggerObjective(Frame f, PlayerRef player)
        {
            if (f.Unsafe.TryGetPointer<StatTrackingManagerSystemData>(f.Global->statTrackingManager, out var data))
            {
                data->IncrementHeistStarsCollected(player);
            }
        }

        public void TriggerMinigame(Frame f, PlayerRef player, MinigameDefinitionAsset minigameAsset)
        {
            if (f.Unsafe.TryGetPointer<StatTrackingManagerSystemData>(f.Global->statTrackingManager, out var data))
            {
                data->IncrementMinigamesCompleted(player);
            }
        }

        public void OnGameStateChanged(Frame f, TrashHeistGameState newState)
        {
            if (newState == TrashHeistGameState.HeistResults)
            {
                if (f.Unsafe.TryGetPointer<StatTrackingManagerSystemData>(f.Global->statTrackingManager, out var data))
                {
                    data->GetTotalStatFromMissions(f);
                }

            }
        }
    }
}
