using WyrmTavern.Characters;

namespace WyrmTavern.Combat
{
    /// <summary>The encounter has established a successful ambush and authorized one opening attack.</summary>
    public readonly struct BattleAmbush
    {
        public string AttackerId { get; }
        public string TargetId { get; }
        public BodyPart? BodyPart { get; }
        public string ArrowDefinitionId { get; }

        public BattleAmbush(string attackerId, string targetId, BodyPart? bodyPart = null, string arrowDefinitionId = null)
        {
            AttackerId = attackerId;
            TargetId = targetId;
            BodyPart = bodyPart;
            ArrowDefinitionId = arrowDefinitionId;
        }
    }

    public readonly struct BattleAmbushResult
    {
        public BattleActionResult Attack { get; }
        public bool TargetSurprised { get; }

        internal BattleAmbushResult(BattleActionResult attack, bool targetSurprised)
        {
            Attack = attack;
            TargetSurprised = targetSurprised;
        }
    }

    public readonly struct BattleInitiativeRoll
    {
        public string ActorId { get; }
        public int DieRoll { get; }
        public int Bonus { get; }
        // A tie-break changes the position in the order without replacing this total.
        public int Total => DieRoll + Bonus;

        internal BattleInitiativeRoll(string actorId, int dieRoll, int bonus)
        {
            ActorId = actorId;
            DieRoll = dieRoll;
            Bonus = bonus;
        }
    }
}
