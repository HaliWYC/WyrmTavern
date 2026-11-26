using System;
using UnityEngine;
using UnityEngine.InputSystem;
using WyrmTavern.FerryLanding;
using WyrmTavern.Transition;

namespace WyrmTavern.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerMovement : MonoBehaviour
    {
        private enum Facing { North, East, South, West }

        private const float WalkingSpeed = 2.4f;
        private const float DepthScale = .7f;
        private const float FootRadiusX = 10f / 64f;
        private const float FootRadiusY = 6f / 64f;
        private const float CollisionStep = .08f;
        private const float StepFrameDistance = .17f;
        private static readonly int[] WalkFrames = { 1, 0, 2, 0 };

        [SerializeField] private SpriteRenderer actor;
        [SerializeField] private Sprite[] directionsAndSteps;
        [SerializeField] private EntranceTradeView tradeView;
        [SerializeField] private Rect walkableArea;
        [SerializeField] private Rect[] obstacles = Array.Empty<Rect>();
        [SerializeField] private HallServiceDoor[] serviceDoors = Array.Empty<HallServiceDoor>();
        [SerializeField] private float occlusionLineY;

        private Facing facing = Facing.South;
        private float stepDistance;
        private Vector2 returnPoint;

        public Vector2 Feet => transform.position;
        public bool IsInside { get; private set; }
        public bool BlocksHallInput => IsInside || GameManager.MenuBlocksLocationInput || SceneLoadManager.BlocksLocationInput ||
            (tradeView && tradeView.IsViewingTrade);

        public void Configure(SpriteRenderer renderer, Sprite[] frames, EntranceTradeView counter,
            Rect area, Rect[] blockedAreas, HallServiceDoor[] doors, float counterDepth)
        {
            actor = renderer;
            directionsAndSteps = frames;
            tradeView = counter;
            walkableArea = area;
            obstacles = blockedAreas;
            serviceDoors = doors;
            occlusionLineY = counterDepth;
            UpdateAppearance(0);
        }

        private void Awake() => RestoreAt(Feet);

        private void Update()
        {
            if (GameManager.MenuBlocksLocationInput || SceneLoadManager.BlocksLocationInput || (tradeView && tradeView.IsViewingTrade)) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (IsInside)
            {
                if (keyboard.rKey.wasPressedThisFrame) RestoreAt(returnPoint);
                return;
            }

            var heading = new Vector2(
                (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            if (heading == Vector2.zero)
            {
                stepDistance = 0f;
                UpdateAppearance(0);
                return;
            }

            facing = heading.y != 0 ? (heading.y > 0 ? Facing.North : Facing.South)
                                   : (heading.x > 0 ? Facing.East : Facing.West);

            Vector2 before = Feet;
            Vector2 direction = Vector2.Scale(heading.normalized, new Vector2(1f, DepthScale));
            float remaining = Mathf.Min(Time.deltaTime, .25f) * WalkingSpeed;
            while (remaining > 0f)
            {
                float stride = Mathf.Min(remaining, CollisionStep);
                TryStep(new Vector2(direction.x * stride, 0f));
                TryStep(new Vector2(0f, direction.y * stride));
                remaining -= stride;
            }

            Vector2 moved = Feet - before;
            float distance = new Vector2(moved.x, moved.y / DepthScale).magnitude;
            if (distance > .0001f)
            {
                stepDistance = Mathf.Repeat(stepDistance + distance, StepFrameDistance * WalkFrames.Length);
                UpdateAppearance(WalkFrames[Mathf.FloorToInt(stepDistance / StepFrameDistance) % WalkFrames.Length]);
            }
            else
            {
                stepDistance = 0f;
                UpdateAppearance(0);
            }
        }

        private void TryStep(Vector2 delta)
        {
            if (delta == Vector2.zero) return;
            Vector2 next = Feet + delta;
            if (!FitsIn(walkableArea, next) && !FitsInOpenDoor(next)) return;
            foreach (var obstacle in obstacles)
            {
                if (FeetOverlap(obstacle, next)) return;
            }

            transform.position = new Vector3(next.x, next.y, transform.position.z);
        }

        private bool FitsInOpenDoor(Vector2 point)
        {
            foreach (var door in serviceDoors)
                if (door && door.IsOpen && FitsIn(door.PassageBounds, point))
                    return true;
            return false;
        }

        public bool OverlapsFeet(Rect area) => FeetOverlap(area, Feet);

        private static bool FeetOverlap(Rect area, Vector2 point)
        {
            // Measure in the projected foot oval so near corners remain passable.
            float x = (Mathf.Clamp(point.x, area.xMin, area.xMax) - point.x) / FootRadiusX;
            float y = (Mathf.Clamp(point.y, area.yMin, area.yMax) - point.y) / FootRadiusY;
            return x * x + y * y < 1f;
        }

        private static bool FitsIn(Rect area, Vector2 point)
        {
            return point.x >= area.xMin + FootRadiusX && point.x <= area.xMax - FootRadiusX &&
                   point.y >= area.yMin + FootRadiusY && point.y <= area.yMax - FootRadiusY;
        }

        public void EnterRoomPlaceholder(Vector2 exitPoint)
        {
            returnPoint = exitPoint;
            IsInside = true;
            actor.enabled = false;
        }

        public void RestoreAt(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            IsInside = false;
            facing = Facing.South;
            stepDistance = 0f;
            actor.enabled = true;
            UpdateAppearance(0);
        }

        private void UpdateAppearance(int frame)
        {
            actor.sprite = directionsAndSteps[(int)facing * 3 + frame];
            // The visible countertop sits forward of its back edge on the floor.
            actor.sortingOrder = Feet.y > occlusionLineY ? -1 : 100;
        }
    }
}
