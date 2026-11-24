using System;
using WyrmTavern.Items;

namespace WyrmTavern.Combat
{
    public readonly struct BattleEquipmentBlock
    {
        // 无装备时为默认快照，ItemId 为空。已损毁的装备仍有编号。
        public string ItemId { get; }
        public int PhysicalBlocked { get; }
        public int MagicBlocked { get; }
        public int MaxDurability { get; }
        public int DurabilityBefore { get; }
        public int DurabilityAfter { get; }
        public int ProtectionPercentBefore { get; }
        public int ProtectionPercentAfter { get; }
        public int ArmorBreakExtraWear { get; }

        internal BattleEquipmentBlock(EquipmentItemDetails item, int physicalBlocked, int magicBlocked,
            int durabilityBefore, int protectionPercentBefore, int protectionPercentAfter, int armorBreakExtraWear = 0)
        {
            ItemId = item.InstanceId;
            PhysicalBlocked = physicalBlocked;
            MagicBlocked = magicBlocked;
            MaxDurability = item.Durability.Max;
            DurabilityBefore = durabilityBefore;
            DurabilityAfter = item.Durability.Current;
            ProtectionPercentBefore = protectionPercentBefore;
            ProtectionPercentAfter = protectionPercentAfter;
            ArmorBreakExtraWear = armorBreakExtraWear;
        }
    }

    public readonly struct BattleProtectionResult
    {
        public BattleEquipmentBlock Shield { get; }
        public BattleEquipmentBlock Armor { get; }
        // 自身防御实际抵消的数值。负防御造成增伤时，该值为负。
        public int PhysicalDefenseApplied { get; }
        public int MagicResistanceApplied { get; }
        public int SelfDefenseApplied => (int)Math.Clamp((long)PhysicalDefenseApplied + MagicResistanceApplied, int.MinValue, int.MaxValue);
        public int PhysicalDamageAfterDefense { get; }
        public int MagicDamageAfterDefense { get; }
        public int DamageAfterDefense => (int)Math.Min((long)PhysicalDamageAfterDefense + MagicDamageAfterDefense, int.MaxValue);

        internal BattleProtectionResult(BattleEquipmentBlock shield, BattleEquipmentBlock armor,
            int physicalDefenseApplied, int magicResistanceApplied, int physicalDamageAfterDefense, int magicDamageAfterDefense)
        {
            Shield = shield;
            Armor = armor;
            PhysicalDefenseApplied = physicalDefenseApplied;
            MagicResistanceApplied = magicResistanceApplied;
            PhysicalDamageAfterDefense = physicalDamageAfterDefense;
            MagicDamageAfterDefense = magicDamageAfterDefense;
        }
    }
}
