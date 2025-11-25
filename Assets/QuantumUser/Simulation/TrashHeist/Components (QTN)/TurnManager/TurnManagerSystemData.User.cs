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
    public unsafe partial struct TurnManagerSystemData
    {
        #region Core Methods
        
        internal void InitializeTurnManager(Frame f)
        {
            if (f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig config))
            {
                dataAsset = config.turnManagerData;
            }

            shouldDrawTrajectories = false;
            currentHeistRound.roundNumber = 0;

            for (int i = 0; i < turnOrder.Length; i++)
            {
                turnOrder[i] = i;
            }
        }

        #endregion
        #region Classes
        
        internal void StorePlayerClass(Frame f, PlayerRef player, AnimalClasses aClass)
        {
            classByPlayer[player] = aClass;
            
            f.Signals.OnPlayerClassChanged(player, aClass);
            f.Events.OnPlayerClassChanged(player, aClass);
        }

        public bool AreAllClassesChosen(Frame f)
        {
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return false;

            foreach (PlayerRef player in validPlayersList)
            {
                if (f.IsPlayerHost(player))
                    continue;
                
                if (classByPlayer[player] == AnimalClasses.None)
                    return false;
            }

            return true;
        }

        public bool IsPlayerClassChosen(PlayerRef player)
        {
            return classByPlayer[player] != AnimalClasses.None;
        }

        public AnimalClasses GetPlayerClass(Frame f, PlayerRef player)
        {
            return classByPlayer[player];
        }
        
        internal void ResetAllPlayerClasses(Frame f)
        {
            // if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
            //     return;
            //
            // foreach (PlayerRef player in validPlayersList)
            // {
            //     classByPlayer[player] = AnimalClasses.None;
            // }

            for (int i = 0; i < classByPlayer.Length; i++)
            {
                classByPlayer[i] = AnimalClasses.None;
            }
        }

        #endregion
        #region Turn

        /// <summary>
        /// Start Heist Turns Playback
        /// </summary>
        /// <param name="f"> Current Frame </param>
        internal void PlaybackCurrentHeistRound(Frame f)
        {
            //any special logic for playback starting

            if (escaping)
                turnsLeftToEscape -= 1;
            else
                turnsLeftBeforeVan -= 1;
            
            if (!TryGetNextTurn(f, out HeistTurn turn))
            {
                CurrentHeistRoundPlaybackComplete(f);
                return;
            }

            f.Signals.OnPlaybackTurn(turn);
            f.Events.OnPlaybackTurn(turn);
        }
        
        /// <summary>
        /// Playback the Next Stored Heist Turn
        /// </summary>
        /// <param name="f"> Current Frame </param>
        internal void PlaybackNextTurn(Frame f)
        {
            if (!TryGetNextTurn(f, out HeistTurn turn))
            {
                CurrentHeistRoundPlaybackComplete(f);
                return;
            }
            
            f.Signals.OnPlaybackTurn(turn);
            f.Events.OnPlaybackTurn(turn);
        }
        
        /// <summary>
        /// Playback Complete, Start Next Heist Round
        /// </summary>
        /// <param name="f"> Current Frame </param>
        private void CurrentHeistRoundPlaybackComplete(Frame f)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* sysData))
                return;
            
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return;
            
            if (!escaping && turnsLeftBeforeVan <= 0)
            {
                StartEscapeSequence(f);
            }
             
            //HandleTraitorActivation(f);

            tmSysData->useLastTurnBoost = turnsLeftToEscape == 1;
            
            if(sysData->currentState.state == TrashHeistGameState.HeistPlayback)
                sysData->TryProgressToNextState(f);
        }
        
        internal void StoreTurnDataForPlayer(Frame f, PlayerRef player)
        {
            if(!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* sysData))
                return;
            
            if (sysData->HasTurnForPlayer(f, player))
                return;
            
            QList<HeistTurn> currentTurns = GetAndValidateCurrentTurns(f);
            
            HeistTurn turn = new HeistTurn()
            {
                player = player,
                animalClass = classByPlayer[player],
                launchAngle = aimByPlayer[player].aimAngle,
                launchForce = aimByPlayer[player].power,
            };
            
            currentTurns.Add(turn);

            f.Signals.OnPlayerTurnDataLockedIn(player);
            f.Events.OnPlayerTurnDataLockedIn(player);
        }

        internal void StoreTurnDataForAllRemainingPlayers(Frame f)
        {
            if (!f.TryGetValidNonHostPlayers(out List<PlayerRef> players))
                return;
            
            foreach(PlayerRef thisPlayer in players)
            {
                if (!f.IsPlayerConnected(thisPlayer) || f.IsPlayerHost(thisPlayer) || HasTurnForPlayer(f, thisPlayer))
                {
                    continue;
                }
                
                BetterLog.Log(f, $"Didn't have turn for {thisPlayer}, storing turn data");
                StoreTurnDataForPlayer(f, thisPlayer);
            }
        }

        internal bool HasTurnForPlayer(Frame f, PlayerRef player)
        {
            QList<HeistTurn> currentTurns = GetAndValidateCurrentTurns(f);
            
            foreach (HeistTurn turn in currentTurns)
            {
                if (turn.player == player)
                    return true;
            }
            
            return false;
        }

        internal bool TryRemoveTurnDataForPlayer(Frame f, PlayerRef player)
        {
            QList<HeistTurn> currentTurns = GetAndValidateCurrentTurns(f);

            int indexToRemove = 999;

            for (var i = 0; i < currentTurns.Count; i++)
            {
                var turn = currentTurns[i];

                if (turn.player == player)
                {
                    indexToRemove = i;
                    break;
                }
            }

            if (indexToRemove < currentTurns.Count)
                currentTurns.RemoveAt(indexToRemove);
            else
                return false;

            return true;
        }

        internal bool TryGetTurnDataForPlayer(Frame f, PlayerRef player, out HeistTurn turn)
        {
            QList<HeistTurn> currentTurns = GetAndValidateCurrentTurns(f);
            
            turn = new HeistTurn();

            foreach (HeistTurn thisTurn in currentTurns)
            {
                if (thisTurn.player == player)
                {
                    turn = thisTurn;
                    return true;
                }
            }
            
            return false;
        }

        internal int GetTotalTurnsForPlayer(PlayerRef player)
        {
            return turnsByPlayer[player];
        }

        public bool AreAllTurnsSubmitted(Frame f)
        {
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> activePlayers))
                return false;

            foreach (var playerRef in activePlayers)
            {
                if (f.IsPlayerHost(playerRef))
                    continue;

                if (IsPlayerEscaped(playerRef))
                    continue;

                if (!IsPlayerTurnSubmitted(f, playerRef))
                    return false;
            }

            return true;
        }

        public bool IsPlayerTurnSubmitted(Frame f, PlayerRef player)
        {
            QList<HeistTurn> currentTurns = GetAndValidateCurrentTurns(f);

            foreach (HeistTurn turn in currentTurns)
            {
                if (turn.player == player)
                    return true;
            }

            return false;
        }
        
        private bool TryGetNextTurn(Frame f, out HeistTurn turn)
        {
            turn = new();
            
            QList<HeistTurn> currentTurns = GetAndValidateCurrentTurns(f);
            
            if (currentTurns.Count <= 0)
                return false;

            if (!TryGetNextValidPlayerTurn(f, out turn))
                return false;
            
            turnsByPlayer[turn.player] += 1;
            
            return true;
        }

        private bool TryGetNextValidPlayerTurn(Frame f, out HeistTurn turn)
        {
            turn = new();

            if (!f.TryFindAsset(dataAsset, out TurnManagerData data))
                return false;

            switch (data.turnHandlingStrategy)
            {
                case TurnHandlingStrategy.RandomTurnOrdering:
                    return TryGetNextTurnOrderTurn(f, out turn);
                
                case TurnHandlingStrategy.SubmitFirstOrdering:
                    return TryGetNextSubmittedTurn(f, out turn);
                
                case TurnHandlingStrategy.None:
                default:
                    BetterLog.LogError(f, $"No turn selection strategy for {data.turnHandlingStrategy}");
                    break;
            }

            return false;
        }

        private bool TryGetNextTurnOrderTurn(Frame f, out HeistTurn turn)
        {
            turn = new();
            
            if (turnOrder.Length <= currentTurnOrderIndex)
                return false;

            for (int i = currentTurnOrderIndex; i < turnOrder.Length; i++)
            {
                PlayerRef thisPlayer = turnOrder[i];
                if (f.IsPlayerConnected(thisPlayer) && !f.IsPlayerHost(thisPlayer) && !escapedPlayers[thisPlayer])
                {
                    if (TryGetTurnDataForPlayer(f, thisPlayer, out turn))
                    {
                        currentTurnOrderIndex = i + 1;
                        return true;
                    }
                }
            }

            return false;
        }

        private bool TryGetNextSubmittedTurn(Frame f, out HeistTurn turn)
        {
            turn = new();

            QList<HeistTurn> currentTurns = GetAndValidateCurrentTurns(f);

            if (currentSubmitOrderIndex >= currentTurns.Count)
                return false;
            
            for (int i = currentSubmitOrderIndex; i < currentTurns.Count; i++)
            {
                turn = currentTurns[i];

                PlayerRef thisPlayer = turn.player;

                if (f.IsPlayerConnected(thisPlayer) && !f.IsPlayerHost(thisPlayer) && !escapedPlayers[thisPlayer])
                {
                    currentSubmitOrderIndex++;
                    return true;
                }
                else
                {
                    currentSubmitOrderIndex++;
                    continue;
                }
            }
            
            return false;
        }

        private void ShuffleTurnOrder(Frame f)
        {
            for (int i = 0; i < turnOrder.Length; i++)
            {
                PlayerRef temp = turnOrder[i];
                int rand = f.RNG->Next(i, turnOrder.Length);
                turnOrder[i] = turnOrder[rand];
                turnOrder[rand] = temp;
            }
            
            f.Signals.OnTurnOrderShuffled();
            f.Events.OnTurnOrderShuffled();
        }
        
        #endregion
        #region Escape
        
        public bool IsPlayerEscaped(PlayerRef player)
        {
            return escapedPlayers[player];
        }
        
        public void StartEscapeSequence(Frame f)
        {
            if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
                return;
            
            turnsLeftToEscape = missionDef.numberOfTurnsToEscape;
            escaping = true;
        }

        public void SetTurnsForVan(Frame f)
        {
            if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
                return;
            
            turnsLeftBeforeVan = missionDef.numberOfTurnsToStartEscape;
        }

        internal void EscapePlayer(Frame f, PlayerRef player)
        {
            escapedPlayers[player] = true;

            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* omSysData))
                return;

            int escapedCount = NumberOfPlayersEscaped(f);

            // first 3 get a star, no early return
            //if (escapedCount <= 3)
            //{
            //    omSysData->UpdatePlayerLevelObjectives(player, 1);
            //    f.Signals.OnPlayerGainedEscapeStar(player);
            //    f.Events.OnPlayerGainedEscapeStar(player);
            //}

            if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
                return;

            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return;

            //if van is full have it drive away and end mission
            if (VanIsFull(tmSysData->totalVanSeats, f))
                f.Events.OnVanOutOfSeats();
        }

        public int NumberOfPlayersEscaped(Frame f)
        {
            int count = 0;
            
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return count;

            foreach (PlayerRef player in validPlayersList)
            {
                if (f.IsPlayerHost(player))
                    continue;
                
                if (escapedPlayers[player])
                    count++;
            }

            return count;
        }
        //call this func right at the spot that we left
        public void PenalizePlayersWhoDidNotEscape(Frame f)
        {
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayers))
                return;

            foreach (PlayerRef player in validPlayers)
            {
                if (f.IsPlayerHost(player))
                    continue;

                if (!escapedPlayers[player])
                {
                    //f.Signals.OnPlayerPenalizedForNotEscaping(player); //vfx
                    SubtractAllStars(f, player);
                }
            }
        }

        private void SubtractAllStars(Frame f, PlayerRef player)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gm))
                return;

            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* omSysData))
                return;

            //reset player level obj to 0
            int totalLevelObj = omSysData->GetLevelObjectivesForPlayer(player);

            omSysData->UpdatePlayerLevelObjectives(player, -totalLevelObj);
        }

        public bool AreAllPlayersEscaped(Frame f)
        {
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return false;

            foreach (PlayerRef player in validPlayersList)
            {
                if (f.IsPlayerHost(player))
                    continue;
                
                if (!escapedPlayers[player])
                    return false;
            }

            return true;
        }
        
        public void ResetEscapeSequence()
        {
            escaping = false;
            turnsLeftToEscape = 99;
            ResetEscapedPlayers();
        }
        
        private void ResetEscapedPlayers()
        {
            for(int i = 0; i < escapedPlayers.Length; i++)
            {
                escapedPlayers[i] = false;
            }
        }

        private bool VanIsFull(int totalVanSeats, Frame f)
        {

            //read dynamically from the van
            int totalSeatsInVan = totalVanSeats;
            int currentSeatsAvailable = totalSeatsInVan - NumberOfPlayersEscaped(f);

            if (currentSeatsAvailable == 0)
                return true;
            else
                return false;
        }

        #endregion
        #region Traitor

        public bool IsTraitorActive => currentTraitor != PlayerRef.None;

        internal void HandleTraitorActivation(Frame f)
        {
            if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
                return;

            if (!missionDef.canActivateTraitor)
                return;

            if (currentHeistRound.roundNumber + 1 <= missionDef.numberOfTurnsToActivateTraitor)
                return;

            if (IsTraitorActive)
                return;
            
            ChooseARandomTraitor(f);

            if (currentTraitor == PlayerRef.None)
                return;
            
            f.Signals.OnTraitorActivated(currentTraitor);
            f.Events.OnTraitorActivated(currentTraitor);
        }
        
        private void ChooseARandomTraitor(Frame f)
        {
            if (!f.TryGetARandomConnectedPlayer(out PlayerRef player))
                return;
            
            currentTraitor = player;
            
            BetterLog.Log(f, $"Traitor Chosen: {player}");
        }
        
        internal void TryRevealTraitor(Frame f, PlayerRef traitor, PlayerRef hitPlayer)
        {
            if (!IsTraitorActive)
                return;
            
            traitorRevealed = true;
            f.Signals.OnTraitorRevealed(traitor, hitPlayer);
            f.Events.OnTraitorRevealed(traitor, hitPlayer);
        }

        internal void ResetTraitor()
        {
            currentTraitor = PlayerRef.None;
            traitorRevealed = false;
        }
        
        #endregion
        #region Reset Rounds
        
        internal void StoreHeistRoundAndReset(Frame f)
        {
            QList<HeistRound> allRounds = GetAndValidateAllRounds(f);
            
            if(currentHeistRound.roundNumber != 0)
                allRounds.Add(currentHeistRound);

            ResetCurrentHeistRound(f);
        }

        internal void ResetHeistRoundNumber()
        {
            currentHeistRound.roundNumber = 0;
        }

        private void ResetCurrentHeistRound(Frame f)
        {
            QList<HeistTurn> currentTurns = GetAndValidateCurrentTurns(f);

            currentTurns.Clear();

            currentHeistRound.roundNumber++;

            if (!f.TryFindAsset(dataAsset, out TurnManagerData data))
                return;

            if (data.turnHandlingStrategy == TurnHandlingStrategy.RandomTurnOrdering)
            {
                currentTurnOrderIndex = 0;
                ShuffleTurnOrder(f);
            }
            
            if (data.turnHandlingStrategy == TurnHandlingStrategy.SubmitFirstOrdering)
            {
                currentSubmitOrderIndex = 0;
            }

            f.Signals.OnHeistRoundReset();
            f.Events.OnHeistRoundReset();
        }
        
        private void ResetAllStoredHeistRounds(Frame f)
        {
            QList<HeistRound> allRounds = GetAndValidateAllRounds(f);

            allRounds.Clear();
        }
        
        #endregion
        #region Get Lists

        public bool TryGetCurrentSubmittedPlayerList(Frame f, out List<PlayerRef> players)
        {
            players = new List<PlayerRef>();
                
            if (!f.TryResolveList(currentHeistRound.playerTurns, out QList<HeistTurn> currentTurns))
                return false;

            foreach (HeistTurn cTurn in currentTurns)
            {
                players.Add(cTurn.player);
            }

            return true;
        }

        private QList<HeistTurn> GetAndValidateCurrentTurns(Frame f)
        {
            if (!f.TryResolveList(currentHeistRound.playerTurns, out QList<HeistTurn> currentTurns))
            {
                BetterLog.Log(f, $"Extant list not found, Allocating current turns list...");
                currentTurns = f.AllocateList<HeistTurn>();
                currentHeistRound.playerTurns = currentTurns;
                BetterLog.Log(f, $"Current turns list allocated; pointer assigned.");
            }
            
            return currentTurns;
        }
        
        private QList<HeistRound> GetAndValidateAllRounds(Frame f)
        {
            if (!f.TryResolveList(allHeistRounds, out QList<HeistRound> allRounds))
            {
                BetterLog.Log(f, $"Extant list not found, Allocating all rounds list...");
                allRounds = f.AllocateList<HeistRound>();
                allHeistRounds = allRounds;
                BetterLog.Log(f, $"All rounds list allocated; pointer assigned.");
            }
            
            return allRounds;
        }

        #endregion
    }
}
