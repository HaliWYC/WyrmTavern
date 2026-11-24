using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    public enum PotionEffectLifetime
    {
        Once,
        Days,
        CombatTurns,
        Permanent
    }

    [Serializable]
    public struct PotionEffectDetails
    {
        [SerializeField] private PotionKind kind;
        [SerializeField] private PotionEffectLifetime lifetime;
        [SerializeField, Min(1)] private int durationCount;

        public PotionKind Kind => kind;
        public PotionEffectLifetime Lifetime => lifetime;
        public int DurationCount => lifetime == PotionEffectLifetime.Days || lifetime == PotionEffectLifetime.CombatTurns
            ? Mathf.Max(1, durationCount)
            : 0;

        // The effect system will supply concrete effects and their parameters.
        // Days advance across game dates. Combat-turn effects expire with their battle.
    }
}
