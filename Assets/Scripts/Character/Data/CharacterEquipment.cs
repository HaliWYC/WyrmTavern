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
        private List<EquippedItem> Records => slots ??= new List<EquippedItem>();

        internal void SetBattleLocked(bool locked) => battleLocked = locked;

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
                    if (entry?.Item != null) yield return entry.Item.InstanceId;
            }
        }

        private const int HandMask = (1 << (int)CharacterEquipmentSlot.MainHand) | (1 << (int)CharacterEquipmentSlot.OffHand);
        private const int RingMask = (1 << (int)CharacterEquipmentSlot.Ring1) | (1 << (int)CharacterEquipmentSlot.Ring2);

        private static int Mask(CharacterEquipmentSlot slot) =>
            (uint)slot <= (uint)CharacterEquipmentSlot.Adornment ? 1 << (int)slot : 0;

        private static int OccupiedSlots(CharacterEquipmentSlot slot, EquipmentItemDetails item, bool twoHanded)
        {
            int mask = Mask(slot);
            if (mask == 0 || item == null || !item.Definition || item.Durability == null ||
                string.IsNullOrWhiteSpace(item.InstanceId)) return 0;
            if (item is WeaponItemDetails weapon)
            {
                if ((mask & HandMask) == 0) return 0;
                WeaponGrip grip = twoHanded ? WeaponGrip.TwoHanded : WeaponGrip.OneHanded;
                if ((weapon.WeaponDefinition.GripModes & grip) == 0) return 0;
                return twoHanded ? HandMask : mask;
            }
            if (twoHanded) return 0;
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
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in Records)
                {
                    if (entry == null) return false;
                    int mask = OccupiedSlots(entry.Slot, entry.Item, entry.TwoHanded);
                    if (mask == 0 || (mask & occupied) != 0 || !ids.Add(entry.Item.InstanceId)) return false;
                    if (entry.Item is ShieldItemDetails)
                    {
                        if (hasShield) return false;
                        hasShield = true;
                    }
                    occupied |= mask;
                }
                return true;
            }
        }

        private EquippedItem Find(CharacterEquipmentSlot slot)
        {
            int requested = Mask(slot);
            foreach (var entry in Records)
                if (entry != null && (OccupiedSlots(entry.Slot, entry.Item, entry.TwoHanded) & requested) != 0)
                    return entry;
            return null;
        }

        public EquipmentItemDetails GetItem(CharacterEquipmentSlot slot) => Find(slot)?.Item;

        public bool TryEquip(CharacterEquipmentSlot slot, EquipmentItemDetails item, bool twoHanded = false)
        {
            if (battleLocked) return false;
            if (item is WeaponItemDetails weapon && weapon.WeaponDefinition &&
                weapon.WeaponDefinition.GripModes == WeaponGrip.TwoHanded) twoHanded = true;
            int required = OccupiedSlots(slot, item, twoHanded);
            if (required == 0 || !IsValid) return false;
            foreach (var entry in Records)
            {
                if (entry.Item.InstanceId == item.InstanceId ||
                    (OccupiedSlots(entry.Slot, entry.Item, entry.TwoHanded) & required) != 0 ||
                    (item is ShieldItemDetails && entry.Item is ShieldItemDetails)) return false;
            }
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
