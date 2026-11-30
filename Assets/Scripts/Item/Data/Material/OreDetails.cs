using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public sealed class OreDetails : ItemDetails
    {
        [SerializeField] private OreDefinitionDataSO definition;
        [SerializeField, Range(0, 100)] private int purity = 100;

        public override ItemDefinitionDataSO Definition => definition;
        public int Purity => Mathf.Clamp(purity, 0, 100);

        internal OreDetails(OreDefinitionDataSO definition)
        {
            this.definition = definition;
        }

        // The item source will set this piece's purity. Pricing and refining will read it alongside QualityScore.
    }
}
