using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class StandardItemDetails : ItemDetails
    {
        [SerializeField] private ItemDefinitionDataSO definition;

        public override ItemDefinitionDataSO Definition => definition;

        internal StandardItemDetails(ItemDefinitionDataSO definition)
        {
            this.definition = definition;
        }
    }
}
