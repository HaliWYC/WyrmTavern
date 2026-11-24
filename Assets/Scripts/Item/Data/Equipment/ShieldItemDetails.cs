using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class ShieldItemDetails : EquipmentItemDetails
    {
        [SerializeField] private ShieldDefinitionDataSO definition;

        public override ItemDefinitionDataSO Definition => definition;
        public ShieldDefinitionDataSO ShieldDefinition => definition;

        internal ShieldItemDetails(ShieldDefinitionDataSO definition) : base(definition.MaxDurability)
        {
            this.definition = definition;
        }
    }
}
