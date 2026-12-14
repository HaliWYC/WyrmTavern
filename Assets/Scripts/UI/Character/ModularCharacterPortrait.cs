using UnityEngine;
using UnityEngine.UI;
using WyrmTavern.Character.Appearance;
using WyrmTavern.Characters;

namespace WyrmTavern.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(RectMask2D))]
    public sealed class ModularCharacterPortrait : MonoBehaviour
    {
        // Portrait frames share the front idle's foot origin and native pixel scale.
        private static readonly Rect FullFigure = new(-160, -8, 320, 550);

        private readonly Image[] layers = new Image[(int)CharacterLookPart.Hair + 1];
        private CharacterAppearance appearance;
        private Image fallback;
        private RawImage guestFallback;
        private bool headOnly;
        private bool walking;
        private CharacterIdleFacing facing;
        private int frameIndex;

        internal bool ShowsFigure => layers[0] && layers[0].enabled;
        private Rect FigureBounds => appearance?.GetPart(CharacterLookPart.Body)?.FullPortraitBounds ?? FullFigure;
        internal float FullAspect => FigureBounds.width / FigureBounds.height;
        internal int WalkFrameAt(CharacterIdleFacing direction, float elapsed)
        {
            var clip = appearance?.BodySheet(CharacterLocomotion.Walk);
            if (clip != null && clip.Duration > 0f) return clip.FrameAt(Mathf.Repeat(elapsed, clip.Duration));
            const float legacyPeriod = CharacterIdlePartDataSO.Frames / 7f;
            int count = appearance?.FrameCount(direction, true) ?? CharacterIdlePartDataSO.Frames;
            return Mathf.FloorToInt(Mathf.Repeat(elapsed, legacyPeriod) * count / legacyPeriod);
        }

        internal static void Create(RectTransform parent, Rect bounds, CharacterDetails character, Sprite oldPortrait,
            bool headOnly = false)
        {
            var root = CharacterSheetView.RectAt("人物画像", parent, bounds);
            var view = Initialize(root, character);
            view.headOnly = headOnly;
            view.fallback = CharacterSheetView.AddImage(
                CharacterSheetView.RectAt("原立绘", root, new Rect()), oldPortrait, Color.white);
            view.fallback.preserveAspect = true;
            view.fallback.transform.SetAsFirstSibling();
            root.gameObject.SetActive(true);
        }

        internal static ModularCharacterPortrait CreateForGuest(RawImage guest, CharacterDetails character)
        {
            var root = CharacterSheetView.RectAt("来客形象", guest.rectTransform, new Rect());
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var view = Initialize(root, character);
            view.guestFallback = guest;
            root.gameObject.SetActive(true);
            return view;
        }

        private static ModularCharacterPortrait Initialize(RectTransform root, CharacterDetails character)
        {
            root.gameObject.SetActive(false);
            var view = root.gameObject.AddComponent<ModularCharacterPortrait>();
            for (int i = 0; i < view.layers.Length; i++)
            {
                var rect = CharacterSheetView.RectAt(((CharacterLookPart)i).ToString(), root, new Rect());
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                view.layers[i] = CharacterSheetView.AddImage(rect, null, Color.white);
            }
            view.appearance = character?.Appearance;
            return view;
        }

        internal void SetPose(CharacterIdleFacing direction, int frame, bool isWalking)
        {
            if (facing == direction && frameIndex == frame && walking == isWalking) return;
            facing = direction;
            frameIndex = frame;
            walking = isWalking;
            Refresh();
        }

        private void OnEnable()
        {
            if (appearance != null) appearance.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (appearance != null) appearance.Changed -= Refresh;
        }

        private void OnRectTransformDimensionsChange() => Refresh();

        private void Refresh()
        {
            if (!layers[layers.Length - 1] || (!fallback && !guestFallback)) return;
            var size = ((RectTransform)transform).rect.size;
            var body = appearance?.GetPart(CharacterLookPart.Body);
            bool hasFigure = body && body.Frame(facing, frameIndex, walking);
            if (guestFallback) guestFallback.enabled = !hasFigure;
            if (fallback)
            {
                fallback.enabled = !hasFigure && fallback.sprite;
                if (fallback.enabled) FitFallback(size);
            }

            Rect frame = headOnly && body ? body.HeadPortraitBounds : FigureBounds;
            float scale = Mathf.Min(size.x / frame.width, size.y / frame.height);
            Vector2 foot = size * .5f - frame.center * scale;
            for (int i = 0; i < layers.Length; i++)
            {
                var image = layers[i];
                var slot = (CharacterLookPart)i;
                var part = hasFigure ? appearance.GetRenderPart(slot) : null;
                var sprite = part ? appearance.Frame(slot, facing, frameIndex, walking) : null;
                image.sprite = sprite;
                image.enabled = sprite;
                if (!sprite) continue;
                // Different parts can have different sprite bounds, even when their feet line up.
                float layerScale = scale * part.ArtworkScale;
                image.rectTransform.sizeDelta = sprite.rect.size * layerScale;
                var motion = walking ? CharacterLocomotion.Walk : CharacterLocomotion.Idle;
                var offset = appearance.OffsetFor(slot, facing, frameIndex, motion) - part.FootFor(motion);
                image.rectTransform.anchoredPosition = foot + offset * layerScale;
            }
        }

        private void FitFallback(Vector2 size)
        {
            var rect = fallback.rectTransform;
            if (!headOnly)
            {
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = size;
                return;
            }
            float width = size.x * (154f / 79f);
            rect.sizeDelta = new Vector2(width, width * fallback.sprite.rect.height / fallback.sprite.rect.width);
            rect.anchoredPosition = new Vector2((size.x - width) * .5f, 2f);
        }
    }
}
