using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class ToolDetails : ItemDetails
    {
        [SerializeField] private DurableToolDefinitionDataSO definition;
        [SerializeField] private DurabilityDetails durability;

        public override ItemDefinitionDataSO Definition => definition;
        public DurabilityDetails Durability => durability;

        internal ToolDetails(DurableToolDefinitionDataSO definition)
        {
            this.definition = definition;
            durability = new DurabilityDetails(definition.MaxDurability);
        }
    }
}
