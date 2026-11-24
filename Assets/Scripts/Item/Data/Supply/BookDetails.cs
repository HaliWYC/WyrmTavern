using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class BookDetails : ItemDetails
    {
        [SerializeField] private BookDefinitionDataSO definition;
        [SerializeField, Range(0, 100)] private int contentCompleteness;
        [SerializeField] private DurabilityDetails durability;
        [SerializeField] private ItemDefect[] defects = Array.Empty<ItemDefect>();

        public override ItemDefinitionDataSO Definition => definition;
        public int ContentCompleteness => Mathf.Clamp(contentCompleteness, 0, 100);
        public DurabilityDetails Durability => durability;
        public IReadOnlyList<ItemDefect> Defects => defects;

        internal BookDetails(BookDefinitionDataSO definition)
        {
            this.definition = definition;
            contentCompleteness = definition.DefaultCompleteness;
            durability = new DurabilityDetails(definition.MaxDurability);
        }

        // Study progress and learned knowledge belong to each reader.
        // The learning system will turn completeness into study speed for each study session.
    }
}
