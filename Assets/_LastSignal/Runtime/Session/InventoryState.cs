using System;
using System.Collections.Generic;

namespace LastSignal
{
    /// <summary>A required item and quantity, by stable id.</summary>
    public readonly struct ItemCost
    {
        public readonly string ItemId;
        public readonly int Count;

        public ItemCost(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }
    }

    /// <summary>Items the survivor currently owns, keyed by stable item id. Session state only.</summary>
    public sealed class InventoryState
    {
        readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        readonly List<string> order = new List<string>();

        public event Action Changed;

        public IReadOnlyList<string> ItemIdsInPickupOrder => order;

        public int Count(string itemId) =>
            itemId != null && counts.TryGetValue(itemId, out var n) ? n : 0;

        public bool Has(string itemId, int count = 1) => Count(itemId) >= count;

        public void Add(string itemId, int count = 1)
        {
            if (string.IsNullOrEmpty(itemId)) throw new ArgumentException("Item id is required.", nameof(itemId));
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count), "Count must be positive.");
            if (!counts.ContainsKey(itemId)) order.Add(itemId);
            counts[itemId] = Count(itemId) + count;
            Changed?.Invoke();
        }

        /// <summary>Lists any requirements not currently met. Empty when <see cref="TryConsume"/> would succeed.</summary>
        public List<ItemCost> Missing(IReadOnlyList<ItemCost> costs)
        {
            var missing = new List<ItemCost>();
            foreach (var cost in costs)
            {
                var have = Count(cost.ItemId);
                if (have < cost.Count) missing.Add(new ItemCost(cost.ItemId, cost.Count - have));
            }
            return missing;
        }

        /// <summary>
        /// Atomically removes all <paramref name="costs"/>: every requirement is checked first,
        /// and nothing is removed unless all of them can be paid.
        /// </summary>
        public bool TryConsume(IReadOnlyList<ItemCost> costs)
        {
            // Aggregate duplicate ids so "2 x A" written as two separate entries is checked correctly.
            var totals = new Dictionary<string, int>();
            foreach (var cost in costs)
            {
                if (cost.Count <= 0) continue;
                totals.TryGetValue(cost.ItemId, out var t);
                totals[cost.ItemId] = t + cost.Count;
            }
            foreach (var pair in totals)
            {
                if (Count(pair.Key) < pair.Value) return false;
            }
            foreach (var pair in totals)
            {
                var remaining = counts[pair.Key] - pair.Value;
                if (remaining > 0) counts[pair.Key] = remaining;
                else
                {
                    counts.Remove(pair.Key);
                    order.Remove(pair.Key);
                }
            }
            if (totals.Count > 0) Changed?.Invoke();
            return true;
        }
    }
}
