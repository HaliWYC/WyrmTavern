using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    public enum PotionKind
    {
        Restoration,
        Cleansing,
        Enhancement
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Supply/Potion")]
    public sealed class PotionDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private PotionKind kind;
        [SerializeField, Min(1)] private int initialDoses = 1;
        [SerializeField, Min(0)] private int maxDurability;
        [SerializeField] private bool perishable;
        [SerializeField] private PotionEffectDetails[] defaultEffects = Array.Empty<PotionEffectDetails>();

        public override ItemBranch Branch => ItemBranch.Potion;
        public PotionKind Kind => kind;
        public int InitialDoses => Mathf.Max(1, initialDoses);
        public int MaxDurability => Mathf.Max(0, maxDurability);
        public bool Perishable => perishable;

        protected override ItemDetails CreateDetails() => new PotionDetails(this, defaultEffects);

        // Targeting, permitted usage and appraisal are provided by their respective future systems.
    }
}
