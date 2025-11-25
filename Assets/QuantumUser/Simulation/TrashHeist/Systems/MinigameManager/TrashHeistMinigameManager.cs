using Photon.Deterministic;
using Quantum.Devhouse;
using UnityEngine.Scripting;
using Int32 = System.Int32;

namespace Quantum.TrashHeist
{
    [Preserve]
    public unsafe class TrashHeistMinigameManager : SystemMainThread, ISignalTriggerMinigame, ISignalOnPlayerCompleteMinigame, ISignalOnPlayerMinigameScoreChanged
    {
        public override void OnInit(Frame f)
        {
            MinigameManagerSystemData* minigameData;
            
            if (f.TryGetSingletonEntityRef<MinigameManagerSystemData>(out EntityRef entityRef))
            {
                f.Global->minigameManager = entityRef;
                minigameData = f.Unsafe.GetPointer<MinigameManagerSystemData>(f.Global->minigameManager);
            }
            else
            {
                f.Global->minigameManager = f.Create();
                minigameData = f.Unsafe.GetOrAddSingletonPointer<MinigameManagerSystemData>(f.Global->minigameManager);
            }
            
            minigameData->InitializeMinigameManager(f);
        }
        
        public override void Update(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out MinigameManagerSystemData* sysData))
                return;
            
            if (sysData->inMinigame && sysData->currentMinigame.timedMinigame)
            {
                if (sysData->currentMinigame.timerDelay.HasStoppedThisFrame(f))
                    sysData->StartCountdownTimer(f, sysData->currentMinigame.currentMinigame);
                else if(sysData->currentMinigame.countdownTimer.HasStoppedThisFrame(f))
                    sysData->StartMinigameTimer(f, sysData->currentMinigame.currentMinigame);
                else if (sysData->currentMinigame.minigameTimer.HasStoppedThisFrame(f))
                    sysData->FinishMinigameFromTimer(f);
            }
        }
        
        public void TriggerMinigame(Frame f, PlayerRef player, MinigameDefinitionAsset minigameAsset)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out MinigameManagerSystemData* sysData))
                return;
            
            if (!f.TryFindAsset(sysData->dataAsset, out MinigameManagerData managerData))
                return;

            if (!managerData.canTriggerMinigames)
            {
                BetterLog.Log(f, "Minigames Turned Off, will not start minigame");
            }
            
            BetterLog.Log(f, $"Starting {minigameAsset.minigameID.ToString()} minigame - triggered by {player}");
            
            sysData->StartMinigame(f, player, minigameAsset);
        }
        
        public void OnPlayerCompleteMinigame(Frame f, PlayerRef player)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out MinigameManagerSystemData* sysData))
                return;

            if (sysData->currentMinigame.firstPlayerDoneFinishesMinigame)
            {
                if (sysData->currentMinigame.playThroughWholeTimer)
                    return;
                
                sysData->FinishMinigameFromFirstPlayer(f, true, player, sysData->minigameScoreByPlayer[player]);
            }
            else
            {
                sysData->CompleteMinigameForPlayer(player);
                
                if (sysData->AllPlayersCompletedMinigame(f))
                {
                    sysData->FinishMinigameFromGroupFinish(f, true);
                }
            }
        }

        public void OnPlayerMinigameScoreChanged(Frame f, PlayerRef player, FP change)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out MinigameManagerSystemData* sysData))
                return;
            
            sysData->UpdatePlayerMinigameScore(player, change);
        }
    }
}
