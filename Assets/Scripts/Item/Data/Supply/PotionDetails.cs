using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class PotionDetails : ItemDetails
    {
        [SerializeField] private PotionDefinitionDataSO definition;
        [SerializeField] private PotionDefinitionDataSO presentedAs;
        [SerializeField] private PotionEffectDetails[] effectList;
        [SerializeField, Min(0)] private int remainingDoses;
        [SerializeReference] private FreshnessDetails freshness;
        [SerializeReference] private DurabilityDetails durability;
        [SerializeField] private ItemDefect[] defects = Array.Empty<ItemDefect>();

        public override ItemDefinitionDataSO Definition => definition;
        public PotionDefinitionDataSO PresentedAs => presentedAs;
        public IReadOnlyList<PotionEffectDetails> EffectList => effectList;
        public int RemainingDoses => remainingDoses;
        public FreshnessDetails Freshness => freshness;
        public DurabilityDetails Durability => durability;
        public IReadOnlyList<ItemDefect> Defects => defects;

        internal PotionDetails(PotionDefinitionDataSO definition, PotionEffectDetails[] defaultEffects)
        {
            this.definition = definition;
            effectList = defaultEffects == null
                ? Array.Empty<PotionEffectDetails>()
                : (PotionEffectDetails[])defaultEffects.Clone();
            remainingDoses = definition.InitialDoses;
            if (definition.Perishable)
                freshness = new FreshnessDetails();
            if (definition.MaxDurability > 0)
                durability = new DurabilityDetails(definition.MaxDurability);
        }

        // Consumption applies the bottle's ordered effects and charges one dose.
        // The effect system will own active states, expiry and their targets.
    }
}
