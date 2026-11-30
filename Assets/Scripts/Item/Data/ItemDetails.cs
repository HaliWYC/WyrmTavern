using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Serializable]
    public abstract class ItemDetails
    {
        // The existing counter layout provides its own dimensions when no definition asset is assigned.
        [SerializeField, HideInInspector] private int cols = 1;
        [SerializeField, HideInInspector] private int rows = 1;
        [SerializeField] private bool tradeRestricted;
        [SerializeField] private string instanceId;
        [SerializeField, InspectorName("品质")] private ItemQuality qualityTier;
        // Existing JSON saves store the individual item's score under "quality".
        [SerializeField, Range(0, 100), InspectorName("成色")] private int quality = 50;
        [SerializeField, InspectorName("已鉴定")] private bool appraised;

        public virtual ItemDefinitionDataSO Definition => null;
        public virtual string InstanceId => instanceId;
        public virtual string DisplayName => Definition ? Definition.DisplayName : string.Empty;
        public string DefinitionId => Definition ? Definition.DefinitionId : string.Empty;
        public ItemQuality Quality => qualityTier;
        public int QualityScore => Mathf.Clamp(quality, 0, 100);
        public bool IsAppraised => appraised;
        public Vector2Int GridSize => Definition ? Definition.GridSize :
            new Vector2Int(Mathf.Max(1, cols), Mathf.Max(1, rows));
        public virtual int WeightGrams => Definition ? Definition.WeightGrams : 0;
        public bool CanTrade => !tradeRestricted && (!Definition || Definition.CanTrade);

        internal bool TryMarkAppraised()
        {
            if (appraised) return false;
            appraised = true;
            return true;
        }

        // Inventory will own placement and ownership. Moving or gifting an existing item reuses its ID.
        internal void Initialize(ItemQuality initialQuality, int initialQualityScore)
        {
            instanceId = Guid.NewGuid().ToString("N");
            qualityTier = initialQuality;
            quality = Mathf.Clamp(initialQualityScore, 0, 100);
        }

        public Vector2Int GetOccupiedSize(int quarterTurns)
        {
            var size = GridSize;
            return (quarterTurns & 1) == 0 ? size : new Vector2Int(size.y, size.x);
        }
    }
}
