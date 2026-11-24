namespace WyrmTavern.Combat
{
    // Snapshot of one active attack and its optional passive reply.
    public class BattleAttackImpact
    {
        public BattleOpening? ConsumedOpening { get; internal set; }
        public bool ExploitedOpening { get; internal set; }
        public BattleProtectionResult? Protection { get; internal set; }
        public int HitPointsBefore { get; internal set; }
        public int HitPointsAfter { get; internal set; }
        public int ExtraInjury { get; internal set; }
        public long InjuryApplied { get; internal set; }
        public CounterattackResult Counterattack { get; internal set; }

        internal BattleAttackImpact() { }
    }
}
