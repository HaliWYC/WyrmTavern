using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.UI
{
    internal static class ItemIconLayout
    {
        // Bounds use the parent panel's top-left origin. UGUI uses this pivot when fitting a non-square sprite.
        public static void Fit(Image image, Rect bounds)
        {
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = new Vector2(bounds.center.x, -bounds.center.y);
            rect.sizeDelta = bounds.size;
            image.preserveAspect = true;
        }
    }
}
