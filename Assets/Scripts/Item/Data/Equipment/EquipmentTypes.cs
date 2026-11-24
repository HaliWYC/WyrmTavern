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
