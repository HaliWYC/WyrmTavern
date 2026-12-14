using System;
using UnityEngine;

namespace WyrmTavern.Character.Appearance
{
    [Serializable]
    public sealed class CharacterMotionSheet
    {
        [SerializeField] private CharacterLocomotion motion;
        [SerializeField] private Texture2D texture;
        [SerializeField, Min(1)] private int framesPerFacing;
        [SerializeField, Min(1)] private int columns;
        [SerializeField] private Vector2Int footInCell;
        // The body supplies the shared clock for every equipped layer.
        [SerializeField] private float[] frameSeconds = Array.Empty<float>();
        // One-based first contact of the camera-side foot. Older sheets leave this at zero.
        [SerializeField, Min(0)] private int nearFootContactPose;
        // Only poses with rotated heads need these per-direction 2x2 image-space transforms.
        [SerializeField] private Vector4[] headBasis;
        private Sprite[] sprites;
        private Texture2D cachedTexture;
        private int cachedColumns;
        private int cachedFrames;

        public CharacterLocomotion Motion => motion;
        public int Count => framesPerFacing;
        public Vector2 Foot => footInCell;
        internal float? NearFootContactPhase
        {
            get
            {
                if (nearFootContactPose <= 0 || nearFootContactPose > Count) return null;
                float duration = Duration;
                if (duration <= 0f) return null;
                return EndOfFrame(nearFootContactPose - 2) / duration;
            }
        }
        internal Vector2 TransformHeadOffset(CharacterIdleFacing facing, int frame, Vector2 offset)
        {
            int index = (int)facing * Count + frame;
            if (headBasis == null || headBasis.Length != 4 * Count || (uint)index >= headBasis.Length)
                return offset;
            Vector4 m = headBasis[index];
            return new Vector2(m.x * offset.x + m.y * offset.y, m.z * offset.x + m.w * offset.y);
        }
        private int Rows => (4 * framesPerFacing + columns - 1) / columns;
        public bool IsValid => texture && columns > 0 && framesPerFacing > 0 &&
            texture.width % columns == 0 && texture.height % Rows == 0;

        public float Duration
        {
            get
            {
                if (frameSeconds == null || frameSeconds.Length != Count) return 0f;
                float total = 0f;
                foreach (float seconds in frameSeconds)
                {
                    if (!(seconds > 0f) || float.IsInfinity(seconds)) return 0f;
                    total += seconds;
                }
                return total;
            }
        }

        public int FrameAt(float elapsed)
        {
            if (frameSeconds == null || frameSeconds.Length != Count) return 0;
            for (int i = 0; i < Count - 1; i++)
            {
                elapsed -= frameSeconds[i];
                if (elapsed < 0f) return i;
            }
            return Count - 1;
        }

        public float EndOfFrame(int frame)
        {
            float end = 0f;
            for (int i = 0; i <= frame && i < frameSeconds.Length; i++) end += frameSeconds[i];
            return end;
        }

        public Sprite Frame(CharacterIdleFacing facing, int frame)
        {
            if ((uint)facing >= 4 || (uint)frame >= Count || !IsValid) return null;
            if (sprites == null || cachedTexture != texture || cachedColumns != columns || cachedFrames != Count)
            {
                Release();
                sprites = new Sprite[4 * Count];
                cachedTexture = texture;
                cachedColumns = columns;
                cachedFrames = Count;
            }
            int index = (int)facing * Count + frame;
            if (!sprites[index])
                sprites[index] = CharacterIdlePartDataSO.CreateFrame(texture, columns, Rows, index,
                    $"{texture.name}-{facing}-{motion}-{frame}");
            return sprites[index];
        }

        internal void Release()
        {
            if (sprites != null) CharacterIdlePartDataSO.ClearSprites(sprites);
            sprites = null;
            cachedTexture = null;
        }
    }
}
