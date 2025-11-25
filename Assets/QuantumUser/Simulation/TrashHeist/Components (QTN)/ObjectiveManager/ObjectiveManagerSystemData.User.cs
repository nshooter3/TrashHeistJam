using System.Collections.Generic;
using Photon.Deterministic;
using Quantum.Collections;
using Quantum.Devhouse;
using Quantum.TrashHeist;
using UnityEngine;

namespace Quantum
{
    public unsafe partial struct ObjectiveManagerSystemData
    {
        #region Init
        
        internal void InitializeObjectiveManager(Frame f)
        {
            if(f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig config))
                dataAsset = config.objectiveManagerData;
        }
        
        #endregion
        #region Objectives

        public void UpdatePlayerLevelObjectives(PlayerRef player, int amount)
        {
            levelObjectivesByPlayer[player] += amount;
        }

        public void UpdatePlayerTotalObjectives(PlayerRef player, int amount)
        {
            totalObjectivesByPlayer[player] += amount;
        }

        public void ResetLevelObjectivesByPlayer()
        {
            for(int i = 0; i < Constants.MAX_PLAYERS_INCLUDING_HOST; i++)
            {
                levelObjectivesByPlayer[i] = 0;
            }
        }

        public bool AreAllObjectivesComplete(Frame f)
        {
            if (!f.TryGetCurrentMission(out MissionDefinitionAsset missionDef))
                return false;

            int count = NumLevelObjectivesComplete(f);

            return count >= missionDef.numberOfObjectivesToStartEscape;
        }

        public int NumLevelObjectivesComplete(Frame f)
        {
            int count = 0;

            for(int i = 0; i < Constants.MAX_PLAYERS_INCLUDING_HOST; i++)
            {
                count += levelObjectivesByPlayer[i];
            }

            return count;
        }

        public int GetTotalObjectivesForPlayer(PlayerRef player)
        {
            return totalObjectivesByPlayer[player];
        }
        
        public int GetLevelObjectivesForPlayer(PlayerRef player)
        {
            return levelObjectivesByPlayer[player];
        }

        internal void HandleBankingObjectives(Frame f)
        {
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return;

            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return;

            foreach (PlayerRef player in validPlayersList)
            {
                if (!tmSysData->IsPlayerEscaped(player))
                    continue;

                totalObjectivesByPlayer[player] += levelObjectivesByPlayer[player];
            }
        }

        internal bool TryStealLevelObjective(PlayerRef gainingPlayer, PlayerRef losingPlayer)
        {
            if (GetLevelObjectivesForPlayer(losingPlayer) <= 0)
                return false;

            UpdatePlayerLevelObjectives(losingPlayer, -1);
            UpdatePlayerLevelObjectives(gainingPlayer, 1);
            
            return true;
        }

        #endregion
        #region Winning Player

        public bool TryGetPlayersInScoreOrder(Frame f, out List<PlayerScore> players, out bool tieWasPresent)
        {
            players = new List<PlayerScore>();
            tieWasPresent = false;
            
            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> validPlayersList))
                return false;

            if (!f.Unsafe.TryGetPointerSingleton(out ObjectiveManagerSystemData* omSysData))
                return false;
            
            if (!f.Unsafe.TryGetPointerSingleton(out TurnManagerSystemData* tmSysData))
                return false;
            
            foreach (PlayerRef player in validPlayersList)
            {
                if(f.IsPlayerHost(player) || !f.IsPlayerConnected(player))
                    continue;
                
                int totalScore = omSysData->GetTotalObjectivesForPlayer(player) + omSysData->GetLevelObjectivesForPlayer(player);
                int totalTurns = tmSysData->GetTotalTurnsForPlayer(player);

                PlayerScore ps = new PlayerScore() { player = player, score = totalScore, totalTurns = totalTurns };
                
                players.Add(ps);
            }
            
            //players.Sort((a, b) => a.score.CompareTo(b.score));
            players.Sort((a, b) =>
            {
                int primary = a.score.CompareTo(b.score);
                if (primary != 0)
                    return primary;

                // Tie detected — less turns decides winner
                return b.totalTurns.CompareTo(a.totalTurns);
            });

            int previousTotalScore = 999;
            
            foreach (PlayerScore ps in players)
            {
                if(previousTotalScore == ps.score)
                    tieWasPresent = true;
                else
                    previousTotalScore = ps.score;
            }

            return true;
        }

        #endregion
    }
}
