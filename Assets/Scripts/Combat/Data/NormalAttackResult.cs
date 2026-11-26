using System;
using System.Collections.Generic;
using WyrmTavern.Characters;

namespace WyrmTavern.Combat
{
    // One resolved attack. An absent roll or protection snapshot means that step was skipped.
    public sealed class NormalAttackResult : BattleAttackImpact
    {
        public string WeaponInstanceId { get; internal set; }
        public BodyPart BodyPart { get; internal set; }
        public int AttributeHitModifier { get; internal set; }
        public int WeaponHitModifier { get; internal set; }
        public int AimedPartModifier { get; internal set; }
        public int HitTargetRoll { get; internal set; }
        public int HitChancePercent => (21 - HitTargetRoll) * 5;
        public int HitRoll { get; internal set; }
        public bool Hit => HitRoll >= HitTargetRoll;
        public float CriticalChancePercent { get; internal set; }
        public int? CriticalRoll { get; internal set; }
        public int? ConfirmationRoll { get; internal set; }
        public bool Critical { get; internal set; }
        public int DieSides { get; internal set; }
        public IReadOnlyList<int> DamageRolls { get; internal set; } = Array.Empty<int>();
        public int PhysicalAttack { get; internal set; }
        public int WeaponDamageBonus { get; internal set; }
        public SpecializationId WeaponSpecialization { get; internal set; }
        public int SpecializationDamageBonus { get; internal set; }
        public int SpecializationBonusChancePercent { get; internal set; }
        public int? SpecializationBonusRoll { get; internal set; }
        public int ConditionalDamageBonus { get; internal set; }
        public int PhysicalRawDamage { get; internal set; }
        public int MagicRawDamage { get; internal set; }
        public int RawDamage => (int)Math.Min(int.MaxValue, (long)PhysicalRawDamage + MagicRawDamage);

        internal NormalAttackResult() { }
    }
}
