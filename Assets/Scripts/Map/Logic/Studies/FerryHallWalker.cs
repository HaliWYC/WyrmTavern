using UnityEngine;
using UnityEngine.InputSystem;

namespace WyrmTavern.FerryLanding
{
    public sealed class FerryHallWalker : MonoBehaviour
    {
        // World distances are measured on the floor. The art projects depth to 40 px/m and width to 64 px/m.
        public const float DepthScale = 40f / 64f;
        public const float BodyRadius = 0.275f;
        public const float WalkingSpeed = 1.4f;

        [SerializeField] private Camera hallCamera;
        [SerializeField] private SpriteRenderer actor;
        [SerializeField] private Sprite[] directionsAndSteps;
        [SerializeField] private FerryHallService service;
        [SerializeField] private BoxCollider2D tradeCounter;

        private readonly Vector2 entrance = new Vector2(6f, 0f);
        private Vector2 floorPosition;
        private int direction;
        private float stepDistance;
        private Font helpFont;

        private void Start()
        {
            helpFont = Font.CreateDynamicFontFromOSFont(new[] {"PingFang SC", "Microsoft YaHei", "Noto Sans CJK SC", "Arial Unicode MS"}, 16);
            ReturnToEntrance();
        }

        private void OnDestroy()
        {
            if (helpFont != null) Destroy(helpFont);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                ReturnToEntrance();
                return;
            }
            if (service != null)
            {
                if (keyboard != null && keyboard.eKey.wasPressedThisFrame) service.ToggleStairGuest();
                service.Advance(Time.deltaTime, floorPosition);
            }
            if (keyboard == null) return;

            float x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                      - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            float z = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                      - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);

            Vector2 heading = new Vector2(x, z).normalized;
            Vector2 before = floorPosition;
            // Keep collision checks shorter than the narrowest bench even during a slow frame.
            float remaining = Mathf.Min(Time.deltaTime, 0.25f) * WalkingSpeed;
            while (heading != Vector2.zero && remaining > 0f)
            {
                float stride = Mathf.Min(remaining, .09f);
                TryMove(new Vector2(heading.x * stride, 0f));
                TryMove(new Vector2(0f, heading.y * stride));
                remaining -= stride;
            }

            if (heading != Vector2.zero)
                direction = Mathf.Abs(x) > Mathf.Abs(z) ? (x > 0f ? 1 : 3) : (z > 0f ? 0 : 2);

            float distance = Vector2.Distance(floorPosition, before);
            stepDistance += distance;
            int frame = distance > .0001f ? 1 + Mathf.FloorToInt(stepDistance / .25f) % 2 : 0;
            UpdateAppearance(frame);
        }

        private static Vector2 Project(Vector2 floor) => new Vector2(floor.x, floor.y * DepthScale);

        private float WalkingRadius => service != null ? FerryHallService.TrayRadius : BodyRadius;

        private bool IsAtCounter()
        {
            if (tradeCounter == null) return false;
            Bounds counter = tradeCounter.bounds;
            float distanceToFront = counter.min.y / DepthScale - floorPosition.y;
            return floorPosition.x >= counter.min.x && floorPosition.x <= counter.max.x
                && distanceToFront >= 0f && distanceToFront <= WalkingRadius + .12f;
        }

        private void TryMove(Vector2 delta)
        {
            if (delta == Vector2.zero) return;
            Vector2 next = floorPosition + delta;
            float radius = WalkingRadius;
            if (next.y < radius && (next.x < 5f + radius || next.x > 7f - radius))
                return;
            if (next.x < radius || next.x > 12f - radius || next.y < 0 || next.y > 17.94f - radius)
                return;
            if (service != null && !service.CanEnter(next)) return;

            // Colliders live underneath the art, at floor level. The oval footprint is projected into screen space.
            // Closest-point distance is measured back in floor metres, so skimmed corners stay passable.
            Vector2 center = Project(next);
            Vector2 searchSize = new Vector2(2 * radius, 2 * radius * DepthScale);
            int count = Physics2D.OverlapBox(center, searchSize, 0f, ContactFilter2D.noFilter, nearby);
            for (int i = 0; i < count; i++)
            {
                var obstacle = nearby[i];
                // The physics skin adds a centimetre to ClosestPoint on a box. For aligned
                // furniture use the measured rectangle, including on the narrow working aisle.
                Vector2 nearest = obstacle is BoxCollider2D box && box.edgeRadius == 0f && box.transform.eulerAngles.z == 0f
                    ? (Vector2)box.bounds.ClosestPoint(center)
                    : obstacle.ClosestPoint(center);
                Vector2 offset = nearest - center;
                offset.y /= DepthScale;
                if (offset.sqrMagnitude < radius * radius) return;
            }
            floorPosition = next;
        }

        private readonly Collider2D[] nearby = new Collider2D[12];

        private void ReturnToEntrance()
        {
            if (service != null) service.ResetSeats();
            floorPosition = service != null ? FerryHallService.StartPosition : entrance;
            direction = 0;
            stepDistance = 0;
            UpdateAppearance(0);
        }

        private void UpdateAppearance(int frame)
        {
            actor.transform.position = Project(floorPosition);
            actor.sortingOrder = -Mathf.RoundToInt(floorPosition.y * 100f) + 1;
            actor.sprite = directionsAndSteps[direction * 3 + frame];
            float halfHeight = hallCamera.orthographicSize;
            float halfWidth = halfHeight * hallCamera.aspect;
            float lookX = halfWidth < 6f ? Mathf.Clamp(floorPosition.x, halfWidth, 12f - halfWidth) : 6f;
            // Include the overhead timber frame when the camera reaches the back wall.
            float lookY = Mathf.Clamp(floorPosition.y * DepthScale + .95f, halfHeight - .48f, 17.94f * DepthScale + 1.60f - halfHeight);
            hallCamera.transform.position = new Vector3(lookX, lookY, -10f);
        }

        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 15 };
            if (helpFont != null) style.font = helpFont;
            string position = IsAtCounter() ? "已到吧台前" : $"距入口纵向 {floorPosition.y:0.0} 米";
            if (service == null)
            {
                GUI.Box(new Rect(12, 12, Mathf.Min(438, Screen.width - 24), 33), $"  {position}    ·    WASD / 方向键行走    ·    R 回到入口", style);
                return;
            }

            GUI.Box(new Rect(12, 12, Mathf.Min(330, Screen.width - 24), 30), $"  {position}    ·    {service.GuestStatus}", style);
            GUI.Box(new Rect(12, 42, Mathf.Min(330, Screen.width - 24), 28), "  WASD / 方向键走动    ·    E 切换起坐    ·    R 重试", style);
            var button = new GUIStyle(GUI.skin.button) { font = helpFont, fontSize = 15 };
            if (GUI.Button(new Rect(12, 74, 128, 32), service.ActionLabel, button)) service.ToggleStairGuest();
        }
    }
}
