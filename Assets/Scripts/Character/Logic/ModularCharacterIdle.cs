using UnityEngine;
using UnityEngine.Rendering;
using WyrmTavern.Characters;

namespace WyrmTavern.Character.Appearance
{
    [DisallowMultipleComponent, RequireComponent(typeof(SortingGroup))]
    public sealed class ModularCharacterIdle : MonoBehaviour
    {
        private const float IdleCycleSeconds = 2.8f;
        private const float WalkCycleSeconds = .58f;
        private const float LegacyWalkCycleSeconds = .65f;
        private const float LegacyWalkSpeed = 2.4f;
        // Old wardrobes without a running sheet retain their existing accelerated walk.
        private const float FastWalkMultiplier = 2.0869565f;
        [SerializeField] private CharacterIdleFacing facing;
        [SerializeField] private CharacterAppearanceDataSO startingAppearance;
        private CharacterAppearance previewAppearance;
        private CharacterAppearance boundAppearance;
        private CharacterAppearance observedAppearance;
        private SpriteRenderer[] layers;
        private int currentFrame = -1;
        private float motionStart;
        private bool distanceDriven;
        private float stridePhase;
        private bool guardReleased;
        private bool hasRunCycle;
        private float walkSeconds = WalkCycleSeconds;
        private float runSeconds;
        private const int GuardHoldFrame = 3;

        public CharacterIdleFacing Facing => facing;
        public CharacterLocomotion Motion { get; private set; }
        public CharacterLocomotion VisibleMotion => Motion;
        public CharacterIdleFacing VisibleFacing => facing;
        public void FaceDirection(CharacterIdleFacing direction)
        {
            if (facing == direction) return;
            facing = direction;
            if (layers != null) Draw(CurrentMotionFrame());
        }

        // Previews without a movement controller cycle on time.
        public void SetMoving(bool moving)
        {
            if (Motion <= CharacterLocomotion.Run)
                SetMovementState(moving ? CharacterLocomotion.Walk : CharacterLocomotion.Idle, false);
        }

        public bool TryPlayAction(CharacterLocomotion action)
        {
            if (action < CharacterLocomotion.Strike || action > CharacterLocomotion.Guard || !Appearance.HasWholeMotion(action) ||
                Appearance.BodySheet(action).Duration <= 0f) return false;
            guardReleased = false;
            SetMovementState(action, false);
            motionStart = Time.time;
            if (layers != null) Draw(0);
            return true;
        }

        public void ReleaseGuard()
        {
            if (Motion != CharacterLocomotion.Guard || guardReleased) return;
            float heldAt = Appearance.BodySheet(Motion).EndOfFrame(GuardHoldFrame);
            motionStart = Mathf.Max(motionStart, Time.time - heldAt);
            guardReleased = true;
        }

        public void ReturnToIdle() => SetMovementState(CharacterLocomotion.Idle, false);

        private float WorldWalkStride => Appearance.SideWalkStridePixels *
            Mathf.Abs(transform.lossyScale.x) / CharacterIdlePartDataSO.PixelsPerUnit;
        private float WorldRunStride => Appearance.RunStridePixels *
            Mathf.Abs(transform.lossyScale.x) / CharacterIdlePartDataSO.PixelsPerUnit;

        public float GetWalkSpeed(float fallback = LegacyWalkSpeed)
        {
            float stride = WorldWalkStride;
            return Appearance.HasFourDirectionWalk && stride > 0f ? stride / walkSeconds : fallback;
        }

        public float GetMoveSpeed(bool running, float fallback = LegacyWalkSpeed)
        {
            if (running && hasRunCycle) return WorldRunStride / runSeconds;
            return GetWalkSpeed(fallback) * (running ? FastWalkMultiplier : 1f);
        }

        public void AdvanceWalk(float travelledUnits) => AdvanceWalk(Vector2.zero, travelledUnits);

        public void AdvanceWalk(Vector2 worldDelta, float groundDistance) => AdvanceMove(worldDelta, groundDistance, false);

        public void AdvanceMove(Vector2 worldDelta, float groundDistance, bool running, float fallbackWalkSpeed = LegacyWalkSpeed)
        {
            if (Motion > CharacterLocomotion.Run) return;
            if (groundDistance <= .0001f)
            {
                SetMoving(false);
                return;
            }
            float stride = WorldWalkStride;
            // Six-pose legacy sheets have no measured stride. Reconstruct theirs from their normal walking cadence.
            if (stride <= 0f || (!Appearance.HasFourDirectionWalk &&
                Appearance.FrameCount(facing, true) != CharacterIdlePartDataSO.WalkFrames))
                stride = fallbackWalkSpeed * LegacyWalkCycleSeconds;
            var motion = running && hasRunCycle ? CharacterLocomotion.Run : CharacterLocomotion.Walk;
            if (motion == CharacterLocomotion.Run)
                stride = WorldRunStride;
            SetMovementState(motion, stride > 0f);
            // Sprite poses follow distance. The transform follows the actual feet every render frame.
            if (distanceDriven) stridePhase = Mathf.Repeat(stridePhase + groundDistance / stride, 1f);
        }

        private void SetMovementState(CharacterLocomotion motion, bool useDistance)
        {
            if (Motion == motion && distanceDriven == useDistance) return;
            var previous = Motion;
            if (!distanceDriven || !useDistance) stridePhase = 0f;
            else if (previous != motion)
            {
                float? oldContact = Appearance.BodySheet(previous)?.NearFootContactPhase;
                float? newContact = Appearance.BodySheet(motion)?.NearFootContactPhase;
                if (oldContact.HasValue && newContact.HasValue)
                    stridePhase = Mathf.Repeat(stridePhase + newContact.Value - oldContact.Value, 1f);
            }
            Motion = motion;
            distanceDriven = useDistance;
            motionStart = Time.time;
            if (layers != null) Draw(CurrentMotionFrame());
        }

        // Standalone previews get their own editable copy. All views of a real character
        // observe the one appearance owned by CharacterDetails.
        private CharacterAppearance Appearance => boundAppearance ?? (previewAppearance ??=
            startingAppearance ? startingAppearance.CreateAppearance() : new CharacterAppearance());

        public void Bind(CharacterDetails character) => BindAppearance(character?.Appearance);

        public void BindAppearance(CharacterAppearance appearance)
        {
            boundAppearance = appearance;
            if (isActiveAndEnabled) Observe(Appearance);
            Refresh();
        }

        public CharacterIdlePartDataSO GetPart(CharacterLookPart part) => Appearance.GetPart(part);
        public void SetPart(CharacterLookPart part, CharacterIdlePartDataSO value) => Appearance.SetPart(part, value);

        private void Awake()
        {
            layers = new SpriteRenderer[(int)CharacterLookPart.Hair + 1];
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = new GameObject(((CharacterLookPart)i).ToString(), typeof(SpriteRenderer));
                layer.transform.SetParent(transform, false);
                layers[i] = layer.GetComponent<SpriteRenderer>();
                layers[i].sortingOrder = i;
            }
        }

        private void OnEnable()
        {
            Observe(Appearance);
            Refresh();
        }

        private void OnDisable()
        {
            Observe(null);
        }

        private void Observe(CharacterAppearance appearance)
        {
            if (observedAppearance == appearance) return;
            if (observedAppearance != null) observedAppearance.Changed -= Refresh;
            observedAppearance = appearance;
            if (observedAppearance != null) observedAppearance.Changed += Refresh;
        }
        private void OnValidate() => currentFrame = -1;

        private int CurrentMotionFrame()
        {
            int count = Appearance.FrameCount(facing, Motion);
            if (count <= 0) return 0;
            var clip = Appearance.BodySheet(Motion);
            if (distanceDriven)
            {
                if (clip != null && clip.Duration > 0f) return clip.FrameAt(stridePhase * clip.Duration);
                float pose = stridePhase * count;
                return Motion == CharacterLocomotion.Run || Appearance.HasFourDirectionWalk
                    ? Mathf.FloorToInt(pose + .5f) % count : Mathf.FloorToInt(pose);
            }
            float elapsed = Time.time - motionStart;
            if (clip != null && clip.Duration > 0f)
            {
                if (Motion <= CharacterLocomotion.Run) return clip.FrameAt(Mathf.Repeat(elapsed, clip.Duration));
                int pose = clip.FrameAt(elapsed);
                return Motion == CharacterLocomotion.Guard && !guardReleased ? Mathf.Min(pose, GuardHoldFrame) : pose;
            }
            float cycle = Motion == CharacterLocomotion.Idle ? IdleCycleSeconds :
                (Appearance.HasFourDirectionWalk ? WalkCycleSeconds : LegacyWalkCycleSeconds);
            return Mathf.FloorToInt(Mathf.Repeat(elapsed, cycle) * count / cycle);
        }

        private void LateUpdate()
        {
            if (Motion > CharacterLocomotion.Run && Motion != CharacterLocomotion.Down &&
                (Motion != CharacterLocomotion.Guard || guardReleased) && Time.time - motionStart >= Appearance.BodySheet(Motion).Duration)
                ReturnToIdle();
            int frame = CurrentMotionFrame();
            if (frame != currentFrame) Draw(frame);
        }

        private void Refresh()
        {
            walkSeconds = Appearance.BodySheet(CharacterLocomotion.Walk)?.Duration ?? 0f;
            if (walkSeconds <= 0f) walkSeconds = WalkCycleSeconds;
            runSeconds = Appearance.BodySheet(CharacterLocomotion.Run)?.Duration ?? 0f;
            hasRunCycle = runSeconds > 0f && Appearance.RunStridePixels > 0f && Appearance.HasWholeMotion(CharacterLocomotion.Run);
            if (Motion == CharacterLocomotion.Run && !hasRunCycle)
                SetMovementState(CharacterLocomotion.Walk, distanceDriven);
            if (Motion > CharacterLocomotion.Run && !Appearance.HasWholeMotion(Motion)) ReturnToIdle();
            if (layers != null) Draw(CurrentMotionFrame());
        }

        private void PositionLayer(int index, CharacterIdlePartDataSO part, int frame)
        {
            if (!part) return;
            Transform layer = layers[index].transform;
            layer.localScale = Vector3.one * part.ArtworkScale;
            Vector2 offset = Appearance.OffsetFor((CharacterLookPart)index, VisibleFacing, frame, VisibleMotion) - part.FootFor(VisibleMotion);
            layer.localPosition = offset * (part.ArtworkScale / CharacterIdlePartDataSO.PixelsPerUnit);
        }

        private void Draw(int frame)
        {
            currentFrame = frame;
            for (int i = 0; i < layers.Length; i++)
            {
                var slot = (CharacterLookPart)i;
                var part = Appearance.GetRenderPart(slot);
                layers[i].sprite = Appearance.Frame(slot, VisibleFacing, frame, VisibleMotion);
                PositionLayer(i, part, frame);
            }
        }
    }
}
