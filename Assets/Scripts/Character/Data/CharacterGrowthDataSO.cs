using System;
using UnityEngine;

namespace WyrmTavern.Characters
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Characters/Growth Rules")]
    public sealed class CharacterGrowthDataSO : ScriptableObject
    {
        // Playtest values until the campaign pace and the first weapon actions are tuned.
        internal const int FirstLevelCost = 100, CostIncrease = 50;
        internal const int StartingStamina = 10, StaminaIncrease = 1, TurnRecovery = 2;

        [SerializeField, Min(1)] private int firstLevelCost = FirstLevelCost;
        [SerializeField, Min(0)] private int costIncrease = CostIncrease;
        [SerializeField, Min(0), Tooltip("0 表示不限制角色等级。")] private int levelCap;
        [SerializeField, Min(1)] private int startingStamina = StartingStamina;
        [SerializeField, Min(0)] private int staminaIncrease = StaminaIncrease;
        [SerializeField, Min(0)] private int turnRecovery = TurnRecovery;

        internal int FirstCost => Math.Max(1, firstLevelCost);
        internal int Increment => Math.Max(0, costIncrease);
        internal int LastLevel => levelCap <= 0 ? int.MaxValue : levelCap;
        internal int BaseStamina => Math.Max(1, startingStamina);
        internal int StaminaPerLevel => Math.Max(0, staminaIncrease);
        internal int Recovery => Math.Max(0, turnRecovery);
    }
}
