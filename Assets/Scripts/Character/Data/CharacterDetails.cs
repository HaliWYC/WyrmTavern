using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Characters
{
    [Serializable]
    public sealed class CharacterDetails
    {
        [SerializeField] private string instanceId;
        [SerializeField] private string definitionId;
        [SerializeField] private CharacterIdentity identity;
        [SerializeField] private CharacterAttributes attributes;
        [SerializeField, Min(0)] private int currentHitPoints;
        [SerializeField, Min(0)] private int currentMana;
        [SerializeField, Min(0)] private int health;
        [SerializeField, Min(1)] private int maxHealth;
        [SerializeField, Min(0)] private int hunger;
        [SerializeField, Min(1)] private int maxHunger;
        [SerializeField] private BodyPartInjury[] injuries;

        public string InstanceId => instanceId;
        public string DefinitionId => definitionId;
        public CharacterIdentity Identity => identity;
        public string DisplayName => identity.DisplayName;
        public CharacterAttributes Attributes => attributes;
        public int CurrentHitPoints => currentHitPoints;
        public int CurrentMana => currentMana;
        public int Health => health;
        public int MaxHealth => maxHealth;
        public int Hunger => hunger;
        public int MaxHunger => maxHunger;
        public bool IsDead => health == 0;
        public bool IsDown => currentHitPoints == 0 || IsDead;
        public IReadOnlyList<BodyPartInjury> Injuries => Array.AsReadOnly(injuries);

        // These are the character's own values before equipment, traits or active effects.
        public int MaxHitPoints => (int)Math.Min(int.MaxValue, 30L + 2L * (attributes.Constitution - Baseline));
        public int MaxMana => (int)Math.Min(int.MaxValue, 20L + attributes.Intelligence - Baseline);
        public int InitiativeBonus => Mathf.Min(5, (attributes.Strength - Baseline) / 4);
        public int PhysicalAttack => attributes.Strength <= 30
            ? Mathf.Min(5, (attributes.Strength - Baseline) / 2)
            : Mathf.Min(10, 5 + (attributes.Strength - 30) / 4);
        public int SpellPower => Mathf.Min(10, (attributes.Intelligence - Baseline) / 2);
        public int PhysicalDefense => Mathf.Min(5, (attributes.Constitution - Baseline) / 4);
        public int MagicResistance => Mathf.Min(5, (attributes.Willpower - Baseline) / 4);
        public int MovementModifier => (attributes.Dexterity - Baseline) / 4;
        public int AccuracyModifier => attributes.Perception - Baseline;
        public int EvasionModifier => attributes.Dexterity - Baseline;
        // Whole quarter-percent units keep the d20 confirmation threshold exact.
        internal long CriticalChanceQuarters => 60L + attributes.Perception - Baseline;
        internal long CriticalResistanceQuarters => (long)attributes.Willpower - Baseline;
        public float CriticalChancePercent => CriticalChanceQuarters / 4f;
        public float CriticalResistancePercent => CriticalResistanceQuarters / 4f;

        private const int Baseline = CharacterAttributes.BaselineScore;

        public CharacterDetails(string displayName, CharacterAttributes attributes, bool hasTail = false,
            int maxHealth = 100, int maxHunger = 100)
            : this(new CharacterIdentity(displayName), attributes, hasTail, maxHealth, maxHunger) { }

        public CharacterDetails(CharacterIdentity identity, CharacterAttributes attributes, bool hasTail = false,
            int maxHealth = 100, int maxHunger = 100, string definitionId = "")
        {
            if (string.IsNullOrWhiteSpace(identity.DisplayName))
                throw new ArgumentException("A character needs a display name.", nameof(identity));
            instanceId = Guid.NewGuid().ToString("N");
            this.definitionId = definitionId;
            this.identity = identity;
            this.attributes = attributes;
            this.maxHealth = Mathf.Max(1, maxHealth);
            this.maxHunger = Mathf.Max(1, maxHunger);
            currentHitPoints = MaxHitPoints;
            currentMana = MaxMana;
            health = this.maxHealth;
            hunger = this.maxHunger;
            injuries = hasTail ? new BodyPartInjury[5] : new BodyPartInjury[4];
            injuries[0] = new BodyPartInjury(BodyPart.Head);
            injuries[1] = new BodyPartInjury(BodyPart.Torso);
            injuries[2] = new BodyPartInjury(BodyPart.Hands);
            injuries[3] = new BodyPartInjury(BodyPart.Feet);
            if (hasTail)
                injuries[4] = new BodyPartInjury(BodyPart.Tail);
        }

        public bool HasBodyPart(BodyPart part) => FindBodyPart(part) >= 0;

        internal int FindBodyPart(BodyPart part)
        {
            for (int i = 0; i < injuries.Length; i++)
                if (injuries[i].BodyPart == part) return i;
            return -1;
        }

        // Combat writes the final values after resolving the action.
        internal void RecordVitality(int hitPoints, int remainingHealth)
        {
            currentHitPoints = hitPoints;
            health = remainingHealth;
        }

        internal void RecordMana(int remainingMana) => currentMana = remainingMana;
        internal void RecordInjury(int index, BodyPartInjury injury) => injuries[index] = injury;

        // Equipment will reference owned item instances. Proficiencies, specializations and
        // trait sources will supply modifiers after their progression rules are defined.
        // Relationships, NPC preferences and day-based upkeep belong to the world systems.
    }
}
