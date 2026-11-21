using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.UI
{
    public sealed class FadePanel : MonoBehaviour
    {
        private CanvasGroup group;

        public static FadePanel Create(Transform parent)
        {
            var panel = new GameObject("Scene Fade", typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster), typeof(FadePanel));
            panel.transform.SetParent(parent, false);
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue - 1;
            var cover = new GameObject("Cover", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            cover.transform.SetParent(panel.transform, false);
            cover.rectTransform.anchorMin = Vector2.zero;
            cover.rectTransform.anchorMax = Vector2.one;
            cover.rectTransform.offsetMin = cover.rectTransform.offsetMax = Vector2.zero;
            cover.color = Color.black;
            cover.raycastTarget = true;
            var fade = panel.GetComponent<FadePanel>();
            fade.group = panel.GetComponent<CanvasGroup>();
            fade.group.alpha = 0f;
            panel.SetActive(false);
            return fade;
        }

        public IEnumerator FadeTo(float target)
        {
            gameObject.SetActive(true);
            while (!Mathf.Approximately(group.alpha, target))
            {
                group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / .15f);
                yield return null;
            }

            if (target == 0f)
                gameObject.SetActive(false);
        }
    }
}
