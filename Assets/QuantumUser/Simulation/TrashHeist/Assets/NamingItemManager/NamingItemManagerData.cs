namespace Quantum
{
    using Photon.Deterministic;
    using System.Collections.Generic;

    public class NamingItemManagerData : AssetObject
    {
        public int numItemsToName;

        public FP namingItemDuration;

        public FP countdownToNamingSeconds;

        public FP timePerItem;

        public List<TrashHeistNamingItem> availableItems;

        public List<TrashHeistNamingItem> GetItems(int count)
        {
            // basic example � real logic should ensure items aren't reused across players
            return availableItems.GetRange(0, count); //get that count number instead of range 
        }

        public bool canTriggerNamingItem;
    }
}
