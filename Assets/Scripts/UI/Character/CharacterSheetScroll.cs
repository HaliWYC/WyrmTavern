using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.UI
{
    // Each list has its own input surface, clip rectangle, scrollbar and content transform.
    internal sealed class CharacterSheetScroll
    {
        internal RectTransform Content { get; }
        internal float Width { get; }
        internal ScrollRect Scroll { get; }
        internal float Height { get; private set; }

        internal CharacterSheetScroll(string name, RectTransform parent, Rect bounds, MenuSkinDataSO skin)
        {
            Scroll = Object.Instantiate(skin.ScrollListPrefab, parent, false);
            Scroll.gameObject.name = name;
            var rect = (RectTransform)Scroll.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
            Content = Scroll.content;
            Width = Scroll.viewport.rect.width;
        }

        internal float Reserve(float size)
        {
            float start = Height;
            Height += size;
            return start;
        }

        internal void Finish()
        {
            Content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Height);
            Scroll.verticalNormalizedPosition = 1;
        }
    }
}
