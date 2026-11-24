using UnityEngine;

namespace WyrmTavern.Items
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Miscellaneous/Storage Container")]
    public sealed class StorageContainerDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private Vector2Int capacityGridSize = Vector2Int.one;

        public Vector2Int CapacityGridSize => Vector2Int.Max(Vector2Int.one, capacityGridSize);
        public override ItemBranch Branch => ItemBranch.StorageContainer;

        // Inventory will track contents and positions by the container's InstanceId.
    }
}
