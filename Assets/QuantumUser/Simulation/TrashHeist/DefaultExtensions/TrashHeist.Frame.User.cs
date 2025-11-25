using System.Collections.Generic;
using System.Linq;
using Quantum.Collections;
using Quantum.Devhouse;
using Quantum.TrashHeist;
using UnityEngine;

namespace Quantum
{
    public unsafe partial class Frame
    {
        #region Queries
        
            #region Connected Players
            
            /// <summary>
            /// A total player count (including host and group leader)
            /// </summary>
            public int NumConnectedPlayers =>
                TryResolveList(Global->AllValidPlayerRefs, out QList<PlayerRef> playersList)
                    ? playersList.Count : 0;

            /// <summary>
            /// A player count that excludes the host player
            /// </summary>
            public int NumConnectedNonHostPlayers
            {
                get
                {
                    if (!TryResolveList(Global->AllValidPlayerRefs, out QList<PlayerRef> playersList))
                        return 0;
                    else
                        return Global->HostPlayerRef.IsValid ?
                            playersList.Count - 1 : playersList.Count;
                }
            }
            
            /// <summary>
            /// Gets the entity representing the PlayerRef (player avatar)
            /// </summary>
            /// <param name="player"> Player Avatar Requested </param>
            /// <returns> Player Avatar </returns>
            internal EntityRef GetPlayerAvatar(PlayerRef player) => Global->allPlayers[player];

            public bool TryGetValidNonHostPlayers(out List<PlayerRef> phonePlayers)
            {
                phonePlayers = new List<PlayerRef>();
                
                if (!TryResolveList(Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                    return false;

                foreach (PlayerRef player in validPlayersList)
                {
                    if(!IsPlayerHost(player))
                        phonePlayers.Add(player);
                }

                return phonePlayers.Count > 0;
            }

            public bool TryGetARandomConnectedPlayer(out PlayerRef player)
            {
                player = PlayerRef.None;
                
                if (!TryGetValidNonHostPlayers(out List<PlayerRef> nonHostPlayersList))
                    return false;
                
                if(nonHostPlayersList.Count <= 0)
                    return false;

                int randIndex = RNG->Next(0, nonHostPlayersList.Count);

                if (randIndex >= nonHostPlayersList.Count)
                    return false;
                
                player = nonHostPlayersList[randIndex];

                return true;
            }

            public bool IsPlayerConnected(PlayerRef player)
            {
                return Global->allPlayers[player] != EntityRef.None;
            }

            #endregion
            #region Reference Matching
            
            /// <summary>
            /// Is the player the host?
            /// </summary>
            /// <param name="playerInQuestion"> Player to validate </param>
            /// <returns> Player == Host </returns>
            public bool IsPlayerHost(PlayerRef playerInQuestion)
            {
                return playerInQuestion == Global->HostPlayerRef;
            }
            
            /// <summary>
            /// Is the player the group leader?
            /// </summary>
            /// <param name="playerInQuestion"> Player to validate </param>
            /// <returns> Player == GroupLeader </returns>
            public bool IsPlayerGroupLeader(PlayerRef playerInQuestion)
            {
                return playerInQuestion == Global->GroupLeaderRef;
            }
            
            #endregion
            #region Input
            
            /// <summary>
            /// Get input for a given player
            /// </summary>
            /// <param name="pRef"> Player Input Requested </param>
            /// <param name="input"> Player Input Struct </param>
            /// <returns> Success </returns>
            public unsafe bool TryGetPlayerInput(PlayerRef pRef, out Input* input)
            {
                input = default;
                if (!pRef.IsValid) return false;
                input = this.GetPlayerInput(pRef);
                return true;
            }
            
            #endregion
            #region Level

            public bool TryGetCurrentMission(out MissionDefinitionAsset trashHeistMission)
            {
                trashHeistMission = null;
                
                if (!Unsafe.TryGetPointerSingleton(out LevelManagerSystemData* lmSysData))
                    return false;

                if (!TryFindAsset(lmSysData->selectedHeist.Id, out HeistDefinitionAsset heistDef))
                    return false;
                
                if(heistDef.heistID == TrashHeistHeist.None)
                    return false;

                if (!TryFindAsset(RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig gameConfig))
                    return false;
                
                if (!TryFindAsset(gameConfig.levelControlData, out LevelManagerData levelConfig))
                    return false;

                if (!levelConfig.TryGetHeistDefinitionFromEnum(heistDef.heistID, out HeistDefinitionAsset heistDefinition))
                    return false;

                if (!heistDefinition.TryGetHeistMissionFromHeistProgress(this, out MissionDefinitionAsset missionDefinition))
                    return false;

                trashHeistMission = missionDefinition;

                return true;
            }

            /// <summary>
            /// Get the current level based on selected heist and heist progress
            /// </summary>
            /// <param name="level"> Current Level </param>
            /// <returns> Success </returns>
            public bool TryGetCurrentLevel(out TrashHeistLevel level)
            {
                level = TrashHeistLevel.None;
                
                if (!Unsafe.TryGetPointerSingleton(out LevelManagerSystemData* lmSysData))
                    return false;

                if (!TryFindAsset(lmSysData->selectedHeist.Id, out HeistDefinitionAsset heistDef))
                    return false;
                
                if(heistDef.heistID == TrashHeistHeist.None)
                    return false;

                if (!TryFindAsset(RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig gameConfig))
                    return false;
                
                if (!TryFindAsset(gameConfig.levelControlData, out LevelManagerData levelConfig))
                    return false;

                if (!levelConfig.TryGetHeistDefinitionFromEnum(heistDef.heistID, out HeistDefinitionAsset heistDefinition))
                    return false;

                if (!heistDefinition.TryGetHeistMissionFromHeistProgress(this, out MissionDefinitionAsset missionDefinition))
                    return false;
                
                level = missionDefinition.missionLevel;
                
                return true;
            }

            #endregion
            #region Game Flow

            /// <summary>
            /// Get the current game state
            /// </summary>
            /// <param name="settings"> Current State Settings </param>
            /// <returns> Success </returns>
            public bool TryGetCurrentGameState(out TimedStateSettings settings)
            {
                settings = new();
                
                if (!Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                    return false;
                
                settings = gmSysData->currentState;
                return true;
            }

            #endregion
            #region Ready Up
            
            /// <summary>
            /// Checks if every connected player has readied up
            /// </summary>
            public bool AllPlayersReadiedUp
            {
                get
                {
                    if (!TryResolveList(Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                        return false;

                    foreach (PlayerRef player in validPlayersList)
                    {
                        if (!Global->clientsReadiedUp[player])
                            return false;
                    }

                    return true;
                }
            }
            
            #endregion
        
        #endregion
        #region Internal Assignments
        
            #region Host
            
            /// <summary>
            /// Register a player as the host
            /// </summary>
            /// <param name="host"> Player to register </param>
            internal void RegisterHost(PlayerRef host)
            {
                if (!TryRegisterPlayer(host))
                    return;
                
                Global->HostPlayerRef = host;
                
                Signals.OnHostRegistered(host);
                Events.OnHostRegistered(host);
            }
            
            /// <summary>
            /// Deregister the host
            /// </summary>
            /// <param name="host"> Player to deregister </param>
            internal void DeregisterHost(PlayerRef host)
            {
                if(!TryDeregisterPlayer(host))
                    return;
                
                Global->HostPlayerRef = PlayerRef.None;
                
                Signals.OnHostDeregistered();
                Events.OnHostDeregistered();
            }
            
            #endregion
            #region Group Leader
            
            /// <summary>
            /// Register a player as the group leader
            /// </summary>
            /// <param name="groupLeader"> Player to register </param>
            internal void RegisterGroupLeader(PlayerRef groupLeader)
            {
                if (!TryRegisterPlayer(groupLeader))
                    return;
                
                Global->GroupLeaderRef = groupLeader;
                
                Signals.OnGroupLeaderRegistered(groupLeader);
                Events.OnGroupLeaderRegistered(groupLeader);
            }
            
            /// <summary>
            /// Deregister the group leader
            /// </summary>
            /// <param name="groupLeader"> Player to deregister </param>
            internal void DeregisterGroupLeader(PlayerRef groupLeader)
            {
                if(!TryDeregisterPlayer(groupLeader))
                    return;
                
                Global->GroupLeaderRef = PlayerRef.None;
                
                Signals.OnGroupLeaderDeregistered();
                Events.OnGroupLeaderDeregistered();
            }

            #endregion
            #region Player
            
            /// <summary>
            /// Try to register a player into the valid players list 
            /// </summary>
            /// <param name="player"> Player to register </param>
            /// <param name="notify"> Fire event and signal? </param>
            /// <returns> Success? </returns>
            internal bool TryRegisterPlayer(PlayerRef player, bool notify = true)
            {
                QList<PlayerRef> playersList = GetAndValidateAllPlayerList();
                
                if (playersList.Contains(player))
                {
                    BetterLog.LogError(this, $"Failed to register player {player}; " +
                                             $"player is already registered to the player list.");
                    return false;
                }
                
                playersList.Add(player);
                BetterLog.Log(this, $"Player {player} registered! new player count: {playersList.Count}");

                if (notify)
                {
                    Signals.OnPlayerRegistered(player);
                    Events.OnPlayerRegistered(player);
                }

                return true;
            }

            /// <summary>
            /// Try to deregister a player from the valid players list 
            /// </summary>
            /// <param name="player"> Player to deregister </param>
            /// <param name="notify"> Fire event and signal? </param>
            /// <returns> Success? </returns>
            internal bool TryDeregisterPlayer(PlayerRef player, bool notify = true)
            {
                if (!TryResolveList(Global->AllValidPlayerRefs, out QList<PlayerRef> playersList))
                {
                    BetterLog.LogError(this, $"Failed to deregister player {player}; " +
                                             $"player list not found/allocated. This is likely a sign that no players are " +
                                             $"present or registered anyway. Nothing to remove.");
                    return false;
                }

                //this approach does one search instead of two.
                int index = playersList.IndexOf(player);
                if (index < 0)
                {
                    BetterLog.LogError(this, $"Failed to deregister player {player}; " +
                                             $"player not present in player list. Nothing to remove.");
                    return false;
                }

                playersList.RemoveAt(index);
                BetterLog.Log(this, $"Player {player} deregistered! new player count: {playersList.Count}");
                
                if (notify)
                {
                    Signals.OnPlayerDeregistered(player);
                    Events.OnPlayerDeregistered(player);
                }

                return true;
            }

            #endregion
            #region Ready Up
            
            public void ClearPlayersReadyArray()
            {
                for(int i = 0; i < Global->clientsReadiedUp.Length; i++)
                {
                    Global->clientsReadiedUp[i] = false;
                }
            }
            
            #endregion
        
        #endregion
        #region Helpers
        
        /// <summary>
        /// Get the all valid player list, ready to use
        /// </summary>
        /// <returns> Allocated all valid players list </returns>
        private QList<PlayerRef> GetAndValidateAllPlayerList()
        {
            if (!TryResolveList(Global->AllValidPlayerRefs, out QList<PlayerRef> playersList))
            {
                BetterLog.Log(this, $"Extant list not found, Allocating player list...");
                playersList = AllocateList<PlayerRef>(Constants.MAX_PLAYERS_INCLUDING_HOST);
                Global->AllValidPlayerRefs = playersList;
                BetterLog.Log(this, $"Player list allocated; pointer assigned.");
            }
            
            return playersList;
        }
        
        #endregion
    }
}
