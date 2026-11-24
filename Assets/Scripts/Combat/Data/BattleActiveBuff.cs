namespace WyrmTavern.Combat
{
    public sealed class BattleActiveBuff
    {
        public string SourceId { get; }
        public string ActionId { get; }
        public BattleModifierStat Stat { get; }
        public int Amount { get; }
        public int StartTurn { get; }
        public int RemainingTurns { get; private set; }

        private int lastCountedTurn;

        internal BattleActiveBuff(string sourceId, string actionId, BattleModifierStat stat, int amount,
            int remainingTurns, int startTurn)
        {
            SourceId = sourceId;
            ActionId = actionId;
            Stat = stat;
            Amount = amount;
            StartTurn = startTurn;
            RemainingTurns = remainingTurns;
            lastCountedTurn = startTurn;
        }

        // 管理器只在受影响者本人的回合结束时调用。全场回合序号仅用于防重复和排除当回合。
        internal bool TickTurn(int completedTurn)
        {
            if (completedTurn > lastCountedTurn && RemainingTurns > 0)
            {
                RemainingTurns--;
                lastCountedTurn = completedTurn;
            }
            return RemainingTurns == 0;
        }
    }
}
