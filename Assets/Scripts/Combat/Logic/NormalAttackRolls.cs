using System;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.Combat
{
    internal static class NormalAttackRolls
    {
        internal static NormalAttackResult Roll(Random dice, CharacterDetails actor, CharacterDetails target,
            WeaponItemDetails weapon, BodyPart part, int physicalAttack)
        {
            var definition = weapon.WeaponDefinition;
            int attributeModifier = (actor.AccuracyModifier - target.EvasionModifier) / 5;
            int partModifier = part switch
            {
                BodyPart.Hands => -4,
                BodyPart.Feet => -2,
                _ => 0
            };
            // Limits preserve a natural 1 miss and a natural 20 hit in all matchups.
            int threshold = (int)Math.Clamp(6L - attributeModifier - definition.AccuracyModifier - partModifier, 2L, 20L);
            int criticalQuarters = (int)Math.Clamp(actor.CriticalChanceQuarters - target.CriticalResistanceQuarters, 0L, 400L);
            var result = new NormalAttackResult
            {
                WeaponInstanceId = weapon.InstanceId,
                BodyPart = part,
                AttributeHitModifier = attributeModifier,
                WeaponHitModifier = definition.AccuracyModifier,
                AimedPartModifier = partModifier,
                HitTargetRoll = threshold,
                HitRoll = dice.Next(1, 21),
                CriticalChancePercent = criticalQuarters / 4f,
                DieSides = definition.AttackDieSides,
                PhysicalAttack = physicalAttack,
                WeaponDamageBonus = definition.AttackDamageBonus,
                HitPointsBefore = target.CurrentHitPoints,
                HitPointsAfter = target.CurrentHitPoints
            };
            if (!result.Hit) return result;

            // Each full 5% buys one high d20 face. Each remaining 0.25% buys
            // one confirmation face, only when the first roll is exactly on the boundary.
            int directFaces = criticalQuarters / 20;
            int confirmationFaces = criticalQuarters % 20;
            int roll = dice.Next(1, 21);
            result.CriticalRoll = roll;
            result.Critical = roll > 20 - directFaces;
            if (roll == 20 - directFaces && confirmationFaces > 0)
            {
                int confirmation = dice.Next(1, 21);
                result.ConfirmationRoll = confirmation;
                result.Critical = confirmation > 20 - confirmationFaces;
            }

            int count = definition.AttackDiceCount * (result.Critical ? 2 : 1);
            var rolls = new int[count];
            long damage = (long)physicalAttack + definition.AttackDamageBonus;
            for (int i = 0; i < rolls.Length; i++)
            {
                rolls[i] = dice.Next(1, definition.AttackDieSides + 1);
                damage += rolls[i];
            }
            result.DamageRolls = Array.AsReadOnly(rolls);
            result.PhysicalRawDamage = (int)Math.Clamp(damage, 0L, int.MaxValue);
            return result;
        }
    }
}
