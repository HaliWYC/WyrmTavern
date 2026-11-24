using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class CastScrollDetails : ItemDetails
    {
        [SerializeField] private CastScrollDefinitionDataSO definition;
        [SerializeField] private CastScrollDefinitionDataSO presentedAs;
        [SerializeField, Min(0)] private int remainingCharges;
        [SerializeReference] private DurabilityDetails durability;
        [SerializeField] private ItemDefect[] defects = Array.Empty<ItemDefect>();

        public override ItemDefinitionDataSO Definition => definition;
        public CastScrollDefinitionDataSO PresentedAs => presentedAs;
        public int RemainingCharges => remainingCharges;
        public DurabilityDetails Durability => durability;
        public IReadOnlyList<ItemDefect> Defects => defects;

        internal CastScrollDetails(CastScrollDefinitionDataSO definition)
        {
            this.definition = definition;
            remainingCharges = definition.InitialCharges;
            if (definition.MaxDurability > 0)
                durability = new DurabilityDetails(definition.MaxDurability);
        }

        // Ordinary scrolls are single-use. Casting will update charges and wear separately for reusable scrolls.
        // Appraisal will reveal existing damage and compare the label with the genuine definition.
    }
}
