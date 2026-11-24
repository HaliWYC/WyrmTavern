using WyrmTavern.Characters;

namespace WyrmTavern.Combat
{
    // A natural discovery check actually rolled at the end of a round, including a failed attempt.
    public readonly struct BattleOpeningCheck
    {
        public int Round { get; }
        public string TargetId { get; }
        public string SourceId { get; }
        public int Perception { get; }
        public int ChancePercent { get; }
        public int Roll { get; }
        public BodyPart? RevealedPart { get; }

        internal BattleOpeningCheck(int round, string targetId, string sourceId, int perception,
            int chancePercent, int roll, BodyPart? revealedPart)
        {
            Round = round;
            TargetId = targetId;
            SourceId = sourceId;
            Perception = perception;
            ChancePercent = chancePercent;
            Roll = roll;
            RevealedPart = revealedPart;
        }
    }

    // The encounter supplies intel together with the participant who learned it.
    public readonly struct BattleOpeningIntel
    {
        public string TargetId { get; }
        public BodyPart BodyPart { get; }

        public BattleOpeningIntel(string targetId, BodyPart bodyPart)
        {
            TargetId = targetId;
            BodyPart = bodyPart;
        }
    }

    public readonly struct BattleOpening
    {
        public string SourceId { get; }
        public BodyPart BodyPart { get; }
        public bool FromIntel { get; }
        // Inclusive. Intel is usable in rounds 1–3; discovery at the end of round 1 in rounds 2–4.
        public int ExpiresAfterRound { get; }

        internal BattleOpening(string sourceId, BodyPart bodyPart, bool fromIntel, int expiresAfterRound)
        {
            SourceId = sourceId;
            BodyPart = bodyPart;
            FromIntel = fromIntel;
            ExpiresAfterRound = expiresAfterRound;
        }
    }
}
