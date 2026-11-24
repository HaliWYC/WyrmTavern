using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class AccessoryItemDetails : EquipmentItemDetails
    {
        [SerializeField] private AccessoryDefinitionDataSO definition;

        public override ItemDefinitionDataSO Definition => definition;
        public AccessoryDefinitionDataSO AccessoryDefinition => definition;

        internal AccessoryItemDetails(AccessoryDefinitionDataSO definition) : base(definition.MaxDurability)
        {
            this.definition = definition;
        }
    }
}
