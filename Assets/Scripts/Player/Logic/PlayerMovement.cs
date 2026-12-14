using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using WyrmTavern.Character.Appearance;
using WyrmTavern.FerryLanding;
using WyrmTavern.Transition;

namespace WyrmTavern.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float depthScale = .7f;
        [SerializeField] private Vector2 footRadius = new Vector2(10f, 6f) / 64f;
        private const float CollisionStep = .08f;
        [SerializeField] private ModularCharacterIdle appearance;
        [SerializeField] private EntranceTradeView tradeView;
        [SerializeField] private Rect walkableArea;
        [SerializeField] private Rect[] obstacles = Array.Empty<Rect>();
        [SerializeField] private HallServiceDoor[] serviceDoors = Array.Empty<HallServiceDoor>();
        [SerializeField] private float occlusionLineY;

        private SortingGroup sortingGroup;
        private bool boundToPlayer;
        private Vector2 returnPoint;

        public Vector2 Feet => transform.position;
        // The visible pose is the sole source of facing, including when moving diagonally.
        public Vector2Int FacingDirection => appearance.Facing switch
        {
            CharacterIdleFacing.Left => Vector2Int.left,
            CharacterIdleFacing.Up => Vector2Int.up,
            CharacterIdleFacing.Right => Vector2Int.right,
            _ => Vector2Int.down
        };
        public bool IsInside { get; private set; }
        public bool BlocksHallInput => IsInside || GameManager.MenuBlocksLocationInput || SceneLoadManager.BlocksLocationInput ||
            (tradeView && tradeView.IsViewingTrade);

        public void Configure(ModularCharacterIdle characterView, EntranceTradeView counter,
            Rect area, Rect[] blockedAreas, HallServiceDoor[] doors, float counterDepth,
            float worldScale = 1f, float movementDepth = .7f)
        {
            appearance = characterView;
            tradeView = counter;
            walkableArea = area;
            obstacles = blockedAreas;
            serviceDoors = doors;
            occlusionLineY = counterDepth;
            footRadius = new Vector2(10f, 6f) * (worldScale / 64f);
            depthScale = movementDepth;
        }

        private void Awake()
        {
            sortingGroup = appearance.GetComponent<SortingGroup>();
            RestoreAt(Feet);
            BindPlayerWhenReady();
        }

        private void BindPlayerWhenReady()
        {
            // Opening the hall directly in the editor loads Persistent asynchronously.
            if (boundToPlayer || !GameManager.IsInitialized || GameManager.Instance.PlayerCharacter == null) return;
            appearance.Bind(GameManager.Instance.PlayerCharacter);
            boundToPlayer = true;
        }

        private void Update()
        {
            BindPlayerWhenReady();
            var keyboard = Keyboard.current;
            if (keyboard == null || GameManager.MenuBlocksLocationInput || SceneLoadManager.BlocksLocationInput ||
                (tradeView && tradeView.IsViewingTrade))
            {
                appearance.SetMoving(false);
                return;
            }

            if (IsInside)
            {
                if (keyboard.rKey.wasPressedThisFrame) RestoreAt(returnPoint);
                return;
            }

            var heading = new Vector2Int(
                (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            if (heading == Vector2Int.zero)
            {
                appearance.SetMoving(false);
                return;
            }

            bool running = keyboard.shiftKey.isPressed;
            Move(heading, Mathf.Min(Time.deltaTime, .25f) * appearance.GetMoveSpeed(running), running);
        }

        private void Move(Vector2Int heading, float remaining, bool running)
        {
            Vector2 before = Feet;
            Vector2 direction = ((Vector2)heading).normalized;
            Vector2 groundTravel = Vector2.zero;
            while (remaining > 0f)
            {
                float stride = Mathf.Min(remaining, CollisionStep);
                Vector2 step = direction * stride;
                if (TryStep(new Vector2(step.x, 0f))) groundTravel.x += step.x;
                if (TryStep(new Vector2(0f, step.y * depthScale))) groundTravel.y += step.y;
                remaining -= stride;
            }

            // Diagonals keep the current facing axis, but turn with the travel on that axis.
            // A wall may have allowed only one axis of the requested movement.
            if (groundTravel.x != 0f && (groundTravel.y == 0f || FacingDirection.x != 0))
                appearance.FaceDirection(groundTravel.x > 0f ? CharacterIdleFacing.Right : CharacterIdleFacing.Left);
            else if (groundTravel.y != 0f)
                appearance.FaceDirection(groundTravel.y > 0f ? CharacterIdleFacing.Up : CharacterIdleFacing.Down);
            appearance.AdvanceMove(Feet - before, groundTravel.magnitude, running);
            SortAtFeet();
        }

        private bool TryStep(Vector2 delta)
        {
            Vector2 next = Feet + delta;
            if (next == Feet) return false;
            if (!FitsIn(walkableArea, next) && !FitsInOpenDoor(next)) return false;
            foreach (var obstacle in obstacles)
            {
                if (FeetOverlap(obstacle, next)) return false;
            }

            transform.position = new Vector3(next.x, next.y, transform.position.z);
            return true;
        }

        private bool FitsInOpenDoor(Vector2 point)
        {
            foreach (var door in serviceDoors)
                if (door && door.IsOpen && FitsIn(door.PassageBounds, point))
                    return true;
            return false;
        }

        public bool OverlapsFeet(Rect area) => FeetOverlap(area, Feet);

        private bool FeetOverlap(Rect area, Vector2 point)
        {
            // Measure in the projected foot oval so near corners remain passable.
            float x = (Mathf.Clamp(point.x, area.xMin, area.xMax) - point.x) / footRadius.x;
            float y = (Mathf.Clamp(point.y, area.yMin, area.yMax) - point.y) / footRadius.y;
            return x * x + y * y < 1f;
        }

        private bool FitsIn(Rect area, Vector2 point)
        {
            return point.x >= area.xMin + footRadius.x && point.x <= area.xMax - footRadius.x &&
                   point.y >= area.yMin + footRadius.y && point.y <= area.yMax - footRadius.y;
        }

        public void EnterRoomPlaceholder(Vector2 exitPoint)
        {
            returnPoint = exitPoint;
            IsInside = true;
            appearance.SetMoving(false);
            appearance.gameObject.SetActive(false);
        }

        public void RestoreAt(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            IsInside = false;
            appearance.gameObject.SetActive(true);
            appearance.SetMoving(false);
            SortAtFeet();
        }

        // Move the whole paper doll behind or in front of the counter as one object.
        private void SortAtFeet() => sortingGroup.sortingOrder = Feet.y > occlusionLineY ? -1 : 100;
    }
}
