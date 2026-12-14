using System;
using UnityEngine;
using WyrmTavern.Combat;
using WyrmTavern.Character.Appearance;

namespace WyrmTavern.Characters
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Characters/Character")]
    public sealed class CharacterDefinitionDataSO : ScriptableObject
    {
        [Serializable]
        private struct StartingSpecialization
        {
            [SerializeField] private SpecializationId specialization;
            [SerializeField, Min(0)] private int level;
            [SerializeField, Range(0, SpecializationRules.MaxInvestedFocusPerBranch)] private int startingFocusPoints;

            public SpecializationId Specialization => specialization;
            public int Level => level;
            public int Focus => startingFocusPoints;
        }

        [Serializable]
        private struct StartingTrait
        {
            public CharacterTraitDefinitionDataSO definition;
            public TraitSourceKind sourceKind;
            public string sourceId;
        }

        [Serializable]
        private struct StartingKnowledge
        {
            public string knowledgeId;
            public BattleActionDataSO action;
        }

        [SerializeField] private string definitionId;
        [SerializeField] private CharacterIdentity identity;
        [SerializeField] private CharacterAppearanceDataSO startingAppearance;
        [SerializeField] private CharacterAttributes attributes = CharacterAttributes.Baseline;
        [SerializeField] private bool hasTail;
        [SerializeField, Min(1)] private int maxHealth = 100;
        [SerializeField, Min(1)] private int maxHunger = 100;
        [SerializeField, Tooltip("未列出的专精从 0 级起步。")]
        private StartingSpecialization[] startingSpecializations = Array.Empty<StartingSpecialization>();

        [SerializeField, Min(1)] private int startingCharacterLevel = 1;
        [SerializeField] private CharacterGrowthDataSO growthRules;
        [SerializeField] private StartingTrait[] startingTraits = Array.Empty<StartingTrait>();
        [SerializeField] private StartingKnowledge[] startingKnowledgeRefs = Array.Empty<StartingKnowledge>();
        [SerializeField] private string[] startingPreparedActionIds = new string[CharacterDetails.PreparedActionSlotCount];
        [SerializeField] private string[] favoriteItemDefinitionIds = Array.Empty<string>();

        public string DefinitionId => definitionId;

        public CharacterDetails CreateCharacter()
        {
            var character = new CharacterDetails(identity, attributes, hasTail, maxHealth, maxHunger, definitionId,
                growthRules, Math.Max(1, startingCharacterLevel), startingAppearance);
            foreach (var start in startingTraits ?? Array.Empty<StartingTrait>())
                if (!character.Traits.TryGrant(start.definition, start.sourceKind, start.sourceId))
                    throw new InvalidOperationException($"{name} 的起始词条或来源无效。");
            foreach (var start in startingSpecializations ?? Array.Empty<StartingSpecialization>())
            {
                if (start.Level > 0 && !character.Specializations.TryRaiseLevel(start.Specialization, start.Level))
                    throw new InvalidOperationException($"{name} 的起始专精无效。");
                if (start.Focus > 0 && !character.TryInvestFocus(start.Specialization, start.Focus))
                    throw new InvalidOperationException($"{name} 的起始专注超出角色或单项预算。");
            }
            foreach (var entry in startingKnowledgeRefs ?? Array.Empty<StartingKnowledge>())
            {
                string id = string.IsNullOrWhiteSpace(entry.knowledgeId) && entry.action ? entry.action.ActionId : entry.knowledgeId;
                if (!character.Knowledge.TryLearn(id, entry.action))
                    throw new InvalidOperationException($"{name} 的起始知识重复或行动无效。");
            }
            if (startingPreparedActionIds != null)
                for (int i = 0; i < startingPreparedActionIds.Length; i++)
                    if (!string.IsNullOrEmpty(startingPreparedActionIds[i]) && !character.TryPrepareAction(i, startingPreparedActionIds[i]))
                        throw new InvalidOperationException($"{name} 的第 {i + 1} 个准备位无效、重复或尚未学会。");
            character.FinishCreation(favoriteItemDefinitionIds);
            return character;
        }
    }
}
