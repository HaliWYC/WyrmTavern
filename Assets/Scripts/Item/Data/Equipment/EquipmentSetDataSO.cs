using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Equipment/Set")]
    public sealed class EquipmentSetDataSO : ScriptableObject
    {
        [Serializable]
        public sealed class Piece
        {
            [SerializeField] private string pieceId;
            [SerializeField] private EquipmentDefinitionDataSO definition;

            public string PieceId => pieceId;
            public EquipmentDefinitionDataSO Definition => definition;
        }

        [Serializable]
        public sealed class Tier
        {
            [SerializeField, Min(1)] private int requiredNumerator = 1;
            [SerializeField, Min(1)] private int requiredDenominator = 1;

            public int RequiredNumerator => Mathf.Clamp(requiredNumerator, 1, RequiredDenominator);
            public int RequiredDenominator => Mathf.Max(1, requiredDenominator);

            // TODO: 效果系统接入后，配置该档的完整效果，只应用达到的最高一档。
        }

        [SerializeField] private string setId;
        [SerializeField] private string displayName;
        [SerializeField] private Piece[] pieces = Array.Empty<Piece>();
        [SerializeField] private Tier[] tiers = Array.Empty<Tier>();

        public string SetId => setId;
        public string DisplayName => displayName;
        public IReadOnlyList<Piece> Pieces => pieces;
        public IReadOnlyList<Tier> Tiers => tiers;

        // TODO: 装备系统只从实际穿戴的不同部件计算进度，同一部件的多件实物只计一次。
    }
}
