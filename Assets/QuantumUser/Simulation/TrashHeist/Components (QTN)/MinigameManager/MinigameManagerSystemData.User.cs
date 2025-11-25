using System.Collections.Generic;
using Photon.Deterministic;
using Quantum.Collections;
using Quantum.Devhouse;
using Quantum.TrashHeist;
using UnityEngine;

namespace Quantum
{
    public unsafe partial struct MinigameManagerSystemData
    {
        #region Init
        
        internal void InitializeMinigameManager(Frame f)
        {
            if(f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig config))
                dataAsset = config.minigameManagerData;
        }
        
        #endregion
        #region Minigames Core

        internal void StartMinigame(Frame f, PlayerRef player, MinigameDefinitionAsset minigame)
        {
            ResetPlayerMinigamesCompleted();
            ResetPlayerMinigameScore();
            
            currentMinigame.timedMinigame = minigame.timed;
            currentMinigame.timerDelay = FrameTimer.FromSeconds(f, minigame.timed ? minigame.timerStartDelay : 0);
            currentMinigame.currentMinigame = minigame.minigameID;
            currentMinigame.triggeringPlayer = player;
            currentMinigame.firstPlayerDoneFinishesMinigame = minigame.firstPlayerDoneFinishesMinigame;
            currentMinigame.playThroughWholeTimer = minigame.playThroughEntireTimer;

            DeterminePatternToMatch(f, minigame);
            
            inMinigame = true;
            
            f.Signals.OnMinigameStarted(minigame.minigameID);
            f.Events.OnMinigameStarted(minigame.minigameID);
        }
        
        internal void StartCountdownTimer(Frame f, TrashHeistMinigame minigame)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out MinigameManagerSystemData* mSysData))
                return;
            
            if (!f.TryFindAsset(mSysData->dataAsset, out MinigameManagerData managerData))
                return;
            
            if (!managerData.TryGetMinigameFromEnum(minigame, out MinigameDefinitionAsset minigameData))
                return;
            
            currentMinigame.countdownTimer = FrameTimer.FromSeconds(f, minigameData.timed? minigameData.countdownTime : 0);
            
            f.Events.OnMinigameCountdownStart(currentMinigame.currentMinigame);
        }

        internal void StartMinigameTimer(Frame f, TrashHeistMinigame minigame)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out MinigameManagerSystemData* mSysData))
                return;
            
            if (!f.TryFindAsset(mSysData->dataAsset, out MinigameManagerData managerData))
                return;
            
            if (!managerData.TryGetMinigameFromEnum(minigame, out MinigameDefinitionAsset minigameData))
                return;
            
            currentMinigame.minigameTimer = FrameTimer.FromSeconds(f, minigameData.timed? minigameData.minigameTime : 0);
            
            f.Events.OnMinigameStartPlay();
        }

        internal void CompleteMinigameForPlayer(PlayerRef player)
        {
            playersCompletedMinigame[player] = true;
        }

        public bool AllPlayersCompletedMinigame(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return false;
            
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return false;

            foreach (PlayerRef player in validPlayersList)
            {
                if (f.IsPlayerHost(player) || !f.IsPlayerConnected(player) || tmSysData->IsPlayerEscaped(player))
                    continue;

                if (!playersCompletedMinigame[player])
                    return false;
            }

            return true;
        }
        
        public bool HasOnePlayerCompletedMinigame(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return false;
            
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return false;

            foreach (PlayerRef player in validPlayersList)
            {
                if (f.IsPlayerHost(player) || !f.IsPlayerConnected(player) || tmSysData->IsPlayerEscaped(player))
                    continue;

                if (playersCompletedMinigame[player])
                    return true;
            }

            return false;
        }

        internal void FinishMinigameFromTimer(Frame f)
        {
            if (currentMinigame.playThroughWholeTimer)
            {
                //bool success = HasOnePlayerCompletedMinigame(f);
                //BetterLog.Log(f, $"Minigame played through whole timer, has a player finished?: {success}");
                
                //can no longer fail minigames - person with highest score wins
                FinishMinigameFromGroupFinish(f, true);
            }
            else
            {
                FailMinigame(f);
            }
        }

        internal void FinishMinigameFromFirstPlayer(Frame f, bool success, PlayerRef winningPlayer, FP winningScore)
        {
            BetterLog.Log(f, $"Finishing Minigame from First Player Finish, Winner: {winningPlayer}");
            
            f.Signals.OnMinigameFinished(success, winningPlayer, winningScore);
            f.Events.OnMinigameFinished(success, winningPlayer, winningScore);
            
            //ResetMinigameData(f);
            inMinigame = false;
        }

        internal void FinishMinigameFromGroupFinish(Frame f, bool success)
        {
            BetterLog.Log(f, $"Finishing Minigame From Group Finish: {success}");
            
            PlayerRef winningPlayer = success ? GetWinningPlayer(f) : PlayerRef.None;
            FP winningScore = minigameScoreByPlayer[winningPlayer];
            
            BetterLog.Log(f, $"Winning Player: {winningPlayer} | Score: {winningScore}");

            f.Signals.OnMinigameFinished(success, winningPlayer, winningScore);
            f.Events.OnMinigameFinished(success, winningPlayer, winningScore);
            
            //ResetMinigameData(f);
            inMinigame = false;
        }

        internal void FailMinigame(Frame f)
        {
            f.Signals.OnMinigameFinished(false, PlayerRef.None, FP._0);
            f.Events.OnMinigameFinished(false, PlayerRef.None, FP._0);
            
            //ResetMinigameData(f);
            inMinigame = false;
        }

        internal PlayerRef GetWinningPlayer(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return PlayerRef.None;
            
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return PlayerRef.None;

            if (!f.TryGetValidNonHostPlayers(out List<PlayerRef> validNonHostPlayers))
                return PlayerRef.None;
            
            if (validPlayersList.Count <= 0)
                return PlayerRef.None;
            
            PlayerRef winningPlayer = validNonHostPlayers[0];

            foreach (PlayerRef player in validNonHostPlayers)
            {
                if (f.IsPlayerHost(player) || !f.IsPlayerConnected(player) || tmSysData->IsPlayerEscaped(player))
                    continue;

                FP currentWinnerScore = minigameScoreByPlayer[winningPlayer];
                FP currentPlayerScore = minigameScoreByPlayer[player];

                if (currentPlayerScore > currentWinnerScore)
                {
                    winningPlayer = player;
                }
                else if (currentPlayerScore == currentWinnerScore)
                {
                    bool keepCurrentWinner = f.RNG->Next(0, 1) % 2 == 0;

                    if (!keepCurrentWinner)
                    {
                        minigameScoreByPlayer[player] += 1;
                        winningPlayer = player;
                    }
                    else
                    {
                        minigameScoreByPlayer[winningPlayer] += 1;
                    }
                }
            }
            
            return winningPlayer;
        }

        internal void ResetMinigameData(Frame f)
        {
            inMinigame = false;
            
            ResetPlayerMinigamesCompleted();
            ResetPlayerMinigameScore();
            
            currentMinigame.timedMinigame = false;
            currentMinigame.minigameTimer = FrameTimer.FromSeconds(f, 0);
            currentMinigame.currentMinigame = TrashHeistMinigame.None;
            currentMinigame.triggeringPlayer = PlayerRef.None;
            currentMinigame.minigamePatternToMatch = 0;
            currentMinigame.playThroughWholeTimer = false;
            currentMinigame.firstPlayerDoneFinishesMinigame = false;
        }

        internal void ResetPlayerMinigamesCompleted()
        {
            for(int i = 0; i < playersCompletedMinigame.Length; i++)
            {
                playersCompletedMinigame[i] = false;
            }
        }

        internal void UpdatePlayerMinigameScore(PlayerRef player, FP scoreChange)
        {
            minigameScoreByPlayer[player] += scoreChange;
        }
        
        internal void ResetPlayerMinigameScore()
        {
            for(int i = 0; i < minigameScoreByPlayer.Length; i++)
            {
                minigameScoreByPlayer[i] = FP._0;
            }
        }

        #endregion
        #region Minigames Unique

        private void DeterminePatternToMatch(Frame f, MinigameDefinitionAsset minigame)
        {
            if(minigame.minigameID == TrashHeistMinigame.WallSafe)
                CreateSafeCode(f);
        }

        private void CreateSafeCode(Frame f)
        {
            currentMinigame.minigamePatternToMatch = f.RNG->NextInclusive(1000, 9999);
        }

        #endregion
    }
}
