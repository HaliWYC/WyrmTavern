using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Characters
{
    public enum TraitSourceKind { Creation, Bloodline, Background, Profession, Acquired, Nation }
    public enum CharacterTraitTrigger { Always, OnHit, OnCriticalHit, OnTakingHit }
    public enum TraitEffectKind { StatModifier, Focus, TrainingLimit, TrainingRate, Rule }
    public enum TraitOperation { Flat, Percent }
    public enum CharacterTraitRule { ResistSurprise }
    public enum CharacterTraitStat
    {
        PhysicalAttack, SpellPower, PhysicalDefense, MagicResistance, Accuracy, Evasion, Initiative, Movement,
        CriticalChancePercent, CriticalResistancePercent, TenacityPercent, Strength, Dexterity, Intelligence,
        Perception, Constitution, Willpower, MaxHitPoints, MaxMana, MaxStamina
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Characters/Trait")]
    public sealed class CharacterTraitDefinitionDataSO : ScriptableObject
    {
        [Serializable]
        public sealed class Effect
        {
            [SerializeField] private TraitEffectKind kind;
            [Tooltip("数值效果生效的时机。受击指目标，命中和暴击指发起主动攻击的一方。")]
            [SerializeField] private CharacterTraitTrigger trigger;
            [SerializeField] private CharacterTraitStat stat;
            [SerializeField] private TraitOperation operation;
            [Tooltip("数值修正使用固定值或百分比。定向专注和训练上限使用点数，学习速度使用百分点。")]
            [SerializeField] private int amount;
            [SerializeField] private SpecializationId specialization;
            [SerializeField] private CharacterTraitRule rule;

            public TraitEffectKind Kind => kind;
            public CharacterTraitTrigger Trigger => trigger;
            public CharacterTraitStat Stat => stat;
            public TraitOperation Operation => operation;
            public int Amount => amount;
            public SpecializationId Specialization => specialization;
            public CharacterTraitRule Rule => rule;
        }

        [SerializeField] private string traitId;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField, Min(0)] private int qualityTier;
        [SerializeField] private Effect[] effects = Array.Empty<Effect>();

        public string TraitId => traitId;
        public string DisplayName => displayName;
        public string Description => description;
        public int QualityTier => qualityTier;
        public IReadOnlyList<Effect> Effects => Array.AsReadOnly(effects ?? Array.Empty<Effect>());
    }
}
