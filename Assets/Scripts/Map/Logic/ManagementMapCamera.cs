using UnityEngine;
using UnityEngine.InputSystem;
using WyrmTavern.Transition;
using WyrmTavern.UI;

namespace WyrmTavern.FerryLanding
{
    [ExecuteAlways, RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class ManagementMapCamera : MonoBehaviour
    {
        [SerializeField] private Vector2 mapSize = new Vector2(18f, 12f);
        [SerializeField] private Transform followTarget;
        [SerializeField] private Rect paintedArea;
        [SerializeField] private bool startInOverview;
        [SerializeField, Min(1f)] private float visibleWorldHeight = 6.4f;
        [SerializeField, Min(.01f)] private float artworkWorldScale = 1f;
        private const float OverviewMargin = .125f;
        private const int OverviewStep = -3;
        private const int ClosestStep = 3;
        private const float ZoomRatio = 1.315f;
        private Camera view;
        private EntranceTradeView tradeView;
        private int zoomStep;
        private float wheelRemainder;

        public void SetMapSize(Vector2 size, float worldScale = 1f)
        {
            mapSize = size;
            artworkWorldScale = worldScale;
        }
        public void SetPaintedArea(Rect area, bool startInOverview = false)
        {
            paintedArea = area;
            this.startInOverview = startInOverview;
            zoomStep = startInOverview ? OverviewStep : 0;
        }
        public void Follow(Transform target) => followTarget = target;

        private void OnEnable()
        {
            view = GetComponent<Camera>();
            tradeView = GetComponent<EntranceTradeView>();
            zoomStep = startInOverview ? OverviewStep : 0;
            wheelRemainder = 0f;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || !view) return;
            if (!view.targetTexture)
            {
                float availableHeight = Mathf.Max(1, Screen.height - GameManager.StatusBarHeight);
                var viewport = new Rect(0f, 0f, 1f, availableHeight / Mathf.Max(1, Screen.height));
                if (view.rect != viewport) view.rect = viewport;
            }
            UpdateZoom();
            FrameMap();
        }

        private void UpdateZoom()
        {
            if (tradeView && tradeView.IsViewingTrade)
            {
                if (startInOverview) zoomStep = OverviewStep;
                wheelRemainder = 0f;
                return;
            }
            var mouse = Mouse.current;
            if (!followTarget || mouse == null || !view.pixelRect.Contains(mouse.position.ReadValue()) ||
                GameManager.MenuBlocksLocationInput || SceneLoadManager.BlocksLocationInput ||
                ItemAppraisalPrompt.BlocksInput)
            {
                wheelRemainder = 0f;
                return;
            }

            float delta = mouse.scroll.ReadValue().y;
            if (delta == 0f) return;
            // Unity normalizes a wheel notch to one. Trackpads may deliver fractions over several frames.
            wheelRemainder += Mathf.Clamp(delta, -1f, 1f);
            int steps = (int)wheelRemainder;
            wheelRemainder -= steps;
            zoomStep = Mathf.Clamp(zoomStep + steps, OverviewStep, ClosestStep);
        }

        private void OnPreCull() => FrameMap();

        private void FrameMap()
        {
            if (!view || view.aspect <= 0f) return;
            if (!startInOverview && (!followTarget || !Application.isPlaying))
            {
                view.orthographicSize = .5f * Mathf.Max(mapSize.y, mapSize.x / view.aspect);
                return;
            }

            var area = paintedArea.width > 0f && paintedArea.height > 0f ? paintedArea : new Rect(Vector2.zero, mapSize);
            float margin = startInOverview ? OverviewMargin * artworkWorldScale : 0f;
            float overviewHeight = Mathf.Max(area.height + 2f * margin, (area.width + 2f * margin) / view.aspect);
            if (zoomStep == OverviewStep || !followTarget || !Application.isPlaying)
            {
                view.orthographicSize = .5f * overviewHeight;
                transform.position = new Vector3(area.center.x, area.center.y, transform.position.z);
                return;
            }
            float height = Mathf.Min(overviewHeight, visibleWorldHeight * artworkWorldScale / Mathf.Pow(ZoomRatio, zoomStep));
            float halfHeight = .5f * height;
            float halfWidth = halfHeight * view.aspect;
            var feet = followTarget.position;
            view.orthographicSize = halfHeight;
            transform.position = new Vector3(
                ClampCenter(feet.x, halfWidth, area.xMin, area.xMax),
                ClampCenter(feet.y + .7f * artworkWorldScale, halfHeight, area.yMin, area.yMax),
                transform.position.z);
        }

        private static float ClampCenter(float center, float radius, float min, float max) =>
            radius * 2f >= max - min ? (min + max) * .5f : Mathf.Clamp(center, min + radius, max - radius);
    }
}
