using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.UI
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/UI/Menu Skin")]
    public sealed class MenuSkinDataSO : ScriptableObject
    {
        [Serializable]
        private struct Part
        {
            public string key;
            public Sprite sprite;
        }

        [SerializeField] private Font inkFont;
        [SerializeField] private Material inkMaterial;
        [SerializeField] private ScrollRect scrollListPrefab;
        [SerializeField] private Part[] parts = Array.Empty<Part>();
        [NonSerialized] private Dictionary<string, Sprite> lookup;

        public Font InkFont => inkFont;
        public Material InkMaterial => inkMaterial;
        public ScrollRect ScrollListPrefab => scrollListPrefab;

        public static MenuSkinDataSO Load() => Resources.Load<MenuSkinDataSO>("UI/CharacterMenuSkin");

        public Sprite GetSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (lookup == null)
            {
                lookup = new Dictionary<string, Sprite>(StringComparer.Ordinal);
                foreach (var part in parts)
                    if (!string.IsNullOrEmpty(part.key)) lookup.Add(part.key, part.sprite);
            }
            return lookup.TryGetValue(key, out var sprite) ? sprite : null;
        }

        private void OnEnable() => lookup = null;
        private void OnValidate() => lookup = null;
    }
}
