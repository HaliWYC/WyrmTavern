using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Characters
{
    // Values are serialized on character templates, weapons and specialization trees.
    public enum SpecializationId
    {
        None = 0,
        [InspectorName("剑")] Sword = 1,
        [InspectorName("矛")] Spear = 2,
        [InspectorName("盾")] Shield = 3,
        [InspectorName("匕首")] Dagger = 4,
        [InspectorName("锤")] Hammer = 5,
        [InspectorName("弓")] Bow = 6,
        [InspectorName("火焰")] Fire = 7,
        [InspectorName("冰霜")] Frost = 8,
        [InspectorName("光明")] Light = 9,
        [InspectorName("暗影")] Shadow = 10,
        [InspectorName("生命")] Life = 11,
        [InspectorName("死灵")] Necromancy = 12,
        [InspectorName("金属")] Metal = 13,
        [InspectorName("腐蚀")] Corrosion = 14,
        [InspectorName("砍伐")] Logging = 15,
        [InspectorName("挖掘")] Digging = 16,
        [InspectorName("取材")] Harvesting = 17,
        [InspectorName("锻造")] Smithing = 18,
        [InspectorName("炼药")] PotionMaking = 19,
        [InspectorName("卷轴制作")] ScrollCrafting = 20,
        [InspectorName("鉴定")] Appraisal = 21,
        [InspectorName("烹饪")] Cooking = 22,
        [InspectorName("交易")] Trading = 23
    }

    public enum SpecializationGroup { None, Physical, Magic, Gathering, Crafting, Daily }

    public static class SpecializationRules
    {
        public const int StandardMasteryLevel = 300;
        public const int MaxInvestedFocusPerBranch = 5;
        public const int FinalTier = 5;
        private const int LevelsPerTier = 50;
        private static readonly int[] totalPoints = { 0, 6, 14, 24, 36, 52, 60 };
        private static readonly int[] tierCosts = { 0, 3, 5, 8, 12, 16 };

        public static IReadOnlyList<SpecializationId> All { get; } = Array.AsReadOnly(
            Array.FindAll((SpecializationId[])Enum.GetValues(typeof(SpecializationId)),
                id => id != SpecializationId.None));

        public static SpecializationGroup GetGroup(SpecializationId id)
        {
            switch (id)
            {
                case SpecializationId.Sword:
                case SpecializationId.Spear:
                case SpecializationId.Shield:
                case SpecializationId.Dagger:
                case SpecializationId.Hammer:
                case SpecializationId.Bow:
                    return SpecializationGroup.Physical;
                case SpecializationId.Fire:
                case SpecializationId.Frost:
                case SpecializationId.Light:
                case SpecializationId.Shadow:
                case SpecializationId.Life:
                case SpecializationId.Necromancy:
                case SpecializationId.Metal:
                case SpecializationId.Corrosion:
                    return SpecializationGroup.Magic;
                case SpecializationId.Logging:
                case SpecializationId.Digging:
                case SpecializationId.Harvesting:
                    return SpecializationGroup.Gathering;
                case SpecializationId.Smithing:
                case SpecializationId.PotionMaking:
                case SpecializationId.ScrollCrafting:
                    return SpecializationGroup.Crafting;
                case SpecializationId.Appraisal:
                case SpecializationId.Cooking:
                case SpecializationId.Trading:
                    return SpecializationGroup.Daily;
                default:
                    return SpecializationGroup.None;
            }
        }

        public static bool IsAttackWeapon(SpecializationId id) =>
            id != SpecializationId.Shield && GetGroup(id) == SpecializationGroup.Physical;

        public static double GetExperienceForNextLevel(int level) => 15d + Math.Max(0, level) / 10d;

        public static int GetTrainingSoftLimit(int effectiveFocus, int talentLimitBonus = 0)
        {
            long softLimit = 50L + 50L * Math.Max(0, effectiveFocus) + talentLimitBonus;
            return (int)Math.Max(0L, Math.Min(int.MaxValue, softLimit));
        }

        public static double GetTrainingMultiplier(int level, int effectiveFocus, int talentLimitBonus = 0)
        {
            int softLimit = GetTrainingSoftLimit(effectiveFocus, talentLimitBonus);
            int currentLevel = Math.Max(0, level);
            if (currentLevel >= softLimit)
                return Math.Max(0d, 10d - (currentLevel - softLimit)) / 40d;

            double startingRate = 1d + 0.25d * Math.Max(0, effectiveFocus);
            return 0.25d + (startingRate - 0.25d) * (1d - (double)currentLevel / softLimit);
        }

        public static int GetUnlockedTier(int level) =>
            Mathf.Clamp(level / LevelsPerTier, 0, FinalTier);

        public static int GetEarnedPoints(int level) =>
            totalPoints[Mathf.Clamp(level, 0, StandardMasteryLevel) / LevelsPerTier];

        public static int GetTierCost(int tier) =>
            tier >= 1 && tier <= FinalTier ? tierCosts[tier] : 0;
    }
}
