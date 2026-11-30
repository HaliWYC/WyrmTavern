using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class FoodAndDrinkDetails : ItemDetails
    {
        [SerializeField] private FoodAndDrinkDefinitionDataSO definition;
        [SerializeReference] private FoodAndDrinkBatchDetails batch;
        [SerializeField, Min(0)] private int remainingServings;
        [SerializeReference] private FreshnessDetails freshness;
        [SerializeField] private ItemDefect[] defects = Array.Empty<ItemDefect>();

        public override ItemDefinitionDataSO Definition => definition;
        public FoodAndDrinkBatchDetails Batch => batch;
        public int RemainingServings => remainingServings;
        public FreshnessDetails Freshness => freshness;
        public IReadOnlyList<ItemDefect> Defects => defects;

        internal FoodAndDrinkDetails(FoodAndDrinkDefinitionDataSO definition, int producedServings)
        {
            this.definition = definition;
            batch = new FoodAndDrinkBatchDetails(producedServings);
            remainingServings = producedServings;
            if (definition.Perishable)
                freshness = new FreshnessDetails();
        }

        // Portions inherit the batch's quality tier, quality score and current freshness.
        // The inventory system will transfer servings between actual containers.
        // Spoilage comes from freshness. Defects only record independent issues such as contamination.
    }
}
