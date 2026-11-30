using System;
using UnityEngine;
using WyrmTavern.Characters;

namespace WyrmTavern.Combat
{
    public enum BattleActionKind
    {
        PhysicalDamage,
        MagicDamage,
        Heal,
        ApplyBuff,
        RestoreMana
    }

    public enum BattleTargetRule
    {
        Enemy,
        Ally,
        Self
    }

    public enum BattleModifierStat
    {
        PhysicalAttack,
        MagicPower,
        PhysicalDefense,
        MagicResistance
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Combat/Action")]
    public sealed class BattleActionDataSO : ScriptableObject
    {
        [SerializeField] private string actionId;
        [SerializeField, InspectorName("招式名称")] private string displayName;
        [SerializeField, InspectorName("招式说明"), TextArea] private string description;
        [SerializeField] private BattleActionKind kind;
        [SerializeField] private BattleTargetRule targetRule;
        [Tooltip("伤害或治疗的基础值；增减益可使用带符号的修正值。")]
        [SerializeField] private int baseAmount = 1;
        [SerializeField, Min(0)] private int manaCost;
        [SerializeField, Min(0)] private int staminaCost;
        [SerializeField, Tooltip("可选。需要持有该类武器（盾牌检查盾槽）。")] private SpecializationId requiredWeaponSpecialization;
        [SerializeField, Tooltip("该行动训练的武器或法术专精。留空表示不授予训练经验。")] private SpecializationId trainingSpecialization;
        [SerializeField, Min(0), Tooltip("仅对成功施加或刷新的增减益使用。")] private int fixedTrainingExperience = 12;
        [SerializeField] private BattleModifierStat buffStat;
        [Tooltip("战斗增减益持续的目标自身完整回合数。")]
        [SerializeField, Min(1)] private int buffTurns = 1;

        public string ActionId => actionId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description;
        public BattleActionKind Kind => kind;
        public BattleTargetRule TargetRule => targetRule;
        public int BaseAmount => baseAmount;
        public int ManaCost => manaCost;
        public int StaminaCost => staminaCost;
        public SpecializationId RequiredWeaponSpecialization => requiredWeaponSpecialization;
        public SpecializationId TrainingSpecialization => trainingSpecialization;
        public int FixedTrainingExperience => fixedTrainingExperience;
        public BattleModifierStat BuffStat => buffStat;
        public int BuffTurns => buffTurns;
        public bool CanPrepare => IsValid && !BattleManager.IsBuiltInAction(ActionId);

        public bool IsValid
        {
            get
            {
                if (string.IsNullOrWhiteSpace(actionId) || manaCost < 0 || staminaCost < 0 || fixedTrainingExperience < 0 ||
                    (requiredWeaponSpecialization != SpecializationId.None &&
                     SpecializationRules.GetGroup(requiredWeaponSpecialization) != SpecializationGroup.Physical) ||
                    (trainingSpecialization != SpecializationId.None &&
                     SpecializationRules.GetGroup(trainingSpecialization) is not (SpecializationGroup.Physical or SpecializationGroup.Magic)) ||
                    !Enum.IsDefined(typeof(BattleTargetRule), targetRule))
                    return false;

                switch (kind)
                {
                    case BattleActionKind.PhysicalDamage:
                    case BattleActionKind.MagicDamage:
                    case BattleActionKind.Heal:
                    case BattleActionKind.RestoreMana:
                        return baseAmount >= 0;
                    case BattleActionKind.ApplyBuff:
                        return baseAmount != 0 && buffTurns > 0 &&
                               Enum.IsDefined(typeof(BattleModifierStat), buffStat);
                    default:
                        return false;
                }
            }
        }
    }
}
