using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class ArmorItemDetails : EquipmentItemDetails
    {
        [SerializeField] private ArmorDefinitionDataSO definition;

        public override ItemDefinitionDataSO Definition => definition;
        public ArmorDefinitionDataSO ArmorDefinition => definition;

        internal ArmorItemDetails(ArmorDefinitionDataSO definition) : base(definition.MaxDurability)
        {
            this.definition = definition;
        }

        // TODO: 报价读取局部损耗；防护只在部件实际损毁后移除对应效果。
    }
}
