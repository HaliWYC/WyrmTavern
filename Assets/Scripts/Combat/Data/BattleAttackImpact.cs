using WyrmTavern.Items;

namespace WyrmTavern.Combat
{
    public readonly struct BattleArrowSpent
    {
        public string QuiverInstanceId { get; }
        public string ArrowInstanceId { get; }
        public string ArrowDefinitionId { get; }
        public int CountBefore => CountAfter + 1;
        public int CountAfter { get; }

        private BattleArrowSpent(QuiverItemDetails quiver, ItemDetails arrow)
        {
            QuiverInstanceId = quiver.InstanceId;
            ArrowInstanceId = arrow.InstanceId;
            ArrowDefinitionId = arrow.DefinitionId;
            CountAfter = quiver.Count;
        }

        internal static bool TrySpend(QuiverItemDetails quiver, string definitionId, out BattleArrowSpent? spent)
        {
            spent = null;
            var arrow = quiver?.PeekArrow(definitionId);
            if (arrow == null || !quiver.TryConsumeArrow(arrow)) return false;
            spent = new BattleArrowSpent(quiver, arrow);
            return true;
        }
    }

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
        public BattleArrowSpent? ArrowSpent { get; internal set; }

        internal BattleAttackImpact() { }
    }
}
