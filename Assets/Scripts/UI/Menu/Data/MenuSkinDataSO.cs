using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.UI
{
    public enum ItemTooltipStyle
    {
        [InspectorName("鉴定册 · 羊皮纸")] AppraisalFolio,
        [InspectorName("货单 · 深色")] MerchantLedger
    }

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
        [SerializeField, InspectorName("鉴定册品质卡头")] private Material folioQualityHeader;
        [SerializeField, InspectorName("物品信息卡样式")] private ItemTooltipStyle itemTooltipStyle;
        [SerializeField] private ScrollRect scrollListPrefab;
        [Tooltip("按特性款式的 qualityTier 从 0 起排列。颜色用于印签底色和品阶印章。")]
        [SerializeField] private Color[] traitQualityInks = Array.Empty<Color>();
        [SerializeField] private Part[] parts = Array.Empty<Part>();
        [NonSerialized] private Dictionary<string, Sprite> lookup;

        public Font InkFont => inkFont;
        public Material InkMaterial => inkMaterial;
        public Material FolioQualityHeader => folioQualityHeader;
        public ItemTooltipStyle TooltipStyle => itemTooltipStyle;
        public ScrollRect ScrollListPrefab => scrollListPrefab;

        public Color GetTraitInk(int qualityTier)
        {
            if (qualityTier < 0 || traitQualityInks == null || traitQualityInks.Length == 0)
                return new Color32(85, 75, 62, 255);
            return traitQualityInks[Mathf.Min(qualityTier, traitQualityInks.Length - 1)];
        }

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
