using Photon.Deterministic;
using Quantum.Collections;
using Quantum.Devhouse;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Quantum.TrashHeist
{
    [Preserve]
    public unsafe class TrashHeistNamingItemManager : SystemMainThread, ISignalOnPlayerNamedItem, ISignalOnGameStateChanged, ISignalOnNamingItemComplete
    {
        public override void OnInit(Frame f)
        {
            NamingItemManagerSystemData* namingItemData;

            if (f.TryGetSingletonEntityRef<NamingItemManagerSystemData>(out EntityRef entityRef))
            {
                f.Global->namingItemManager = entityRef;
                namingItemData = f.Unsafe.GetPointer<NamingItemManagerSystemData>(f.Global->namingItemManager);
            }
            else
            {
                f.Global->namingItemManager = f.Create();
                namingItemData = f.Unsafe.GetOrAddSingletonPointer<NamingItemManagerSystemData>(f.Global->namingItemManager);
            }

            if (f.TryFindAsset(namingItemData->dataAsset, out NamingItemManagerData asset))
            {
                namingItemData->canTriggerNamingItem = asset.canTriggerNamingItem;
            }
            else
            {
                namingItemData->canTriggerNamingItem = true;
            }

            namingItemData->InitializeNamingItemManager(f);
        }

        public void OnGameStateChanged(Frame f, TrashHeistGameState newState)
        {
            if (newState == TrashHeistGameState.NamingItem)
            {
                if (!f.Unsafe.TryGetPointerSingleton(out NamingItemManagerSystemData* sysData))
                    return;

                if (!f.TryFindAsset(sysData->dataAsset, out NamingItemManagerData managerData))
                    return;

                if (!managerData.canTriggerNamingItem)
                {
                    Log.Info("[NAMING] Naming disabled, skipping to next state.");
                    if (f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                    {
                        gmSysData->TryProgressToNextState(f);
                    }
                    return;
                }

                sysData->StartCountdown(f);

                // shuffle items from enum
                // Pick data.numItemsToName items
                // store them in sysData->allItems
                if (!f.TryFindAsset(sysData->dataAsset.Id, out NamingItemManagerData data))
                    return;
                // properly resolve the Quantum list before use
                var allItemsHandle = sysData->allItems;
                if (!f.TryResolveList(allItemsHandle, out var allItemsList))
                    return;

                allItemsList.Clear();
                sysData->currentItemIndex = 0;

                // use regular C# list for shuffling
                var enumValues = new List<TrashHeistNamingItem>(
                    (TrashHeistNamingItem[])System.Enum.GetValues(typeof(TrashHeistNamingItem))
                );

                enumValues.Remove(TrashHeistNamingItem.None);

                // shuffle manually using UnityEngine.Random or your own Quantum-compatible RNG
                for (int i = enumValues.Count - 1; i > 0; i--)
                {
                    int j = f.RNG->Next(0, i + 1);
                    (enumValues[i], enumValues[j]) = (enumValues[j], enumValues[i]);
                }

                // add shuffled values into the Quantum list
                int count = 0;
                for (int i = 0; i < enumValues.Count && count < data.numItemsToName; i++)
                {
                    allItemsList.Add(enumValues[i]);
                    count++;
                }

                Log.Info($"[NAMING] Randomized {count} items for naming phase.");
            }
        }

        public override void Update(Frame f)
        {
            // get the naming item system data
            if (!f.Unsafe.TryGetPointerSingleton(out NamingItemManagerSystemData* namingItemData))
                return;

            // only run this logic if we're in the NamingItem game state
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;

            if (gmSysData->currentState.state != TrashHeistGameState.NamingItem)
                return;

            // wait for countdown to finish first
            if (namingItemData->countdownToNamingStart.HasStoppedThisFrame(f))
            {
                Log.Info("[NAMING] Countdown finished. Triggering OnNamingItemCountdownEnd.");

                namingItemData->StartNamingItem(f);

                // event on countdown end
                f.Events.OnNamingItemCountdownEnd();
                f.Signals.OnNamingItemCountdownEnd();

                // show first item now
                ShowFirstItem(f);
            }

            // check if the naming timer has finished
            if (namingItemData->timeLeftToName.HasStoppedThisFrame(f))
            {
                // fire a signal to advance to next item
                //OnShowNextItem(f);

                f.Events.OnNamingItemComplete();

                Log.Info("[NAMING] Timer expired. Advancing to next item.");
            }
        }

        private bool TryGetNextItem(Frame f, out TrashHeistNamingItem item) 
        {
            item = TrashHeistNamingItem.None;

            if (!f.Unsafe.TryGetPointerSingleton(out NamingItemManagerSystemData* sysData))
                return false;

            if (!f.TryFindAsset(sysData->dataAsset.Id, out NamingItemManagerData data))
                return false;

            if (!f.TryResolveList(sysData->allItems, out var allItemsList))
                return false;

            //check if we can advance
            if (sysData->currentItemIndex + 1 >= allItemsList.Count)
            {
                //Log.Info("[NAMING] All items shown. Completing naming phase.");
                //OnNamingItemComplete(f);
                return false;
            }

            //advance to the next item index
            sysData->currentItemIndex++;//currentItemIndex (change)

            item = allItemsList[sysData->currentItemIndex];
            
            return true;
        }

        //public void shownextitem()
        //call show next item 
        //refresh timer
        public void OnShowNextItem(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out NamingItemManagerSystemData* sysData))
                return;

            if (!f.TryFindAsset(sysData->dataAsset.Id, out NamingItemManagerData data))
                return;

            // advance to the next item index
            sysData->currentItemIndex++; //

            if (!f.TryResolveList(sysData->allItems, out var allItemsList))
                return;

            if (sysData->currentItemIndex >= allItemsList.Count)
            {
                Log.Info("[NAMING] All items shown. Completing naming phase.");
                OnNamingItemComplete(f);
                return;
            }

            // reset player name submissions
            for (int i = 0; i < sysData->currentlyNamingItem.Length; i++)
                sysData->currentlyNamingItem[i] = false;

            // reset timer
            //sysData->timeLeftToName = FrameTimer.FromSeconds(f, data.timePerItem);

            // get next item
            var nextItem = allItemsList[sysData->currentItemIndex];

            // send item to each player
            if (f.TryResolveList(f.Global->AllValidPlayerRefs, out var allPlayers))
            {
                foreach (var player in allPlayers)
                {
                    if (f.IsPlayerHost(player) || !f.IsPlayerConnected(player))
                        continue;

                    f.Events.OnShowNextItem(player, nextItem);
                    f.Signals.OnShowNextItem(player, nextItem);
                }
            }

            Log.Info($"[NAMING] ShowNextItem called: showing item index {sysData->currentItemIndex}.");
        }

        public void OnNamingItemComplete(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out GameManagerSystemData* gmSysData))
                return;

            if (gmSysData->currentState.state == TrashHeistGameState.NamingItem)
            {
                gmSysData->TryProgressToNextState(f);
            }
        }

        public void OnPlayerNamedItem(Frame f, PlayerRef player, string itemName, int itemIndex, int itemEnum)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out NamingItemManagerSystemData* sysData))
                return;

            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out QList<PlayerRef> activePlayers))
                return;

            // Set this player as having submitted a name
            //sysData->currentlyNamingItem[player] = true;
            //Log.Debug($"[NAMING] player: {player} | named item: {sysData->currentlyNamingItem[player]}");

            if (!f.TryResolveList(sysData->allItems, out var allItems))
                return;

            int totalItems = allItems.Count;

            if (TryGetNextItem(f, out TrashHeistNamingItem item)) 
            {
                //send this item for ShowNextItem
                f.Events.OnShowNextItem(player, item);
            }
            else 
            {
                sysData->currentlyNamingItem[player] = false;

                //see if all players currentlyNamingItem == false
                // check if ALL players are done
                bool allPlayersDone = true;
                foreach (var playerRef in activePlayers)
                {
                    if (f.IsPlayerHost(playerRef) || !f.IsPlayerConnected(playerRef))
                        continue;

                    if (sysData->currentlyNamingItem[playerRef])
                    {
                        allPlayersDone = false;
                        break;
                    }
                }

                if (allPlayersDone)
                {
                    //yes -> NamingItemSequenceComplete
                    f.Events.OnNamingItemComplete();

                }
                else
                {
                    //no -> NoMoreItemsAvailable Event (player) -> player goes to waiting screen
                    f.Events.OnNoMoreItemsAvailable(player);
                }
            }
        }

        //private void ShowFirstItem(Frame f)
        //{
        //    if (!f.Unsafe.TryGetPointerSingleton(out NamingItemManagerSystemData* sysData))
        //        return;

        //    if (!f.TryResolveList(sysData->allItems, out var allItemsList))
        //        return;

        //    if (allItemsList.Count == 0)
        //        return;

        //    int itemIndex = 0;

        //    //var item = allItemsList[sysData->currentItemIndex];

        //    if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out var allPlayers))
        //        return;

        //    foreach (var player in allPlayers)
        //    {
        //        if (f.IsPlayerHost(player) || !f.IsPlayerConnected(player))
        //            continue;

        //        var item = allItemsList[itemIndex];

        //        // store this player�s current item index
        //        sysData->playerToItemIndex[player] = itemIndex;

        //        sysData->currentlyNamingItem[player] = true;

        //        f.Signals.OnShowFirstItem(player, item);
        //        f.Events.OnShowFirstItem(player, item);

        //        itemIndex++;
        //    }

        //    sysData->currentItemIndex = itemIndex;
        //}

        private void ShowFirstItem(Frame f)
        {
            if (!f.Unsafe.TryGetPointerSingleton(out NamingItemManagerSystemData* sysData))
                return;

            if (!f.TryResolveList(sysData->allItems, out var allItemsList))
                return;

            if (allItemsList.Count == 0)
                return;

            //var item = allItemsList[sysData->currentItemIndex];

            if (!f.TryResolveList(f.Global->AllValidPlayerRefs, out var allPlayers))
                return;

            foreach (var player in allPlayers)
            {
                if (f.IsPlayerHost(player) || !f.IsPlayerConnected(player))
                    continue;

                if (TryGetNextItem(f, out var item))
                {
                    sysData->currentlyNamingItem[player] = true;
                    f.Signals.OnShowFirstItem(player, item);
                    f.Events.OnShowFirstItem(player, item);
                    Log.Info($"[HOST] Player {player} assigned item: {item}");
                }
                else
                {
                    // no more items � send them to wait
                    sysData->currentlyNamingItem[player] = false;
                    f.Events.OnNoMoreItemsAvailable(player);
                }
            }
        }

    }
}
