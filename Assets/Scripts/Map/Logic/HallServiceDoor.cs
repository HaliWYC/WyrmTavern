using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;
using WyrmTavern.Player;
using WyrmTavern.Transition;

namespace WyrmTavern.FerryLanding
{
    [DisallowMultipleComponent]
    public sealed class HallServiceDoor : MonoBehaviour
    {
        [FormerlySerializedAs("open")]
        [SerializeField] private bool initiallyOpen;
        [Min(0.1f)]
        [SerializeField] private float autoCloseDelaySeconds = 5f;
        [SerializeField] private Tilemap tilemap;
        [SerializeField] private Vector3Int doorCell;
        [SerializeField] private TileBase closedTile;
        [SerializeField] private TileBase openTile;
        [SerializeField] private TilemapRenderer leafSign;
        [SerializeField] private PlayerMovement player;
        [SerializeField] private Camera hallCamera;
        [SerializeField] private Rect clickBounds;
        [SerializeField] private Rect approachBounds;
        [SerializeField] private Rect entryBounds;
        [SerializeField] private Rect passageBounds;
        [SerializeField] private Vector2 returnPoint;
        [Tooltip("接入独立房间后，跨过门槛会由这个入口请求切换场景。未指定时使用临时进出。")]
        [SerializeField] private ScenePortal destinationPortal;

        private bool isOpen;
        private bool wasApproaching;
        private bool wasAtThreshold;
        private double closeAt;

        public bool IsOpen => Application.isPlaying ? isOpen : initiallyOpen;
        public Rect PassageBounds => passageBounds;

        public void Configure(Tilemap map, Vector3Int cell, TileBase closed, TileBase opened, bool initiallyOpen)
        {
            tilemap = map;
            doorCell = cell;
            closedTile = closed;
            openTile = opened;
            SetOpen(initiallyOpen);
        }

        public void ConfigureInteraction(PlayerMovement owner, Camera camera, Rect clickArea, Rect approachArea,
            Rect entryArea, Rect passageArea, Vector2 outsidePoint)
        {
            player = owner;
            hallCamera = camera;
            clickBounds = clickArea;
            approachBounds = approachArea;
            entryBounds = entryArea;
            passageBounds = passageArea;
            returnPoint = outsidePoint;
        }

        private void Awake()
        {
            wasApproaching = false;
            wasAtThreshold = false;
            SetOpen(initiallyOpen);
        }

        private void LateUpdate()
        {
            if (player && !player.BlocksHallInput) UpdateInteraction();

            if (isOpen && Time.timeAsDouble >= closeAt && !IsThresholdOccupied())
                SetOpen(false);
        }

        private void UpdateInteraction()
        {
            Vector2 feet = player.Feet;
            bool approaching = approachBounds.Contains(feet);
            bool approached = approaching && !wasApproaching;
            wasApproaching = approaching;

            bool atThreshold = entryBounds.Contains(feet);
            bool entered = atThreshold && !wasAtThreshold;
            wasAtThreshold = atThreshold;

            if (IsClicked())
            {
                if (!isOpen || !IsThresholdOccupied()) SetOpen(!isOpen);
            }
            else if (!isOpen && approached)
            {
                SetOpen(true);
            }

            if (!isOpen || !entered) return;

            RestartCloseTimer();
            if (destinationPortal)
                destinationPortal.Enter();
            else
                player.EnterRoomPlaceholder(returnPoint);
        }

        private bool IsThresholdOccupied() =>
            player && !player.IsInside && player.OverlapsFeet(entryBounds);

        private bool IsClicked()
        {
            var pointer = Pointer.current;
            if (!hallCamera || pointer == null || !pointer.press.wasPressedThisFrame) return false;

            Vector2 point = pointer.position.ReadValue();
            return point.y < Screen.height - GameManager.StatusBarHeight && hallCamera.pixelRect.Contains(point)
                && clickBounds.Contains((Vector2)hallCamera.ScreenToWorldPoint(point));
        }

        public void AttachLeafSign(TilemapRenderer sign)
        {
            leafSign = sign;
            leafSign.enabled = !IsOpen;
        }

        public void SetOpen(bool value)
        {
            if (!Application.isPlaying)
                initiallyOpen = value;

            isOpen = value;
            if (Application.isPlaying && value) RestartCloseTimer();
            HallDoorArt.SetTile(tilemap, doorCell, value ? openTile : closedTile);
            if (leafSign) leafSign.enabled = !value;
        }

        private void RestartCloseTimer() =>
            closeAt = Time.timeAsDouble + Mathf.Max(0.1f, autoCloseDelaySeconds);
    }

    internal static class HallDoorArt
    {
        public static void SetTile(Tilemap map, Vector3Int cell, TileBase tile)
        {
            if (!map || !tile || map.GetTile(cell) == tile) return;
            // Both states share the original pixel offset inside the Tilemap cell.
            var offset = map.GetTransformMatrix(cell);
            map.SetTile(cell, tile);
            map.SetTransformMatrix(cell, offset);
        }
    }
}
