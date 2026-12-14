using System;
using UnityEngine;

namespace WyrmTavern.Character.Appearance
{
    public enum CharacterLookPart { Body, Face, Outfit, Beard, Hair }

    [Serializable]
    public sealed class CharacterAppearance
    {
        [SerializeField] private CharacterIdlePartDataSO body;
        [SerializeField] private CharacterIdlePartDataSO face;
        [SerializeField] private CharacterIdlePartDataSO outfit;
        [SerializeField] private CharacterIdlePartDataSO beard;
        [SerializeField] private CharacterIdlePartDataSO hair;

        public event Action Changed;

        public float SideWalkStridePixels => body ? body.SideWalkStridePixels : 0f;
        public float RunStridePixels => body ? body.RunStridePixels : 0f;
        public bool HasFourDirectionWalk => body && body.HasFourDirectionWalk;
        public int FrameCount(CharacterIdleFacing facing, bool walking)
            => body ? body.FrameCount(facing, walking) : CharacterIdlePartDataSO.Frames;

        public CharacterMotionSheet BodySheet(CharacterLocomotion motion) => body ? body.SheetFor(motion) : null;

        public bool HasWholeMotion(CharacterLocomotion motion)
        {
            var display = GetRenderPart(CharacterLookPart.Body);
            if (BodySheet(motion) == null || !display || display.SheetFor(motion) == null) return false;
            return (!face || face.SheetFor(motion) != null) && (!outfit || outfit.SheetFor(motion) != null) &&
                (!beard || beard.SheetFor(motion) != null) && (!hair || hair.SheetFor(motion) != null);
        }

        public int FrameCount(CharacterIdleFacing facing, CharacterLocomotion motion) =>
            BodySheet(motion)?.Count ?? (motion <= CharacterLocomotion.Walk ? FrameCount(facing, motion == CharacterLocomotion.Walk) : 0);

        public Sprite Frame(CharacterLookPart slot, CharacterIdleFacing facing, int frame, bool walking)
            => Frame(slot, facing, frame, walking ? CharacterLocomotion.Walk : CharacterLocomotion.Idle);

        // Earlier wardrobes alternate the leading foot on turns. Same-frame mirrored bodies
        // keep the displayed pose in phase across all their equipped layers.
        public Sprite Frame(CharacterLookPart slot, CharacterIdleFacing facing, int frame, CharacterLocomotion motion)
        {
            var part = GetRenderPart(slot);
            int count = FrameCount(facing, motion);
            if (!part || frame < 0 || frame >= count) return null;
            bool walking = motion == CharacterLocomotion.Walk;
            if (facing == CharacterIdleFacing.Left && (!body || !body.MirrorSideGaitsInPhase) &&
                (motion == CharacterLocomotion.Run || (walking && HasFourDirectionWalk)))
                frame = (frame + count / 2) % count;
            var clip = part.SheetFor(motion);
            if (clip != null) return clip.Frame(facing, frame * clip.Count / count);
            return motion <= CharacterLocomotion.Walk
                ? part.Frame(facing, frame * part.FrameCount(facing, walking) / count, walking) : null;
        }

        public CharacterIdlePartDataSO GetPart(CharacterLookPart part) => part switch
        {
            CharacterLookPart.Body => body,
            CharacterLookPart.Face => face,
            CharacterLookPart.Outfit => outfit,
            CharacterLookPart.Beard => beard,
            CharacterLookPart.Hair => hair,
            _ => throw new ArgumentOutOfRangeException(nameof(part))
        };

        public CharacterIdlePartDataSO GetRenderPart(CharacterLookPart slot) =>
            slot == CharacterLookPart.Body && body && outfit && outfit.FittedBody ? outfit.FittedBody : GetPart(slot);

        // Fitted layers use anchors in native image coordinates, then render in Unity's Y-up coordinates.
        public Vector2 OffsetFor(CharacterLookPart slot, CharacterIdleFacing facing, int frame, CharacterLocomotion motion)
        {
            if (slot != CharacterLookPart.Face && slot != CharacterLookPart.Hair && slot != CharacterLookPart.Beard)
                return Vector2.zero;
            var part = GetPart(slot);
            var target = GetRenderPart(CharacterLookPart.Body);
            if (!part || !target || !part.FittedBody || target == part.FittedBody) return Vector2.zero;
            var sheet = BodySheet(motion);
            var delta = target.FeatureAnchor(slot, facing) - part.FittedBody.FeatureAnchor(slot, facing);
            delta = sheet?.TransformHeadOffset(facing, frame, delta) ?? delta;
            delta = target.AlignFeatureOffset(delta);
            return new Vector2(delta.x, -delta.y);
        }

        public void SetPart(CharacterLookPart part, CharacterIdlePartDataSO value)
        {
            if (GetPart(part) == value) return;
            switch (part)
            {
                case CharacterLookPart.Body: body = value; break;
                case CharacterLookPart.Face: face = value; break;
                case CharacterLookPart.Outfit: outfit = value; break;
                case CharacterLookPart.Beard: beard = value; break;
                case CharacterLookPart.Hair: hair = value; break;
            }
            Changed?.Invoke();
        }

        internal CharacterAppearance Copy() => new CharacterAppearance
        {
            body = body, face = face, outfit = outfit, beard = beard, hair = hair
        };
    }
}
