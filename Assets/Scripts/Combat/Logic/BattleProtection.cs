using System;
using System.Collections.Generic;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat
{
    public sealed class BattleProtection
    {
        private enum HitMode { Active, Opening, Counterattack }
        private readonly ShieldItemDetails shield;
        private readonly Dictionary<BodyPart, ArmorItemDetails> armorByPart = new();
        private readonly HashSet<string> itemIds = new(StringComparer.Ordinal);
        internal bool HasShield => shield != null;

        internal bool Matches(ShieldItemDetails equippedShield, IReadOnlyList<ArmorItemDetails> armor)
        {
            if (shield != equippedShield || armorByPart.Count != armor.Count) return false;
            foreach (var item in armor)
                if (!armorByPart.ContainsValue(item)) return false;
            return true;
        }

        public BattleProtection(ShieldItemDetails shield = null, IReadOnlyList<ArmorItemDetails> armor = null)
        {
            this.shield = shield;
            if (shield != null) Register(shield);
            if (armor == null) return;
            foreach (var item in armor)
            {
                Register(item);
                var part = item.ArmorDefinition.EquipSlot switch
                {
                    ArmorSlot.Head => BodyPart.Head,
                    ArmorSlot.Torso => BodyPart.Torso,
                    ArmorSlot.Hands => BodyPart.Hands,
                    ArmorSlot.Feet => BodyPart.Feet,
                    _ => throw new ArgumentException("Invalid armor slot.", nameof(armor))
                };
                if (!armorByPart.TryAdd(part, item))
                    throw new ArgumentException("Two items occupy the same armor slot.", nameof(armor));
            }
        }

        private void Register(EquipmentItemDetails item)
        {
            if (item == null || !item.Definition || item.Durability == null ||
                string.IsNullOrWhiteSpace(item.InstanceId) || !itemIds.Add(item.InstanceId))
                throw new ArgumentException("Battle equipment requires a distinct, initialized item.", nameof(item));
        }

        internal bool TryClaimEquipment(HashSet<string> equippedIds)
        {
            if (equippedIds.Overlaps(itemIds)) return false;
            equippedIds.UnionWith(itemIds);
            return true;
        }

        internal int Mitigate(BodyPart part, int incoming, bool magical, CharacterAttributes attackerAttributes,
            int selfDefense)
            => ResolveHit(part, incoming, magical, attackerAttributes, selfDefense).DamageAfterDefense;

        internal BattleProtectionResult ResolveHit(BodyPart part, int incoming, bool magical,
            CharacterAttributes attacker, int selfDefense) =>
            Resolve(part, magical ? 0 : incoming, magical ? incoming : 0, attacker, selfDefense, selfDefense, HitMode.Active);

        internal BattleProtectionResult ResolveActiveHit(BodyPart part, int physical, int magic, CharacterAttributes attacker,
            int physicalDefense, int magicResistance, bool bypassPartArmor) =>
            Resolve(part, physical, magic, attacker, physicalDefense, magicResistance, bypassPartArmor ? HitMode.Opening : HitMode.Active);

        internal BattleProtectionResult PreviewHit(BodyPart part, int incoming, bool magical, int selfDefense) =>
            Resolve(part, magical ? 0 : incoming, magical ? incoming : 0, default, selfDefense, selfDefense, HitMode.Counterattack);

        private BattleProtectionResult Resolve(BodyPart part, int physical, int magic,
            CharacterAttributes attacker, int physicalDefense, int magicResistance, HitMode mode)
        {
            ResolveEquipment(part, attacker, mode, ref physical, ref magic, out var shieldBlock, out var armorBlock);
            int physicalDamage = AfterInnateDefense(physical, physicalDefense);
            int magicDamage = AfterInnateDefense(magic, magicResistance);
            return new BattleProtectionResult(shieldBlock, armorBlock, physical - physicalDamage,
                magic - magicDamage, physicalDamage, magicDamage);
        }

        private static int AfterInnateDefense(int remaining, int defense) =>
            remaining > 0 ? (int)Math.Clamp((long)remaining - defense, 0L, int.MaxValue) : 0;

        internal void MitigateEquipment(BodyPart part, CharacterAttributes attacker, ref int physical, ref int magic)
            => ResolveEquipment(part, attacker, HitMode.Active, ref physical, ref magic, out _, out _);

        private void ResolveEquipment(BodyPart part, CharacterAttributes attacker, HitMode mode, ref int physical, ref int magic,
            out BattleEquipmentBlock shieldBlock, out BattleEquipmentBlock armorBlock)
        {
            shieldBlock = default;
            armorBlock = default;
            if (shield != null)
                shieldBlock = BlockWith(shield, shield.ShieldDefinition.Protection, attacker, mode, ref physical, ref magic);
            if (armorByPart.TryGetValue(part, out var armor))
                armorBlock = BlockWith(armor, armor.ArmorDefinition.Protection, attacker, mode, ref physical, ref magic);
        }

        private static BattleEquipmentBlock BlockWith(EquipmentItemDetails item, ProtectionValues resistance,
            CharacterAttributes attacker, HitMode mode, ref int physical, ref int magic)
        {
            var durability = item.Durability;
            int before = durability.Current;
            int percent = ProtectionPercent(before, durability.Max);
            if (mode == HitMode.Opening && item is ArmorItemDetails)
                return new BattleEquipmentBlock(item, 0, 0, before, percent, percent);

            int blockedPhysical = Math.Min(physical, CurrentResistance(resistance.PhysicalResistance, percent));
            int blockedMagic = Math.Min(magic, CurrentResistance(resistance.MagicResistance, percent));
            int extraWear = 0;
            // 本次两种分量均使用受击前档位。跨档只影响下一击，混伤只扣一次基础耐久。
            if (mode != HitMode.Counterattack && (blockedPhysical > 0 || blockedMagic > 0))
            {
                long wear = 1;
                if (item is ArmorItemDetails)
                {
                    int physicalWear = blockedPhysical > 0 ? physical / resistance.PhysicalResistance : 0;
                    int magicWear = blockedMagic > 0 ? magic / resistance.MagicResistance : 0;
                    wear += ArmorBreakWear(physicalWear, magicWear, attacker);
                    long baseline = 1L + physicalWear + magicWear;
                    extraWear = (int)(Math.Min(before, wear) - Math.Min(before, baseline));
                }
                durability.ApplyWear((int)Math.Min(before, wear));
            }

            physical -= blockedPhysical;
            magic -= blockedMagic;
            return new BattleEquipmentBlock(item, blockedPhysical, blockedMagic, before, percent,
                ProtectionPercent(durability.Current, durability.Max), extraWear);
        }

        private static long ArmorBreakWear(long physicalWear, long magicWear, CharacterAttributes attacker)
        {
            int strengthBonus = ArmorBreakContribution(attacker.Strength);
            int magicBonus = ArmorBreakContribution(attacker.Intelligence);
            // 两项都超过 20 时，两种伤害共同享受双修加成。用 200 为分母保留逐击向下取整。
            return strengthBonus > 0 && magicBonus > 0
                ? (physicalWear + magicWear) * (200 + strengthBonus + magicBonus) / 200
                : physicalWear * (200 + strengthBonus) / 200 + magicWear * (200 + magicBonus) / 200;
        }

        private static int ArmorBreakContribution(int score)
        {
            int steps = Math.Clamp(score, 20, 30) - 20;
            return steps * (steps + 10);
        }

        private static int ProtectionPercent(int remaining, int maximum)
        {
            if (remaining == 0) return 0;
            if (remaining * 2L > maximum) return 100;
            return remaining * 4L > maximum ? 75 : 50;
        }

        private static int CurrentResistance(int intactResistance, int percent)
        {
            if (percent == 0 || intactResistance == 0) return 0;
            return Math.Max(1, (int)((long)intactResistance * percent / 100));
        }
    }
}
