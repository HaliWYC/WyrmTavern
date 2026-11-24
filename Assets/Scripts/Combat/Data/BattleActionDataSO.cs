using System;
using UnityEngine;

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
        [SerializeField] private BattleActionKind kind;
        [SerializeField] private BattleTargetRule targetRule;
        [Tooltip("伤害或治疗的基础值；增减益可使用带符号的修正值。")]
        [SerializeField] private int baseAmount = 1;
        [SerializeField, Min(0)] private int manaCost;
        [SerializeField] private BattleModifierStat buffStat;
        [Tooltip("战斗增减益持续的目标自身完整回合数。")]
        [SerializeField, Min(1)] private int buffTurns = 1;

        public string ActionId => actionId;
        public BattleActionKind Kind => kind;
        public BattleTargetRule TargetRule => targetRule;
        public int BaseAmount => baseAmount;
        public int ManaCost => manaCost;
        public BattleModifierStat BuffStat => buffStat;
        public int BuffTurns => buffTurns;

        public bool IsValid
        {
            get
            {
                if (string.IsNullOrWhiteSpace(actionId) || manaCost < 0 ||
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
