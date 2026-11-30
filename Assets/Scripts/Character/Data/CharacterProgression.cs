using System;
using UnityEngine;

namespace WyrmTavern.Characters
{
    [Serializable]
    public sealed class CharacterProgression
    {
        [SerializeField] private double totalExperience;
        [SerializeField] private CharacterGrowthDataSO rules;

        public double TotalExperience => totalExperience;
        public int CharacterLevel
        {
            get
            {
                int low = 1, high = rules ? rules.LastLevel : int.MaxValue;
                while (low < high)
                {
                    int middle = low + (int)(((long)high - low + 1) / 2);
                    if (ExperienceAt(middle) <= totalExperience) low = middle;
                    else high = middle - 1;
                }
                return low;
            }
        }

        public int BaseMaxStamina => (int)Math.Min(int.MaxValue,
            (rules ? rules.BaseStamina : CharacterGrowthDataSO.StartingStamina) +
            (long)(CharacterLevel - 1) * (rules ? rules.StaminaPerLevel : CharacterGrowthDataSO.StaminaIncrease));
        public int RecoveryPerTurn => rules ? rules.Recovery : CharacterGrowthDataSO.TurnRecovery;

        /// <summary>Experience earned in the current level and its full cost. A zero cost denotes the last level.</summary>
        public (double earned, double required) GetLevelExperience()
        {
            int level = CharacterLevel;
            if (level == (rules ? rules.LastLevel : int.MaxValue)) return (0d, 0d);
            double start = ExperienceAt(level);
            return (Math.Max(0d, totalExperience - start), ExperienceAt(level + 1) - start);
        }

        internal CharacterProgression(CharacterGrowthDataSO rules = null, int startingLevel = 1)
        {
            this.rules = rules;
            if (startingLevel < 1 || (rules && startingLevel > rules.LastLevel))
                throw new ArgumentOutOfRangeException(nameof(startingLevel));
            totalExperience = ExperienceAt(startingLevel);
        }

        private double ExperienceAt(int level)
        {
            double steps = level - 1d;
            return steps * (rules ? rules.FirstCost : CharacterGrowthDataSO.FirstLevelCost) +
                steps * (steps - 1d) / 2d * (rules ? rules.Increment : CharacterGrowthDataSO.CostIncrease);
        }

        internal void Award(double rawExperience) =>
            totalExperience = Math.Min(double.MaxValue, totalExperience + rawExperience);
    }
}
