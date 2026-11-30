using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class ArrowItemDetails : ItemDetails
    {
        [SerializeField] private ArrowDefinitionDataSO definition;
        [SerializeField] private string quiverId;
        [SerializeField] private bool spent;

        public override ItemDefinitionDataSO Definition => definition;
        internal bool IsLoose => !spent && string.IsNullOrEmpty(quiverId);
        internal string QuiverId => quiverId;

        internal ArrowItemDetails(ArrowDefinitionDataSO definition) => this.definition = definition;
        internal void Load(string containerId) => quiverId = containerId;
        internal void RemoveFromQuiver(bool fired)
        {
            quiverId = null;
            spent = fired;
        }
    }
}
