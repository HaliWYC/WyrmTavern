using System;
using System.Collections.Generic;
using WyrmTavern.Characters;

namespace WyrmTavern.Combat
{
    // 两种分量可分别触发。均未触发时仍保留当时的判定骰；成功时共用一个回击部位。
    public sealed class CounterattackResult
    {
        public float PhysicalChancePercent { get; internal set; }
        public float MagicChancePercent { get; internal set; }
        public int? PhysicalRoll { get; internal set; }
        public int? MagicRoll { get; internal set; }
        public bool PhysicalTriggered => PhysicalRoll.HasValue && PhysicalRoll.Value <= PhysicalChancePercent * 2;
        public bool MagicTriggered => MagicRoll.HasValue && MagicRoll.Value <= MagicChancePercent * 2;
        public bool Triggered => PhysicalTriggered || MagicTriggered;
        public BodyPart? BodyPart { get; internal set; }
        public string WeaponInstanceId { get; internal set; }
        public BattleArrowSpent? ArrowSpent { get; internal set; }
        public IReadOnlyList<int> DamageRolls { get; internal set; } = Array.Empty<int>();
        public int PhysicalRawDamage { get; internal set; }
        public int MagicRawDamage { get; internal set; }
        public BattleProtectionResult? PhysicalProtection { get; internal set; }
        public BattleProtectionResult? MagicProtection { get; internal set; }
        public int DamageAfterDefense => (int)Math.Min(int.MaxValue,
            (long)(PhysicalProtection?.DamageAfterDefense ?? 0) + (MagicProtection?.DamageAfterDefense ?? 0));
        public int HitPointsBefore { get; internal set; }
        public int HitPointsAfter { get; internal set; }

        internal CounterattackResult() { }
    }
}
