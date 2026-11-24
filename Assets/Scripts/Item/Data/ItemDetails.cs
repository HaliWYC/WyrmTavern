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
        [SerializeField, Range(0, 100)] private int quality = 50;

        public virtual ItemDefinitionDataSO Definition => null;
        public virtual string InstanceId => instanceId;
        public virtual string DisplayName => Definition ? Definition.DisplayName : string.Empty;
        public string DefinitionId => Definition ? Definition.DefinitionId : string.Empty;
        public int Quality => Mathf.Clamp(quality, 0, 100);
        public Vector2Int GridSize => Definition ? Definition.GridSize :
            new Vector2Int(Mathf.Max(1, cols), Mathf.Max(1, rows));
        public bool CanTrade => !tradeRestricted && (!Definition || Definition.CanTrade);

        // Inventory will own placement and ownership. Moving or gifting an existing item reuses its ID.
        internal void Initialize(int initialQuality)
        {
            instanceId = Guid.NewGuid().ToString("N");
            quality = Mathf.Clamp(initialQuality, 0, 100);
        }

        public Vector2Int GetOccupiedSize(int quarterTurns)
        {
            var size = GridSize;
            return (quarterTurns & 1) == 0 ? size : new Vector2Int(size.y, size.x);
        }
    }
}
