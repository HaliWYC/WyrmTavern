using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Items;

namespace WyrmTavern.Characters
{
    [Serializable]
    public sealed class CharacterBackpack
    {
        public const int Columns = 8;
        public const int Rows = 6;
        public const int EmptyWeightGrams = 1000;

        [Serializable]
        public sealed class Entry
        {
            [SerializeReference] private ItemDetails item;
            [SerializeField] private Vector2Int cell;
            [SerializeField] private int quarterTurns;
            [SerializeField] private bool flipped;

            public ItemDetails Item => item;
            public Vector2Int Cell => cell;
            public int QuarterTurns => quarterTurns;
            public bool Flipped => flipped;
            public RectInt Cells => new(cell, item.GetOccupiedSize(quarterTurns));

            internal Entry(ItemDetails item, Vector2Int cell, int quarterTurns, bool flipped)
            {
                this.item = item;
                this.cell = cell;
                this.quarterTurns = quarterTurns & 3;
                this.flipped = flipped;
            }
        }

        [SerializeField] private List<Entry> entries = new();
        [NonSerialized] private CharacterEquipment equipment;
        private List<Entry> Records => entries ??= new List<Entry>();

        public IReadOnlyList<Entry> Entries => Records.AsReadOnly();
        internal void Bind(CharacterEquipment worn) => equipment = worn;

        internal long PackedWeightGrams
        {
            get
            {
                long weight = EmptyWeightGrams;
                foreach (var entry in Records) weight += entry.Item.WeightGrams;
                return weight;
            }
        }

        internal Entry Find(string instanceId)
        {
            foreach (var entry in Records)
                if (entry.Item.InstanceId == instanceId) return entry;
            return null;
        }

        public bool CanPlace(ItemDetails item, Vector2Int cell, int quarterTurns = 0)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.InstanceId) ||
                item is ArrowItemDetails arrow && !arrow.IsLoose) return false;
            return Fits(new RectInt(cell, item.GetOccupiedSize(quarterTurns)), item) &&
                (equipment == null || equipment.CanMoveToPack(item));
        }

        private bool Fits(RectInt target, ItemDetails movingItem)
        {
            if (target.x < 0 || target.y < 0 ||
                target.x > Columns - target.width || target.y > Rows - target.height) return false;
            foreach (var other in Records)
            {
                if (other.Item == movingItem) continue;
                if (other.Item.InstanceId == movingItem.InstanceId || target.Overlaps(other.Cells)) return false;
            }
            return true;
        }

        // The incoming equipment vacates one entry. A two-hand weapon or exclusive ring
        // can send two items back; try another placement for the first if it traps the second.
        internal Entry[] PlanEquipmentReturns(Entry leaving, List<EquipmentItemDetails> returns,
            Vector2Int preferredCell, int quarterTurns, bool flipped)
        {
            if (returns.Count == 0) return Array.Empty<Entry>();
            foreach (var item in returns)
                if (Find(item.InstanceId) != null) return null;

            var placements = new Entry[returns.Count];
            var reserved = new RectInt[returns.Count];
            return PlaceNext(0) ? placements : null;

            bool PlaceNext(int index)
            {
                if (index == returns.Count) return true;
                var item = returns[index];
                int startTurns = index == 0 ? quarterTurns : 0;
                int orientations = item.GridSize.x == item.GridSize.y ? 1 : 2;
                for (int turn = 0; turn < orientations; turn++)
                {
                    int turns = (startTurns + turn) & 3;
                    if (TryAt(preferredCell, turns) ||
                        (preferredCell != leaving.Cell && TryAt(leaving.Cell, turns))) return true;
                }
                for (int turn = 0; turn < orientations; turn++)
                {
                    int turns = (startTurns + turn) & 3;
                    var size = item.GetOccupiedSize(turns);
                    for (int y = 0; y <= Rows - size.y; y++)
                        for (int x = 0; x <= Columns - size.x; x++)
                            if (TryAt(new Vector2Int(x, y), turns)) return true;
                }
                return false;

                bool TryAt(Vector2Int cell, int turns)
                {
                    var area = new RectInt(cell, item.GetOccupiedSize(turns));
                    if (!Fits(area, leaving.Item)) return false;
                    for (int i = 0; i < index; i++)
                        if (reserved[i].Overlaps(area)) return false;
                    reserved[index] = area;
                    if (!PlaceNext(index + 1)) return false;
                    placements[index] = new Entry(item, cell, turns, index == 0 && flipped);
                    return true;
                }
            }
        }

        internal void ExchangeEquipment(Entry leaving, Entry[] returns)
        {
            Records.Remove(leaving);
            Records.AddRange(returns);
        }

        public bool TryPlace(ItemDetails item, Vector2Int cell, int quarterTurns = 0, bool? flipped = null)
        {
            if (!CanPlace(item, cell, quarterTurns)) return false;
            var existing = Find(item.InstanceId);
            var placed = new Entry(item, cell, quarterTurns, flipped ?? existing?.Flipped ?? false);
            if (existing != null)
                Records[Records.IndexOf(existing)] = placed;
            else
            {
                equipment?.RemovePackedItem(item);
                Records.Add(placed);
            }
            return true;
        }

        public bool TryAdd(ItemDetails item, int quarterTurns = 0)
        {
            if (item == null || Find(item.InstanceId) != null) return false;
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                    if (TryPlace(item, new Vector2Int(x, y), quarterTurns)) return true;
            return false;
        }

        internal bool UnloadArrow(QuiverItemDetails quiver, ItemDetails arrow, bool commit)
        {
            if (arrow == null || Find(arrow.InstanceId) != null) return false;
            int orientations = arrow.GridSize.x == arrow.GridSize.y ? 1 : 2;
            for (int turns = 0; turns < orientations; turns++)
            {
                var size = arrow.GetOccupiedSize(turns);
                for (int y = 0; y <= Rows - size.y; y++)
                for (int x = 0; x <= Columns - size.x; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!Fits(new RectInt(cell, size), arrow)) continue;
                    if (!commit) return true;
                    if (!quiver.TryRemoveArrow(arrow, false)) return false;
                    Records.Add(new Entry(arrow, cell, turns, false));
                    return true;
                }
            }
            return false;
        }

        public bool TryRemove(ItemDetails item)
        {
            if (item == null) return false;
            var entry = Find(item.InstanceId);
            return entry != null && entry.Item == item && Records.Remove(entry);
        }
    }
}
