using UnityEngine;
using UnityEngine.Tilemaps;

namespace WyrmTavern.FerryLanding
{
    [DisallowMultipleComponent]
    public sealed class HallBackDoor : MonoBehaviour
    {
        [SerializeField] private bool unlocked;
        [SerializeField] private Tilemap tilemap;
        [SerializeField] private Vector3Int doorCell;
        [SerializeField] private TileBase lockedTile;
        [SerializeField] private TileBase unlockedTile;

        public bool IsUnlocked => unlocked;

        public void Configure(Tilemap map, Vector3Int cell, TileBase locked, TileBase available)
        {
            tilemap = map;
            doorCell = cell;
            lockedTile = locked;
            unlockedTile = available;
        }

        private void Awake() => SetUnlocked(unlocked);

        public void SetUnlocked(bool value)
        {
            unlocked = value;
            HallDoorArt.SetTile(tilemap, doorCell, unlocked ? unlockedTile : lockedTile);
        }
    }
}
