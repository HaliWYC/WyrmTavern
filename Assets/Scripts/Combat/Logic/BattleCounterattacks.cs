using System;
using WyrmTavern.Items;

namespace WyrmTavern.Combat
{
    internal static class BattleCounterattacks
    {
        // Only an enemy's active hit reaches this resolver. Fixed damage components are identified
        // before protection, so absorbing all damage does not cancel an eligible counter roll.
        internal static CounterattackResult Resolve(Random dice, BattleParticipant defender,
            BattleParticipant attacker, bool physicalHit, bool magicHit, int nonAttributePhysicalAttack,
            int nonAttributeSpellPower, int targetPhysicalDefense, int targetMagicResistance)
        {
            var attributes = defender.Character.Attributes;
            if ((!physicalHit && !magicHit) || defender.Character.IsDown || attacker.Character.IsDown ||
                defender.TeamId == attacker.TeamId || (attributes.Constitution < 20 && attributes.Willpower < 20) ||
                !WithinReach(defender, attacker)) return null;

            // d200 represents each half-percent exactly. Only present damage types use a roll.
            var result = new CounterattackResult
            {
                PhysicalChancePercent = physicalHit ? ChancePercent(attributes.Constitution) : 0f,
                MagicChancePercent = magicHit ? ChancePercent(attributes.Willpower) : 0f,
                PhysicalRoll = physicalHit ? dice.Next(1, 201) : (int?)null,
                MagicRoll = magicHit ? dice.Next(1, 201) : (int?)null,
                HitPointsBefore = attacker.Character.CurrentHitPoints,
                HitPointsAfter = attacker.Character.CurrentHitPoints
            };
            if (!result.Triggered) return result;

            var injuries = attacker.Character.Injuries;
            var part = injuries[dice.Next(injuries.Count)].BodyPart;
            result.BodyPart = part;
            if (result.PhysicalTriggered)
            {
                WeaponItemDetails weapon = ChooseWeapon(defender.Weapon, defender.OffHandWeapon);
                if (weapon?.WeaponDefinition?.IsBow == true)
                {
                    if (BattleArrowSpent.TrySpend(defender.Character.Equipment.Quiver, null, out var arrow))
                        result.ArrowSpent = arrow;
                    else
                        weapon = null; // The unarmed physical reply still has its non-attribute bonuses.
                }
                long damage = (long)nonAttributePhysicalAttack + defender.PhysicalCounterBonus;
                if (weapon != null)
                {
                    var definition = weapon.WeaponDefinition;
                    result.WeaponInstanceId = weapon.InstanceId;
                    damage += definition.AttackDamageBonus;
                    var rolls = new int[definition.AttackDiceCount];
                    for (int i = 0; i < rolls.Length; i++)
                    {
                        rolls[i] = dice.Next(1, definition.AttackDieSides + 1);
                        damage += rolls[i];
                    }
                    result.DamageRolls = Array.AsReadOnly(rolls);
                }
                result.PhysicalRawDamage = (int)Math.Clamp(damage, 0L, int.MaxValue);
                result.PhysicalProtection = attacker.Protection.PreviewHit(part, result.PhysicalRawDamage, false, targetPhysicalDefense);
            }
            if (result.MagicTriggered)
            {
                long damage = (long)Math.Min(20, nonAttributeSpellPower) + defender.MagicCounterBonus;
                result.MagicRawDamage = (int)Math.Clamp(damage, 0L, int.MaxValue);
                result.MagicProtection = attacker.Protection.PreviewHit(part, result.MagicRawDamage, true, targetMagicResistance);
            }
            return result;
        }

        private static bool WithinReach(BattleParticipant defender, BattleParticipant attacker)
        {
            if (!defender.Cell.HasValue || !attacker.Cell.HasValue) return false;
            var origin = defender.Cell.Value;
            var target = attacker.Cell.Value;
            long distance = Math.Max(Math.Abs((long)origin.x - target.x), Math.Abs((long)origin.y - target.y));
            return distance >= 1 && distance <= 2;
        }

        private static float ChancePercent(int score) => 10f + 1.5f * (Math.Clamp(score, 20, 30) - 20);

        private static WeaponItemDetails ChooseWeapon(WeaponItemDetails main, WeaponItemDetails off)
        {
            var a = main?.WeaponDefinition;
            var b = off?.WeaponDefinition;
            if (!b || !b.HasNormalAttack) return a && a.HasNormalAttack ? main : null;
            if (!a || !a.HasNormalAttack) return off;

            long mainMax = (long)a.AttackDiceCount * a.AttackDieSides;
            long offMax = (long)b.AttackDiceCount * b.AttackDieSides;
            if (mainMax != offMax) return mainMax > offMax ? main : off;

            // Twice the expected roll is dice * (sides + 1), i.e. maximum + count.
            // With equal maxima, more dice have the higher mean. Exact ties favour the main hand.
            return a.AttackDiceCount >= b.AttackDiceCount ? main : off;
        }
    }
}
