using UnityEngine;

namespace WyrmTavern.FerryLanding
{
    [ExecuteAlways, RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class ManagementMapCamera : MonoBehaviour
    {
        [SerializeField] private Vector2 mapSize = new Vector2(18f, 12f);
        private Camera view;

        public void SetMapSize(Vector2 size) => mapSize = size;

        private void OnEnable() => view = GetComponent<Camera>();

        private void LateUpdate()
        {
            if (!Application.isPlaying || !view || view.targetTexture) return;
            float availableHeight = Mathf.Max(1, Screen.height - GameManager.StatusBarHeight);
            var viewport = new Rect(0f, 0f, 1f, availableHeight / Mathf.Max(1, Screen.height));
            if (view.rect != viewport) view.rect = viewport;
            FitMap();
        }

        private void OnPreCull() => FitMap();

        private void FitMap()
        {
            if (view && view.aspect > 0f)
                view.orthographicSize = .5f * Mathf.Max(mapSize.y, mapSize.x / view.aspect);
        }
    }
}
