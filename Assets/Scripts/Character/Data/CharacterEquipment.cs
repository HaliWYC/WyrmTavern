using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Items;

namespace WyrmTavern.Characters
{
    public enum CharacterEquipmentSlot
    {
        MainHand, OffHand, Head, Torso, Hands, Feet, Ring1, Ring2, Necklace, Belt, Bracelet, Adornment
    }

    [Serializable]
    public sealed class CharacterEquipment
    {
        [Serializable]
        private sealed class EquippedItem
        {
            [SerializeField] private CharacterEquipmentSlot slot;
            [SerializeField] private bool twoHanded;
            // Store the concrete item once, including both its instance ID and current wear.
            [SerializeReference] private EquipmentItemDetails item;

            public CharacterEquipmentSlot Slot => slot;
            public bool TwoHanded => twoHanded;
            public EquipmentItemDetails Item => item;

            public EquippedItem(CharacterEquipmentSlot slot, EquipmentItemDetails item, bool twoHanded)
            {
                this.slot = slot;
                this.item = item;
                this.twoHanded = twoHanded;
            }
        }

        [SerializeField] private List<EquippedItem> slots = new();
        [NonSerialized] private bool battleLocked;
        [NonSerialized] private CharacterBackpack backpack;
        private List<EquippedItem> Records => slots ??= new List<EquippedItem>();

        internal void SetBattleLocked(bool locked) => battleLocked = locked;
        internal void Bind(CharacterBackpack pack) => backpack = pack;

        internal long EquippedWeightGrams
        {
            get
            {
                long weight = 0;
                // Records contain each equipped instance once, including two-handed weapons.
                foreach (var entry in Records) weight += entry.Item.WeightGrams;
                return weight;
            }
        }

        internal bool CanMoveToPack(ItemDetails item)
        {
            foreach (var entry in Records)
                if (entry.Item.InstanceId == item.InstanceId) return !battleLocked && entry.Item == item;
            return true;
        }

        internal void RemovePackedItem(ItemDetails item)
        {
            for (int i = 0; i < Records.Count; i++)
            {
                if (Records[i].Item != item) continue;
                Records.RemoveAt(i);
                return;
            }
        }

        public bool IsEmpty => Records.Count == 0;
        public WeaponItemDetails MainHandWeapon => GetItem(CharacterEquipmentSlot.MainHand) as WeaponItemDetails;
        public WeaponItemDetails OffHandWeapon
        {
            get
            {
                var weapon = GetItem(CharacterEquipmentSlot.OffHand) as WeaponItemDetails;
                return weapon == MainHandWeapon ? null : weapon;
            }
        }

        public ShieldItemDetails Shield => GetItem(CharacterEquipmentSlot.OffHand) as ShieldItemDetails ??
            GetItem(CharacterEquipmentSlot.MainHand) as ShieldItemDetails;

        public QuiverItemDetails Quiver => GetItem(CharacterEquipmentSlot.MainHand) as QuiverItemDetails;

        private bool CanPrepare(QuiverItemDetails quiver) => !battleLocked && quiver != null &&
            (GetItem(CharacterEquipmentSlot.MainHand) == quiver || backpack?.Find(quiver.InstanceId)?.Item == quiver);

        public bool CanLoadArrow(ItemDetails arrow, QuiverItemDetails quiver = null)
        {
            quiver ??= Quiver;
            return CanPrepare(quiver) && quiver.CanLoad(arrow) && backpack?.Find(arrow.InstanceId)?.Item == arrow;
        }

        public bool TryLoadArrow(ItemDetails arrow, QuiverItemDetails quiver = null)
        {
            quiver ??= Quiver;
            if (!CanLoadArrow(arrow, quiver) || !quiver.TryLoad(arrow)) return false;
            return backpack.TryRemove(arrow);
        }

        public bool CanUnloadArrow(ArrowDefinitionDataSO type, QuiverItemDetails quiver = null) =>
            UnloadArrow(type, quiver ?? Quiver, false);

        public bool TryUnloadArrow(ArrowDefinitionDataSO type, QuiverItemDetails quiver = null) =>
            UnloadArrow(type, quiver ?? Quiver, true);

        private bool UnloadArrow(ArrowDefinitionDataSO type, QuiverItemDetails quiver, bool commit) =>
            type && CanPrepare(quiver) && backpack != null &&
            backpack.UnloadArrow(quiver, quiver.PeekArrow(type.DefinitionId), commit);

        public bool TrySelectArrow(ArrowDefinitionDataSO type, QuiverItemDetails quiver = null)
        {
            quiver ??= Quiver;
            return CanPrepare(quiver) && quiver.SelectArrow(type);
        }

        public IReadOnlyList<ArmorItemDetails> GetArmor()
        {
            var armor = new List<ArmorItemDetails>(4);
            foreach (var entry in Records)
                if (entry?.Item is ArmorItemDetails item) armor.Add(item);
            return armor.AsReadOnly();
        }

        public IEnumerable<string> EquippedItemIds
        {
            get
            {
                foreach (var entry in Records)
                {
                    if (entry?.Item == null) continue;
                    yield return entry.Item.InstanceId;
                    if (entry.Item is QuiverItemDetails quiver)
                        foreach (var arrow in quiver.LoadedArrows)
                            yield return arrow.InstanceId;
                }
            }
        }

        private const int RightHandMask = 1 << (int)CharacterEquipmentSlot.MainHand;
        private const int LeftHandMask = 1 << (int)CharacterEquipmentSlot.OffHand;
        private const int HandMask = RightHandMask | LeftHandMask;
        private const int RingMask = (1 << (int)CharacterEquipmentSlot.Ring1) | (1 << (int)CharacterEquipmentSlot.Ring2);

        private static int Mask(CharacterEquipmentSlot slot) =>
            (uint)slot <= (uint)CharacterEquipmentSlot.Adornment ? 1 << (int)slot : 0;

        private static bool IsBow(EquipmentItemDetails item) =>
            item?.Definition is WeaponDefinitionDataSO weapon && weapon.IsBow;

        private static bool BlocksBow(int occupied, EquipmentItemDetails item) =>
            (occupied & RightHandMask) != 0 && !(item?.Definition is QuiverDefinitionDataSO);

        private static int RecordedSlots(EquippedItem entry)
        {
            // Earlier saves recorded a bow once as a linked two-handed item in either hand.
            if (entry.TwoHanded && (Mask(entry.Slot) & HandMask) != 0 && IsBow(entry.Item))
                return OccupiedSlots(CharacterEquipmentSlot.OffHand, entry.Item, false);
            return OccupiedSlots(entry.Slot, entry.Item, entry.TwoHanded);
        }

        private static int OccupiedSlots(CharacterEquipmentSlot slot, EquipmentItemDetails item, bool twoHanded)
        {
            int mask = Mask(slot);
            if (mask == 0 || item == null || !item.Definition || item.Durability == null ||
                string.IsNullOrWhiteSpace(item.InstanceId)) return 0;
            if (item is WeaponItemDetails weapon)
            {
                if ((mask & HandMask) == 0) return 0;
                if (weapon.WeaponDefinition.IsBow) return mask & LeftHandMask;
                WeaponGrip grip = twoHanded ? WeaponGrip.TwoHanded : WeaponGrip.OneHanded;
                if ((weapon.WeaponDefinition.GripModes & grip) == 0) return 0;
                return twoHanded ? HandMask : mask;
            }
            if (twoHanded) return 0;
            if (item.Definition is QuiverDefinitionDataSO) return mask & RightHandMask;
            if (item is ShieldItemDetails) return mask & HandMask;
            if (item is ArmorItemDetails armor)
            {
                return armor.ArmorDefinition.EquipSlot switch
                {
                    ArmorSlot.Head => mask & Mask(CharacterEquipmentSlot.Head),
                    ArmorSlot.Torso => mask & Mask(CharacterEquipmentSlot.Torso),
                    ArmorSlot.Hands => mask & Mask(CharacterEquipmentSlot.Hands),
                    ArmorSlot.Feet => mask & Mask(CharacterEquipmentSlot.Feet),
                    _ => 0
                };
            }
            if (item is AccessoryItemDetails accessory)
            {
                var definition = accessory.AccessoryDefinition;
                return definition.AccessoryKind switch
                {
                    AccessoryKind.Ring when (mask & RingMask) != 0 =>
                        definition.RingRule == RingEquipRule.OccupiesBothSlots ? RingMask : mask,
                    AccessoryKind.Necklace => mask & Mask(CharacterEquipmentSlot.Necklace),
                    AccessoryKind.Belt => mask & Mask(CharacterEquipmentSlot.Belt),
                    AccessoryKind.Bracelet => mask & Mask(CharacterEquipmentSlot.Bracelet),
                    AccessoryKind.Adornment => mask & Mask(CharacterEquipmentSlot.Adornment),
                    _ => 0
                };
            }
            return 0;
        }

        public bool IsValid
        {
            get
            {
                int occupied = 0;
                bool hasShield = false;
                bool hasBow = false;
                bool rightHandBlocksBow = false;
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in Records)
                {
                    if (entry == null) return false;
                    int mask = RecordedSlots(entry);
                    if (mask == 0 || (mask & occupied) != 0 || !ids.Add(entry.Item.InstanceId)) return false;
                    if (entry.Item is QuiverItemDetails quiver && !quiver.TryClaimContents(ids)) return false;
                    if (entry.Item is ShieldItemDetails)
                    {
                        if (hasShield) return false;
                        hasShield = true;
                    }
                    hasBow |= IsBow(entry.Item);
                    rightHandBlocksBow |= BlocksBow(mask, entry.Item);
                    occupied |= mask;
                }
                return !hasBow || !rightHandBlocksBow;
            }
        }

        private EquippedItem Find(CharacterEquipmentSlot slot)
        {
            int requested = Mask(slot);
            foreach (var entry in Records)
                if (entry != null && (RecordedSlots(entry) & requested) != 0)
                    return entry;
            return null;
        }

        public EquipmentItemDetails GetItem(CharacterEquipmentSlot slot) => Find(slot)?.Item;

        public bool TryEquip(CharacterEquipmentSlot slot, EquipmentItemDetails item, bool twoHanded = false)
        {
            if (!CanWear(slot, item, ref twoHanded, null)) return false;
            backpack?.TryRemove(item);
            Records.Add(new EquippedItem(slot, item, twoHanded));
            return true;
        }

        private bool CanWear(CharacterEquipmentSlot slot, EquipmentItemDetails item, ref bool twoHanded,
            List<EquipmentItemDetails> displaced)
        {
            if (battleLocked) return false;
            bool bow = IsBow(item);
            if (bow) twoHanded = false;
            else if (item is WeaponItemDetails weapon && weapon.WeaponDefinition &&
                weapon.WeaponDefinition.GripModes == WeaponGrip.TwoHanded) twoHanded = true;
            int required = OccupiedSlots(slot, item, twoHanded);
            if (required == 0 || !IsValid) return false;
            if (slot == CharacterEquipmentSlot.MainHand && BlocksBow(required, item) &&
                IsBow(GetItem(CharacterEquipmentSlot.OffHand))) return false;
            foreach (var entry in Records)
            {
                if (entry.Item.InstanceId == item.InstanceId) return false;
                int occupied = RecordedSlots(entry);
                if ((occupied & required) != 0 || (bow && BlocksBow(occupied, entry.Item)))
                {
                    if (displaced == null) return false;
                    displaced.Add(entry.Item);
                }
                else if (item is ShieldItemDetails && entry.Item is ShieldItemDetails) return false;
            }
            var packed = backpack?.Find(item.InstanceId);
            return packed == null || packed.Item == item;
        }

        public bool CanEquipFromBackpack(CharacterEquipmentSlot slot, EquipmentItemDetails item) =>
            EquipFromPack(slot, item, null, null, 0, false, false);

        public bool TryEquipFromBackpack(CharacterEquipmentSlot slot, EquipmentItemDetails item) =>
            EquipFromPack(slot, item, null, null, 0, false, true);

        public bool CanMoveToBackpack(CharacterEquipmentSlot slot, EquipmentItemDetails worn,
            Vector2Int cell, int quarterTurns, bool flipped, ItemDetails swapTarget = null) =>
            MoveToPack(slot, worn, cell, quarterTurns, flipped, swapTarget, false);

        public bool TryMoveToBackpack(CharacterEquipmentSlot slot, EquipmentItemDetails worn,
            Vector2Int cell, int quarterTurns, bool flipped, ItemDetails swapTarget = null) =>
            MoveToPack(slot, worn, cell, quarterTurns, flipped, swapTarget, true);

        private bool MoveToPack(CharacterEquipmentSlot slot, EquipmentItemDetails worn, Vector2Int cell,
            int quarterTurns, bool flipped, ItemDetails swapTarget, bool commit)
        {
            if (battleLocked || backpack == null || worn == null || GetItem(slot) != worn ||
                backpack.Find(worn.InstanceId) != null) return false;
            if (swapTarget != null)
                return swapTarget is EquipmentItemDetails incoming &&
                    EquipFromPack(slot, incoming, worn, cell, quarterTurns, flipped, commit);
            return commit ? backpack.TryPlace(worn, cell, quarterTurns, flipped)
                : backpack.CanPlace(worn, cell, quarterTurns);
        }

        private bool EquipFromPack(CharacterEquipmentSlot slot, EquipmentItemDetails item,
            EquipmentItemDetails draggedWorn, Vector2Int? preferredCell, int quarterTurns, bool flipped, bool commit)
        {
            var packed = item == null ? null : backpack?.Find(item.InstanceId);
            if (packed == null || packed.Item != item) return false;
            var displaced = new List<EquipmentItemDetails>(2);
            bool twoHanded = false;
            if (!CanWear(slot, item, ref twoHanded, displaced)) return false;
            if (draggedWorn != null)
            {
                // Reserve the hovered position and drag orientation for the item in the player's hand.
                if (!displaced.Remove(draggedWorn)) return false;
                displaced.Insert(0, draggedWorn);
            }
            var returns = backpack.PlanEquipmentReturns(packed, displaced, preferredCell ?? packed.Cell, quarterTurns, flipped);
            if (returns == null) return false;
            if (!commit) return true;
            backpack.ExchangeEquipment(packed, returns);
            foreach (var old in displaced) RemovePackedItem(old);
            Records.Add(new EquippedItem(slot, item, twoHanded));
            return true;
        }

        public bool TryUnequip(CharacterEquipmentSlot slot)
        {
            if (battleLocked) return false;
            var entry = Find(slot);
            return entry != null && Records.Remove(entry);
        }
    }
}
