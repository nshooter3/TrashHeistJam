using System.Collections.Generic;
using Photon.Deterministic;
using Quantum.Collections;
using Quantum.Devhouse;
using Quantum.TrashHeist;
using UnityEngine;

namespace Quantum
{
    public unsafe partial struct StatTrackingManagerSystemData
    {
        #region Init

        internal void InitializeStatTrackingManager(Frame f)
        {
            if (f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig config))
                dataAsset = config.statTrackingManagerData;

            // clear all stat buffers
            for (int i = 0; i < f.MaxPlayerCount; i++)
            {
                heistStarsCollectedByPlayer[i] = 0;
                minigamesCompletedByPlayer[i] = 0;
            }
        }

        #endregion

        public void IncrementHeistStarsCollected(PlayerRef player)
        {
            heistStarsCollectedByPlayer[player] += 1;
        }

        public void IncrementMinigamesCompleted(PlayerRef player)
        {
            minigamesCompletedByPlayer[player] += 1;
        }

        public int GetHeistStarsCollected(PlayerRef player)
        {
            return heistStarsCollectedByPlayer[player];
        }

        public int GetMinigamesCompleted(PlayerRef player)
        {
            return minigamesCompletedByPlayer[player];
        }

        public void GetTotalStatFromMissions(Frame f)
        {
            if (!f.TryGetSingleton(out LevelManagerSystemData lmSysData))
                return;

            // Get the selected heist definition first
            if (!f.TryFindAsset(lmSysData.selectedHeist.Id, out HeistDefinitionAsset selectedHeist))
                return;

            if (selectedHeist.heistID == TrashHeistHeist.None)
                return;

            // Get game config + level manager data
            if (!f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig gameConfig))
                return;

            if (!f.TryFindAsset(gameConfig.levelControlData, out LevelManagerData levelConfig))
                return;

            // Get the full heist definition (with all missions)
            if (!levelConfig.TryGetHeistDefinitionFromEnum(selectedHeist.heistID, out HeistDefinitionAsset fullHeistDef))
                return;

            if (fullHeistDef.missions == null || fullHeistDef.missions.Count == 0)
                return;

            // Reset totals
            totalHeistStarsInCurrentHeist = 0;
            totalMinigamesInCurrentHeist = 0;
            Log.Info($"[STAT] Missions count = {fullHeistDef.missions?.Count ?? 0}");
            // Sum over all missions
            foreach (var mission in fullHeistDef.missions)
            {
                if (mission == null)
                    continue;
                totalHeistStarsInCurrentHeist += mission.numberOfObjectivesToStartEscape;
                totalMinigamesInCurrentHeist += mission.numberOfMinigames;
                Log.Info($"[STAT] Mission: {mission?.name} | Stars: {mission?.numberOfObjectivesToStartEscape} | Minigames: {mission?.numberOfMinigames}");
                Log.Info($"[STAT] Mission: {mission?.name} | Total Stars: {totalHeistStarsInCurrentHeist} | Total Minigames: {totalMinigamesInCurrentHeist}");

            }
        }

    }
}
