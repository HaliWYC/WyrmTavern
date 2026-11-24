using System;
using UnityEngine;

namespace WyrmTavern.Items
{
    [Flags]
    public enum PlacementSurface
    {
        Wall = 1 << 0,
        Table = 1 << 1,
        Floor = 1 << 2,
        HangingRail = 1 << 3
    }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Items/Miscellaneous/Decoration")]
    public sealed class DecorationDefinitionDataSO : ItemDefinitionDataSO
    {
        [SerializeField] private PlacementSurface placementSurfaces = PlacementSurface.Table;

        public PlacementSurface PlacementSurfaces => placementSurfaces;
        public override ItemBranch Branch => ItemBranch.Decoration;

        // Furnishing will persist the actual placement by InstanceId and use GridSize on the chosen surface.
    }
}
