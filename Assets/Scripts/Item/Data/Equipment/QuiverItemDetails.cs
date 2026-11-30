using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class QuiverItemDetails : EquipmentItemDetails
    {
        [SerializeField] private QuiverDefinitionDataSO definition;
        [SerializeReference] private List<ArrowItemDetails> arrows = new();
        [SerializeField] private ArrowDefinitionDataSO selectedArrow;

        public override ItemDefinitionDataSO Definition => definition;
        private List<ArrowItemDetails> Contents => arrows ??= new();
        public IReadOnlyList<ItemDetails> LoadedArrows => Contents.AsReadOnly();
        public ArrowDefinitionDataSO SelectedArrow => selectedArrow;
        public int Capacity => definition.Capacity;
        public int Count => Contents.Count;
        public override int WeightGrams
        {
            get
            {
                long weight = base.WeightGrams;
                foreach (var arrow in Contents) weight += arrow.WeightGrams;
                return (int)Math.Min(int.MaxValue, weight);
            }
        }

        internal QuiverItemDetails(QuiverDefinitionDataSO definition) : base(definition.MaxDurability)
        {
            this.definition = definition;
        }

        public int CountOf(ArrowDefinitionDataSO type)
        {
            int count = 0;
            foreach (var arrow in Contents)
                if (arrow.Definition == type) count++;
            return count;
        }

        public ItemDetails PeekArrow(string definitionId = null)
        {
            string id = definitionId ?? selectedArrow?.DefinitionId;
            if (string.IsNullOrWhiteSpace(id)) return null;
            foreach (var arrow in Contents)
                if (arrow.DefinitionId == id) return arrow;
            return null;
        }

        internal bool TryClaimContents(HashSet<string> itemIds)
        {
            if (Count > Capacity) return false;
            foreach (var arrow in Contents)
                if (arrow == null || !arrow.Definition || arrow.QuiverId != InstanceId ||
                    string.IsNullOrWhiteSpace(arrow.InstanceId) || !itemIds.Add(arrow.InstanceId)) return false;
            return true;
        }

        internal bool SelectArrow(ArrowDefinitionDataSO type)
        {
            if (!type || CountOf(type) == 0) return false;
            selectedArrow = type;
            return true;
        }

        internal bool CanLoad(ItemDetails item)
        {
            if (item is not ArrowItemDetails arrow || !arrow.IsLoose || Count >= Capacity ||
                !arrow.Definition || string.IsNullOrWhiteSpace(arrow.DefinitionId) ||
                string.IsNullOrWhiteSpace(arrow.InstanceId)) return false;
            foreach (var other in Contents)
                if (other.InstanceId == arrow.InstanceId) return false;
            return true;
        }

        internal bool TryLoad(ItemDetails item)
        {
            if (!CanLoad(item)) return false;
            var arrow = (ArrowItemDetails)item;
            if (Count == 0) selectedArrow = (ArrowDefinitionDataSO)arrow.Definition;
            arrow.Load(InstanceId);
            Contents.Add(arrow);
            return true;
        }

        internal bool TryConsumeArrow(ItemDetails arrow) => TryRemoveArrow(arrow, true);

        internal bool TryRemoveArrow(ItemDetails item, bool fired)
        {
            if (item is not ArrowItemDetails arrow || arrow.QuiverId != InstanceId || !Contents.Remove(arrow)) return false;
            if (fired) selectedArrow = (ArrowDefinitionDataSO)arrow.Definition;
            arrow.RemoveFromQuiver(fired);
            return true;
        }
    }
}
