using UnityEngine;

namespace WyrmTavern.Character.Appearance
{
    public enum CharacterIdleFacing { Down, Left, Up, Right }
    public enum CharacterLocomotion { Idle, Walk, Run, Strike, Hit, Down, Dodge, Jump, Guard }

    [CreateAssetMenu(menuName = "Wyrm Tavern/Characters/Four Direction Idle Part")]
    public sealed class CharacterIdlePartDataSO : ScriptableObject
    {
        public const int Frames = 6;
        public const int WalkFrames = 8;
        private const int Directions = 4;
        private const int Columns = 8;
        private const int LegacyRows = 6;
        private const int ExtendedRows = 7;
        // The front drawing is 500 pixels from head to sole. Retain the established 88 map-pixel height.
        public const float PixelsPerUnit = 500f * 64f / 88f;
        [SerializeField] private Texture2D sheet;
        [SerializeField, Range(LegacyRows, ExtendedRows)] private int atlasRows = LegacyRows;
        [Tooltip("The four remaining cells in row seven hold the last two front and back walk frames.")]
        [SerializeField] private bool allDirectionsWalkEight;
        [Tooltip("Left locomotion frames are full reflections of the same right-facing frame.")]
        [SerializeField] private bool mirrorSideGaitsInPhase;
        public bool MirrorSideGaitsInPhase => mirrorSideGaitsInPhase;
        [Tooltip("Size of one source texel in the character artwork's reference pixels.")]
        [SerializeField, Min(.01f)] private float artworkScale = 1f;
        public float ArtworkScale => artworkScale > 0f ? artworkScale : 1f;
        [Tooltip("Body only. Number of texture texels per painted pixel when aligning removable facial features.")]
        [SerializeField, Min(1)] private int artworkPixelSize = 1;
        [Tooltip("Body this outfit was fitted to, or the head used when drawing this facial feature.")]
        [SerializeField] private CharacterIdlePartDataSO fittedBody;
        public CharacterIdlePartDataSO FittedBody => fittedBody;
        [Tooltip("Body only. Eye positions in the front, right and back native drawings (origin at top left).")]
        [SerializeField] private Vector2Int[] eyeAnchors;
        [Tooltip("Body only. Chin positions in the same three drawings.")]
        [SerializeField] private Vector2Int[] chinAnchors;
        [SerializeField] private Rect fullPortraitBounds = new(-160, -8, 320, 550);
        public Rect FullPortraitBounds => fullPortraitBounds;
        [Tooltip("Body only. Head portrait crop in reference pixels relative to the foot pivot.")]
        [SerializeField] private Rect headPortraitBounds = new(-80, 365, 160, 170);
        public Rect HeadPortraitBounds => headPortraitBounds;
        [Tooltip("Body only. Ground distance of one full two-step cycle measured in the original side view.")]
        [SerializeField, Min(0f)] private float sideWalkStridePixels;
        [Tooltip("Foot position measured from the bottom left of a cropped frame, in original artwork pixels.")]
        [SerializeField] private Vector2Int footInCell;
        [SerializeField] private CharacterMotionSheet[] motionSheets;
        [SerializeField, Min(0f)] private float runStridePixels;
        public float RunStridePixels => runStridePixels > 0f && !float.IsInfinity(runStridePixels) ? runStridePixels : 0f;
        public Vector2 FootInCell => footInCell;
        public bool HasFourDirectionWalk => SheetFor(CharacterLocomotion.Walk) != null ||
            (allDirectionsWalkEight && atlasRows == ExtendedRows);
        public float SideWalkStridePixels => sideWalkStridePixels > 0f && !float.IsInfinity(sideWalkStridePixels)
            ? sideWalkStridePixels : 0f;
        private readonly Sprite[] sprites = new Sprite[Columns * ExtendedRows];
        private Texture2D cachedSheet;
        private int cachedRows;

        public CharacterMotionSheet SheetFor(CharacterLocomotion motion)
        {
            if (motionSheets != null)
                foreach (var clip in motionSheets)
                    if (clip != null && clip.Motion == motion && clip.IsValid) return clip;
            return null;
        }

        public Vector2 FootFor(CharacterLocomotion motion) => SheetFor(motion)?.Foot ?? FootInCell;

        internal Vector2 AlignFeatureOffset(Vector2 offset)
        {
            if (artworkPixelSize <= 1) return offset;
            return new Vector2(Mathf.Round(offset.x / artworkPixelSize),
                               Mathf.Round(offset.y / artworkPixelSize)) * artworkPixelSize;
        }

        internal Vector2 FeatureAnchor(CharacterLookPart slot, CharacterIdleFacing facing)
        {
            var anchors = slot == CharacterLookPart.Beard ? chinAnchors : eyeAnchors;
            if (anchors == null || anchors.Length != 3) return Vector2.zero;
            var anchor = anchors[facing == CharacterIdleFacing.Down ? 0 : facing == CharacterIdleFacing.Up ? 2 : 1];
            return new Vector2(facing == CharacterIdleFacing.Left ? -anchor.x : anchor.x, anchor.y);
        }

        public int FrameCount(CharacterIdleFacing facing, bool walking)
        {
            var motion = walking ? CharacterLocomotion.Walk : CharacterLocomotion.Idle;
            var clip = SheetFor(motion);
            if (clip != null) return clip.Count;
            bool side = facing == CharacterIdleFacing.Left || facing == CharacterIdleFacing.Right;
            return walking && atlasRows == ExtendedRows && (side || allDirectionsWalkEight) ? WalkFrames : Frames;
        }

        // Earlier sheets end at 48 or 52 cells. The extension pairs are left, right, front, back.
        public Sprite Frame(CharacterIdleFacing facing, int frame, bool walking = false)
        {
            var motion = walking ? CharacterLocomotion.Walk : CharacterLocomotion.Idle;
            var clip = SheetFor(motion);
            if (clip != null) return clip.Frame(facing, frame);
            int direction = (int)facing;
            if (direction < 0 || direction >= Directions || frame < 0 || frame >= FrameCount(facing, walking) ||
                !sheet || (atlasRows != LegacyRows && atlasRows != ExtendedRows) ||
                sheet.width % Columns != 0 || sheet.height % atlasRows != 0) return null;
            if (cachedSheet != sheet || cachedRows != atlasRows)
            {
                ClearSprites(sprites);
                cachedSheet = sheet;
                cachedRows = atlasRows;
            }
            int index = frame < Frames
                ? (walking ? Frames * Directions : 0) + direction * Frames + frame
                : Columns * LegacyRows + ExtraWalkPair(facing) * (WalkFrames - Frames) + frame - Frames;
            if (!sprites[index]) sprites[index] = CreateFrame(sheet, Columns, atlasRows, index,
                $"{name}-{facing}-{(walking ? "Walk" : "Idle")}-{frame}");
            return sprites[index];
        }

        internal static Sprite CreateFrame(Texture2D texture, int columns, int rows, int index, string frameName)
        {
            int width = texture.width / columns;
            int height = texture.height / rows;
            var rect = new Rect(index % columns * width, (rows - 1 - index / columns) * height, width, height);
            // The renderer places the independently cropped layers by their common foot anchor.
            var sprite = Sprite.Create(texture, rect, Vector2.zero, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = frameName;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private void OnDisable()
        {
            ClearSprites(sprites);
            if (motionSheets != null)
                foreach (var clip in motionSheets) clip?.Release();
            cachedSheet = null;
        }

        private static int ExtraWalkPair(CharacterIdleFacing facing) => facing switch
        {
            CharacterIdleFacing.Left => 0,
            CharacterIdleFacing.Right => 1,
            CharacterIdleFacing.Down => 2,
            _ => 3
        };

        internal static void ClearSprites(Sprite[] sprites)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                if (!sprites[i]) continue;
                if (Application.isPlaying) Destroy(sprites[i]);
                else DestroyImmediate(sprites[i]);
                sprites[i] = null;
            }
        }
    }
}
