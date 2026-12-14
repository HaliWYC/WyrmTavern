using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Combat;
using WyrmTavern.Character.Appearance;

namespace WyrmTavern.Characters
{
    [Serializable]
    public sealed class CharacterDetails
    {
        [SerializeField] private string instanceId;
        [SerializeField] private string definitionId;
        [SerializeField] private CharacterIdentity identity;
        [SerializeField] private CharacterAppearance appearance;
        [SerializeField] private CharacterAttributes attributes;
        [SerializeField, Min(0)] private int currentHitPoints;
        [SerializeField, Min(0)] private int currentMana;
        [SerializeField, Min(0)] private int health;
        [SerializeField, Min(1)] private int maxHealth;
        [SerializeField, Min(0)] private int hunger;
        [SerializeField, Min(1)] private int maxHunger;
        [SerializeField] private BodyPartInjury[] injuries;
        [SerializeField] private CharacterSpecializations specializations = new CharacterSpecializations();

        public const int PreparedActionSlotCount = 6;
        [SerializeField] private CharacterProgression progression;
        [SerializeField] private CharacterTraits traits = new();
        [SerializeField] private CharacterKnowledge knowledge = new();
        [SerializeField] private CharacterEquipment equipment = new();
        [SerializeField] private CharacterBackpack backpack = new();
        [SerializeField] private CharacterRelationships relationships = new();
        [SerializeField] private string[] favoriteItemDefinitionIds = Array.Empty<string>();
        [SerializeField] private string[] preparedActionIds = new string[PreparedActionSlotCount];
        [SerializeField] private int currentStamina;
        [SerializeField] private bool hasStaminaValue;
        [NonSerialized] private string preparationBattleId;

        public CharacterProgression Progression => progression ??= new CharacterProgression();
        public CharacterTraits Traits
        {
            get
            {
                traits ??= new CharacterTraits();
                traits.Bind(this);
                return traits;
            }
        }
        public CharacterKnowledge Knowledge => knowledge ??= new CharacterKnowledge();
        public CharacterEquipment Equipment
        {
            get { BindInventory(); return equipment; }
        }
        public CharacterBackpack Backpack
        {
            get { BindInventory(); return backpack; }
        }
        private void BindInventory()
        {
            equipment ??= new CharacterEquipment();
            backpack ??= new CharacterBackpack();
            equipment.Bind(backpack);
            backpack.Bind(equipment);
        }
        public CharacterRelationships Relationships => relationships ??= new CharacterRelationships();
        public IReadOnlyList<string> FavoriteItemDefinitionIds =>
            Array.AsReadOnly(favoriteItemDefinitionIds ?? Array.Empty<string>());
        public int CharacterLevel => Progression.CharacterLevel;
        public int AvailableFocusPoints => Math.Max(0, CharacterLevel - Specializations.TotalInvestedFocusPoints);
        public int MaxStamina => Math.Max(1, Traits.Apply(CharacterTraitStat.MaxStamina, Progression.BaseMaxStamina));
        public int CurrentStamina => hasStaminaValue ? Mathf.Clamp(currentStamina, 0, MaxStamina) : MaxStamina;
        public int StaminaRecoveryPerTurn => Progression.RecoveryPerTurn;
        public bool IsBattlePreparationLocked => preparationBattleId != null;
        private string[] PreparationSlots
        {
            get
            {
                // Older characters can have no slots, or a shorter serialized slot list.
                if (preparedActionIds == null || preparedActionIds.Length < PreparedActionSlotCount)
                    Array.Resize(ref preparedActionIds, PreparedActionSlotCount);
                return preparedActionIds;
            }
        }
        public IReadOnlyList<string> PreparedActionIds => Array.AsReadOnly(PreparationSlots);

        public string InstanceId => instanceId;
        public string DefinitionId => definitionId;
        public CharacterIdentity Identity => identity;
        public CharacterAppearance Appearance => appearance ??= new CharacterAppearance();
        public string DisplayName => identity.DisplayName;
        public CharacterAttributes BaseAttributes => attributes;
        public CharacterAttributes Attributes => new CharacterAttributes(
            Traits.Apply(CharacterTraitStat.Strength, attributes.Strength),
            Traits.Apply(CharacterTraitStat.Dexterity, attributes.Dexterity),
            Traits.Apply(CharacterTraitStat.Intelligence, attributes.Intelligence),
            Traits.Apply(CharacterTraitStat.Perception, attributes.Perception),
            Traits.Apply(CharacterTraitStat.Constitution, attributes.Constitution),
            Traits.Apply(CharacterTraitStat.Willpower, attributes.Willpower));
        public int CurrentHitPoints => Mathf.Clamp(currentHitPoints, 0, MaxHitPoints);
        public int CurrentMana => Mathf.Clamp(currentMana, 0, MaxMana);
        public int Health => health;
        public int MaxHealth => maxHealth;
        public int Hunger => hunger;
        public int MaxHunger => maxHunger;
        public bool IsDead => health == 0;
        public bool IsDown => currentHitPoints == 0 || IsDead;
        public IReadOnlyList<BodyPartInjury> Injuries => Array.AsReadOnly(injuries ?? Array.Empty<BodyPartInjury>());
        public CharacterSpecializations Specializations => specializations ??= new CharacterSpecializations();

        // Effective personal stats. Equipment protection and temporary battle effects are resolved by the authority.
        public int MaxHitPoints => Math.Max(1, Traits.Apply(CharacterTraitStat.MaxHitPoints,
            (int)Math.Min(int.MaxValue, 30L + 2L * (Attributes.Constitution - Baseline))));
        public int MaxMana => Math.Max(0, Traits.Apply(CharacterTraitStat.MaxMana,
            (int)Math.Min(int.MaxValue, 20L + Attributes.Intelligence - Baseline)));
        public int InitiativeBonus => Traits.Apply(CharacterTraitStat.Initiative, Mathf.Min(5, (Attributes.Strength - Baseline) / 4));
        public int PhysicalAttack
        {
            get
            {
                int strength = Attributes.Strength;
                int bonus = strength <= 30 ? Mathf.Min(5, (strength - Baseline) / 2) : Mathf.Min(10, 5 + (strength - 30) / 4);
                return Traits.Apply(CharacterTraitStat.PhysicalAttack, bonus);
            }
        }
        public int SpellPower => Math.Min(20, Traits.Apply(CharacterTraitStat.SpellPower, Mathf.Min(10, (Attributes.Intelligence - Baseline) / 2)));
        public int PhysicalDefense => Traits.Apply(CharacterTraitStat.PhysicalDefense, Mathf.Min(5, (Attributes.Constitution - Baseline) / 4));
        public int MagicResistance => Math.Min(10, Traits.Apply(CharacterTraitStat.MagicResistance, Mathf.Min(5, (Attributes.Willpower - Baseline) / 4)));
        public int MovementModifier => Traits.Apply(CharacterTraitStat.Movement, (Attributes.Dexterity - Baseline) / 4);
        public long NormalCarryWeightGrams => 30000L + 1500L * (Attributes.Constitution - Baseline);
        public long CarriedWeightGrams => Backpack.PackedWeightGrams + Equipment.EquippedWeightGrams;
        public int MovementCellsPerTurn
        {
            get
            {
                const int baseMovement = 4;
                int movement = Traits.Apply(CharacterTraitStat.Movement,
                    baseMovement + (Attributes.Dexterity - Baseline) / 4);
                if (movement <= 0 || IsDown) return 0;
                long weight = CarriedWeightGrams;
                long capacity = NormalCarryWeightGrams;
                if (weight <= capacity) return movement;
                // Compare in grams before rounding so exactly 115%, 130% and 150% are unambiguous.
                long scaled = weight * 100;
                if (scaled >= capacity * 150) return 0;
                int quarters = scaled <= capacity * 115 ? 3 : scaled <= capacity * 130 ? 2 : 1;
                return Math.Max(1, (int)((long)movement * quarters / 4));
            }
        }
        public int AccuracyModifier => Traits.Apply(CharacterTraitStat.Accuracy, Attributes.Perception - Baseline);
        public int EvasionModifier => Traits.Apply(CharacterTraitStat.Evasion, Attributes.Dexterity - Baseline);
        public int TenacityPercent => Mathf.Clamp(Traits.Apply(CharacterTraitStat.TenacityPercent, 0), 0, 100);
        internal long CriticalChanceQuarters => Traits.ApplyScaled(CharacterTraitStat.CriticalChancePercent, 60L + Attributes.Perception - Baseline, 4);
        internal long CriticalResistanceQuarters => Traits.ApplyScaled(CharacterTraitStat.CriticalResistancePercent, (long)Attributes.Willpower - Baseline, 4);
        public float CriticalChancePercent => CriticalChanceQuarters / 4f;
        public float CriticalResistancePercent => CriticalResistanceQuarters / 4f;

        private const int Baseline = CharacterAttributes.BaselineScore;

        public CharacterDetails(string displayName, CharacterAttributes attributes, bool hasTail = false,
            int maxHealth = 100, int maxHunger = 100)
            : this(new CharacterIdentity(displayName), attributes, hasTail, maxHealth, maxHunger) { }

        public CharacterDetails(CharacterIdentity identity, CharacterAttributes attributes, bool hasTail = false,
            int maxHealth = 100, int maxHunger = 100, string definitionId = "",
            CharacterGrowthDataSO growthRules = null, int startingLevel = 1,
            CharacterAppearanceDataSO startingAppearance = null)
        {
            if (string.IsNullOrWhiteSpace(identity.DisplayName))
                throw new ArgumentException("A character needs a display name.", nameof(identity));
            instanceId = Guid.NewGuid().ToString("N");
            this.definitionId = definitionId;
            this.identity = identity;
            appearance = startingAppearance ? startingAppearance.CreateAppearance() : new CharacterAppearance();
            progression = new CharacterProgression(growthRules, startingLevel);
            this.attributes = attributes;
            this.maxHealth = Mathf.Max(1, maxHealth);
            this.maxHunger = Mathf.Max(1, maxHunger);
            RecordStamina(MaxStamina);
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
            if (injuries == null) return -1;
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

        internal void RecordStamina(int value)
        {
            currentStamina = Mathf.Clamp(value, 0, MaxStamina);
            hasStaminaValue = true;
        }

        internal void ClampResourcePools()
        {
            currentHitPoints = CurrentHitPoints;
            currentMana = CurrentMana;
            if (hasStaminaValue) currentStamina = CurrentStamina;
        }

        internal void FinishCreation(string[] favorites)
        {
            favoriteItemDefinitionIds = favorites == null ? Array.Empty<string>() : (string[])favorites.Clone();
            currentHitPoints = MaxHitPoints;
            currentMana = MaxMana;
            RecordStamina(MaxStamina);
        }

        public bool TrySetAffinity(string targetInstanceId, int affinity)
        {
            if (string.IsNullOrWhiteSpace(targetInstanceId) || targetInstanceId == instanceId) return false;
            Relationships.SetAffinity(targetInstanceId, affinity);
            return true;
        }

        public bool CanInvestFocus(SpecializationId id, int points = 1) =>
            SpecializationRules.GetGroup(id) != SpecializationGroup.None &&
            points > 0 && points <= AvailableFocusPoints &&
            points <= SpecializationRules.MaxInvestedFocusPerBranch - Specializations.GetInvestedFocusPoints(id);

        public bool TryInvestFocus(SpecializationId id, int points = 1)
        {
            if (!CanInvestFocus(id, points)) return false;
            Specializations.InvestFocus(id, points);
            return true;
        }

        public int GetTrainingSoftLimit(SpecializationId id) =>
            Specializations.GetTrainingSoftLimit(id, Traits.GetFocusBonus(id), Traits.GetTrainingLimitBonus(id));

        public double GetTrainingMultiplier(SpecializationId id) =>
            Specializations.GetTrainingMultiplier(id, Traits.GetFocusBonus(id), Traits.GetTrainingLimitBonus(id))
            * Traits.GetTrainingMultiplier(id);

        public bool TryTrain(SpecializationId id, double baseXp)
        {
            if (SpecializationRules.GetGroup(id) == SpecializationGroup.None || !(baseXp > 0) || double.IsInfinity(baseXp))
                return false;
            Progression.Award(baseXp);
            Specializations.Train(id, baseXp, Traits.GetFocusBonus(id), Traits.GetTrainingMultiplier(id), Traits.GetTrainingLimitBonus(id));
            return true;
        }

        public bool KnowsAction(string id) => Knowledge.KnowsAction(id) || Specializations.KnowsAction(id);
        public bool TryGetKnownAction(string id, out BattleActionDataSO action) =>
            Knowledge.TryGetKnownAction(id, out action) || Specializations.TryGetKnownAction(id, out action);

        internal bool HasInvalidActionDefinition(string id, BattleActionDataSO expected) =>
            Knowledge.HasInvalidActionDefinition(id, expected) || Specializations.HasInvalidActionDefinition(id, expected);

        public bool TryPrepareAction(int slot, string actionId)
        {
            if (IsBattlePreparationLocked || slot < 0 || slot >= PreparedActionSlotCount) return false;
            var slots = PreparationSlots;
            if (slots.Length != PreparedActionSlotCount) return false;
            if (!string.IsNullOrEmpty(actionId))
            {
                if (BattleManager.IsBuiltInAction(actionId) || !KnowsAction(actionId)) return false;
                int other = Array.IndexOf(slots, actionId);
                if (other >= 0 && other != slot) return false;
            }
            slots[slot] = string.IsNullOrEmpty(actionId) ? null : actionId;
            return true;
        }

        internal bool TryLockBattlePreparation(string battleId)
        {
            if (IsBattlePreparationLocked || string.IsNullOrEmpty(battleId)) return false;
            preparationBattleId = battleId;
            Equipment.SetBattleLocked(true);
            return true;
        }

        internal void UnlockBattlePreparation(string battleId)
        {
            if (preparationBattleId != battleId) return;
            preparationBattleId = null;
            Equipment.SetBattleLocked(false);
        }
    }
}
