using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Characters
{
    [Serializable]
    public sealed class CharacterTraits
    {
        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private string traitId;
            [SerializeField] private CharacterTraitDefinitionDataSO definition;
            [SerializeField] private TraitSourceKind sourceKind;
            [SerializeField] private string sourceId;

            public CharacterTraitDefinitionDataSO Definition => definition;
            public string TraitId => traitId;
            public TraitSourceKind SourceKind => sourceKind;
            public string SourceId => sourceId;

            internal Entry(CharacterTraitDefinitionDataSO definition, TraitSourceKind sourceKind, string sourceId)
            {
                traitId = definition.TraitId;
                this.definition = definition;
                this.sourceKind = sourceKind;
                this.sourceId = sourceId;
            }
        }

        [SerializeField] private List<Entry> entries = new();
        [NonSerialized] private CharacterDetails owner;
        internal void Bind(CharacterDetails character) => owner = character;
        private List<Entry> Records => entries ??= new List<Entry>();
        public IReadOnlyList<Entry> Entries => Records.AsReadOnly();

        public bool TryGrant(CharacterTraitDefinitionDataSO definition, TraitSourceKind sourceKind, string sourceId)
        {
            if (!definition || string.IsNullOrWhiteSpace(definition.TraitId) ||
                !Enum.IsDefined(typeof(TraitSourceKind), sourceKind)) return false;
            sourceId ??= string.Empty;
            foreach (var entry in Records)
            {
                if (entry == null || entry.TraitId != definition.TraitId) continue;
                if (entry.Definition != definition || (entry.SourceKind == sourceKind && entry.SourceId == sourceId))
                    return false;
            }
            Records.Add(new Entry(definition, sourceKind, sourceId));
            owner?.ClampResourcePools();
            return true;
        }

        public bool TryRevoke(string traitId, TraitSourceKind sourceKind, string sourceId)
        {
            sourceId ??= string.Empty;
            int i = Records.FindIndex(entry => entry != null && entry.TraitId == traitId &&
                entry.SourceKind == sourceKind && entry.SourceId == sourceId);
            if (i < 0) return false;
            Records.RemoveAt(i);
            owner?.ClampResourcePools();
            return true;
        }

        // Multiple origins keep the trait active until the last origin is removed.
        private IEnumerable<CharacterTraitDefinitionDataSO.Effect> ActiveEffects()
        {
            if (Records.Count == 0) yield break;
            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in Records)
            {
                if (entry == null || !entry.Definition || string.IsNullOrWhiteSpace(entry.TraitId) ||
                    !visited.Add(entry.TraitId)) continue;
                foreach (var effect in entry.Definition.Effects)
                    if (effect != null) yield return effect;
            }
        }

        public long ApplyScaled(CharacterTraitStat stat, long baseValue, int unitsPerPoint,
            CharacterTraitTrigger trigger = CharacterTraitTrigger.Always)
        {
            if (entries == null || entries.Count == 0) return baseValue;
            long flat = 0, percent = 0;
            foreach (var effect in ActiveEffects())
            {
                if (effect.Kind != TraitEffectKind.StatModifier || effect.Stat != stat || effect.Trigger != trigger)
                    continue;
                if (effect.Operation == TraitOperation.Flat) flat += effect.Amount;
                else if (effect.Operation == TraitOperation.Percent) percent += effect.Amount;
            }
            decimal withFlat = Math.Clamp((decimal)baseValue + (decimal)flat * unitsPerPoint, long.MinValue, long.MaxValue);
            decimal factor = 1m + Math.Clamp(percent, int.MinValue, int.MaxValue) / 100m;
            return (long)Math.Clamp(decimal.Truncate(withFlat * factor), long.MinValue, long.MaxValue);
        }

        public int Apply(CharacterTraitStat stat, int baseValue,
            CharacterTraitTrigger trigger = CharacterTraitTrigger.Always) =>
            (int)Math.Clamp(ApplyScaled(stat, baseValue, 1, trigger), int.MinValue, int.MaxValue);

        public int GetBonus(CharacterTraitStat stat, CharacterTraitTrigger trigger = CharacterTraitTrigger.Always) =>
            Apply(stat, 0, trigger);

        private int GetTrainingAdjustment(SpecializationId specialization, TraitEffectKind kind)
        {
            if (SpecializationRules.GetGroup(specialization) == SpecializationGroup.None) return 0;
            long amount = 0;
            foreach (var effect in ActiveEffects())
                if (effect.Kind == kind && effect.Specialization == specialization) amount += effect.Amount;
            return (int)Math.Clamp(amount, int.MinValue, int.MaxValue);
        }

        public int GetFocusBonus(SpecializationId specialization) =>
            GetTrainingAdjustment(specialization, TraitEffectKind.Focus);

        public int GetTrainingLimitBonus(SpecializationId specialization) =>
            GetTrainingAdjustment(specialization, TraitEffectKind.TrainingLimit);

        public float GetTrainingMultiplier(SpecializationId specialization) =>
            Math.Max(0f, 1f + GetTrainingAdjustment(specialization, TraitEffectKind.TrainingRate) / 100f);

        public bool ResistsSurprise
        {
            get
            {
                foreach (var effect in ActiveEffects())
                    if (effect.Kind == TraitEffectKind.Rule && effect.Rule == CharacterTraitRule.ResistSurprise)
                        return true;
                return false;
            }
        }
    }
}
