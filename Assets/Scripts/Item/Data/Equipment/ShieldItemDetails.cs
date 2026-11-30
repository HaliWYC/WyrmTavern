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
        public ProtectionValues CurrentProtection => definition.Protection.AtPercent(ProtectionValues.PercentAt(Durability));

        internal ShieldItemDetails(ShieldDefinitionDataSO definition) : base(definition.MaxDurability)
        {
            this.definition = definition;
        }
    }
}
