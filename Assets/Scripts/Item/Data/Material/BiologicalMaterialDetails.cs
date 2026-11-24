using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class BiologicalMaterialDetails : ItemDetails
    {
        [SerializeField] private BiologicalMaterialDefinitionDataSO definition;
        [SerializeField] private string batchId;
        [SerializeField] private FreshnessDetails freshness = new();

        public override ItemDefinitionDataSO Definition => definition;
        public string BatchId => string.IsNullOrEmpty(batchId) ? InstanceId : batchId;
        public FreshnessDetails Freshness => freshness;

        internal BiologicalMaterialDetails(BiologicalMaterialDefinitionDataSO definition)
        {
            this.definition = definition;
        }

        // Connect batch sharing and day-based freshness to inventory and the calendar. Transfers retain the batch and freshness.
    }
}
