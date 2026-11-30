using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    public enum WeaponCategory
    {
        Melee,
        Ranged,
        Magic
    }

    [Flags]
    public enum WeaponGrip
    {
        OneHanded = 1,
        TwoHanded = 2
    }

    public enum ProjectileMode
    {
        None,
        ExternalAmmo,
        ThrownWeapon
    }

    public enum BowKind
    {
        None, Longbow, Shortbow
    }

    public enum ArmorSlot
    {
        Head,
        Torso,
        Hands,
        Feet
    }

    public enum ArmorWeightClass
    {
        Light,
        Medium,
        Heavy
    }

    [Serializable]
    public struct ProtectionValues
    {
        [SerializeField, Min(0)] private int physicalResistance;
        [SerializeField, Min(0)] private int magicResistance;

        public int PhysicalResistance => Mathf.Max(0, physicalResistance);
        public int MagicResistance => Mathf.Max(0, magicResistance);

        internal static int PercentAt(DurabilityDetails durability)
        {
            int remaining = durability.Current;
            if (remaining == 0) return 0;
            if (remaining * 2L > durability.Max) return 100;
            return remaining * 4L > durability.Max ? 75 : 50;
        }

        internal ProtectionValues AtPercent(int percent)
        {
            int Scale(int intact) => percent == 0 || intact == 0 ? 0 : Math.Max(1, (int)((long)intact * percent / 100));
            return new ProtectionValues
            {
                physicalResistance = Scale(PhysicalResistance),
                magicResistance = Scale(MagicResistance)
            };
        }
    }

    public enum AccessoryKind
    {
        Ring,
        Necklace,
        Belt,
        Bracelet,
        Adornment
    }

    public enum RingEquipRule
    {
        AllowStacking,
        SingleActive,
        OccupiesBothSlots
    }
}
