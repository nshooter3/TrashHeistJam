using System.Collections.Generic;
using Photon.Deterministic;
using Quantum.Collections;
using Quantum.Devhouse;
using Quantum.TrashHeist;
using UnityEngine;

namespace Quantum
{
    public unsafe partial struct NamingItemManagerSystemData
    {
        #region Init

        internal void InitializeNamingItemManager(Frame f)
        {
            if (f.TryFindAsset(f.RuntimeConfig.TrashHeistGameConfig.Id, out TrashHeistGameConfig config))
                dataAsset = config.namingItemManagerData;
        }

        #endregion
        internal void StartCountdown(Frame f)
        {
            if (!f.TryFindAsset(dataAsset.Id, out NamingItemManagerData data))
                return;

            countdownToNamingStart = FrameTimer.FromSeconds(f, data.countdownToNamingSeconds);

            Log.Info("[NAMING] Countdown to naming started.");
        }

        internal void StartNamingItem(Frame f)
        {
            if (!f.TryFindAsset(dataAsset.Id, out NamingItemManagerData data))
                return;

            // set the frame timer from time per item
            timeLeftToName = FrameTimer.FromSeconds(f, data.timePerItem);

        }
    }
}
