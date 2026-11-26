namespace WyrmTavern.Combat
{
    public readonly struct BattleActionResult
    {
        public BattleActionRequest Request { get; }
        public bool Accepted { get; }
        public string Reason { get; }
        // 本次结算实际改变的目标战斗生命（HP）。长期健康独立记录。
        public int HealthDelta { get; }
        public int ManaSpent { get; }
        public int StaminaSpent { get; }
        public int ManaRestored { get; }
        public BattleAttackImpact AttackImpact { get; }
        public NormalAttackResult NormalAttack => AttackImpact as NormalAttackResult;

        internal BattleActionResult(BattleActionRequest request, bool accepted, string reason,
            int healthDelta = 0, int manaSpent = 0, int manaRestored = 0,
            BattleAttackImpact attackImpact = null, int staminaSpent = 0)
        {
            Request = request;
            Accepted = accepted;
            Reason = reason;
            HealthDelta = healthDelta;
            ManaSpent = manaSpent;
            StaminaSpent = staminaSpent;
            ManaRestored = manaRestored;
            AttackImpact = attackImpact;
        }
    }
}
