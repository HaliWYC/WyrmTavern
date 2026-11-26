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
            // A null weapon represents the universal low-damage attack, which rolls 1d2.
            var definition = weapon?.WeaponDefinition;
            int weaponHit = definition ? definition.AccuracyModifier : 0;
            int attributeModifier = (int)(((long)actor.AccuracyModifier - target.EvasionModifier) / 5);
            int partModifier = part switch
            {
                BodyPart.Hands => -4,
                BodyPart.Feet => -2,
                _ => 0
            };
            // Limits preserve a natural 1 miss and a natural 20 hit in all matchups.
            int threshold = (int)Math.Clamp(6L - attributeModifier - weaponHit - partModifier, 2L, 20L);
            int criticalQuarters = (int)Math.Clamp(actor.CriticalChanceQuarters - target.CriticalResistanceQuarters, 0L, 400L);
            var specialization = definition ? definition.NormalAttackSpecialization : SpecializationId.None;
            var result = new NormalAttackResult
            {
                WeaponInstanceId = weapon?.InstanceId,
                BodyPart = part,
                AttributeHitModifier = attributeModifier,
                WeaponHitModifier = weaponHit,
                AimedPartModifier = partModifier,
                HitTargetRoll = threshold,
                HitRoll = dice.Next(1, 21),
                CriticalChancePercent = criticalQuarters / 4f,
                DieSides = definition ? definition.AttackDieSides : 2,
                PhysicalAttack = physicalAttack,
                WeaponDamageBonus = definition ? definition.AttackDamageBonus : 0,
                WeaponSpecialization = specialization,
                SpecializationDamageBonus = actor.Specializations.GetWeaponDamageBonus(specialization),
                SpecializationBonusChancePercent = actor.Specializations.GetWeaponBonusChancePercent(specialization),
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

            if (result.SpecializationBonusChancePercent > 0)
            {
                int bonusRoll = dice.Next(1, 101);
                result.SpecializationBonusRoll = bonusRoll;
                if (bonusRoll <= result.SpecializationBonusChancePercent) result.SpecializationDamageBonus++;
            }

            int modified = actor.Traits.Apply(CharacterTraitStat.PhysicalAttack, physicalAttack, CharacterTraitTrigger.OnHit);
            if (result.Critical)
                modified = actor.Traits.Apply(CharacterTraitStat.PhysicalAttack, modified, CharacterTraitTrigger.OnCriticalHit);
            result.ConditionalDamageBonus = (int)Math.Clamp((long)modified - physicalAttack, int.MinValue, int.MaxValue);
            int count = (definition ? definition.AttackDiceCount : 1) * (result.Critical ? 2 : 1);
            var rolls = new int[count];
            long damage = (long)modified + result.WeaponDamageBonus + result.SpecializationDamageBonus;
            for (int i = 0; i < rolls.Length; i++)
            {
                rolls[i] = dice.Next(1, result.DieSides + 1);
                damage += rolls[i];
            }
            result.DamageRolls = Array.AsReadOnly(rolls);
            result.PhysicalRawDamage = (int)Math.Clamp(damage, 0L, int.MaxValue);
            return result;
        }
    }
}
