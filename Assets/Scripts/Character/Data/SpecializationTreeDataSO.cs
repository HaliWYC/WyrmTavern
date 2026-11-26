using System;
using System.Collections.Generic;
using UnityEngine;
using WyrmTavern.Combat;

namespace WyrmTavern.Characters
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Characters/Specialization Tree")]
    public sealed class SpecializationTreeDataSO : ScriptableObject
    {
        [Serializable]
        public sealed class Style
        {
            [SerializeField, Tooltip("本门内唯一的流派 ID。发布后保持稳定。")] private string styleId;
            [SerializeField] private string displayName;

            public string StyleId => styleId;
            public string DisplayName => displayName;
        }

        [Serializable]
        public sealed class Node
        {
            [SerializeField, Tooltip("本门内唯一的节点 ID。发布后保持稳定。")] private string nodeId;
            [SerializeField] private string displayName;
            [SerializeField, TextArea] private string description;
            [SerializeField, Range(1, SpecializationRules.FinalTier)] private int tier = 1;
            [SerializeField, Tooltip("第一至三层可留空作为公共技巧，第四、五层填写所属流派 ID。")]
            private string styleId;
            [SerializeField, Tooltip("若本节点授予主动招式，可在战前准备此行动。")] private BattleActionDataSO grantedAction;

            public string NodeId => nodeId;
            public string DisplayName => displayName;
            public string Description => description;
            public int Tier => tier;
            public string StyleId => styleId;
            public BattleActionDataSO GrantedAction => grantedAction;
        }

        [SerializeField] private SpecializationId specialization;
        [SerializeField] private Style[] styles = Array.Empty<Style>();
        [SerializeField] private Node[] nodes = Array.Empty<Node>();

        public SpecializationId Specialization => specialization;
        public IReadOnlyList<Style> Styles => Array.AsReadOnly(styles ?? Array.Empty<Style>());
        public IReadOnlyList<Node> Nodes => Array.AsReadOnly(nodes ?? Array.Empty<Node>());

        internal bool TryGetNode(string nodeId, out Node selected)
        {
            selected = null;
            if (string.IsNullOrWhiteSpace(nodeId) || nodes == null) return false;
            foreach (Node node in nodes)
            {
                if (node == null || node.NodeId != nodeId) continue;
                if (selected != null) return false;
                selected = node;
            }

            if (selected == null || SpecializationRules.GetTierCost(selected.Tier) == 0) return false;
            if (selected.GrantedAction != null && !selected.GrantedAction.CanPrepare) return false;
            if (string.IsNullOrEmpty(selected.StyleId))
                return selected.Tier < SpecializationRules.FinalTier - 1;

            if (!HasUniqueStyle(selected.StyleId)) return false;
            if (selected.Tier == SpecializationRules.FinalTier)
            {
                foreach (Node node in nodes)
                {
                    if (node != null && node != selected && node.Tier == selected.Tier &&
                        node.StyleId == selected.StyleId)
                        return false;
                }
            }
            return true;
        }

        private bool HasUniqueStyle(string styleId)
        {
            if (string.IsNullOrWhiteSpace(styleId) || styles == null) return false;
            int matches = 0;
            foreach (Style style in styles)
                if (style != null && style.StyleId == styleId) matches++;
            return matches == 1;
        }
    }
}
