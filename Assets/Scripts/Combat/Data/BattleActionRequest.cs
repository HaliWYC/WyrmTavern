using WyrmTavern.Characters;

namespace WyrmTavern.Combat
{
    public readonly struct BattleActionRequest
    {
        public string BattleId { get; }
        public int TurnNumber { get; }
        public string ActorId { get; }
        public string TargetId { get; }
        public string ActionId { get; }
        public BodyPart? BodyPart { get; }
        public string ArrowDefinitionId { get; }

        public BattleActionRequest(string battleId, int turnNumber, string actorId, string targetId,
            string actionId, BodyPart? bodyPart = null, string arrowDefinitionId = null)
        {
            BattleId = battleId;
            TurnNumber = turnNumber;
            ActorId = actorId;
            TargetId = targetId;
            ActionId = actionId;
            BodyPart = bodyPart;
            ArrowDefinitionId = arrowDefinitionId;
        }
    }
}
