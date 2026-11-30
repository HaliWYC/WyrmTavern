using UnityEngine;
using UnityEngine.UI;
using WyrmTavern.Items;
using static WyrmTavern.UI.CharacterSheetView;

namespace WyrmTavern.UI
{
    internal sealed class ItemTooltipCard
    {
        private readonly MenuSkinDataSO skin;
        private readonly Image paper, frame, header, iconMount, itemArt, qualityEdge, qualityFill, ornament, rule;
        private readonly RawImage tradeArt;
        private readonly Text title, category, quality, primary, formula, score, condition, features, facts, details;
        private readonly Image featureRule;
        internal RectTransform Root { get; }

        private bool Folio => skin.TooltipStyle == ItemTooltipStyle.AppraisalFolio;

        internal ItemTooltipCard(RectTransform parent, MenuSkinDataSO skin)
        {
            this.skin = skin;
            Root = RectAt("Item tooltip", parent, new Rect());
            Root.anchorMin = Root.anchorMax = Vector2.zero;
            var group = Root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            paper = Art("Surface", "parchment-background");
            frame = Art("Brass frame", "panel-frame", true);
            frame.fillCenter = false;
            header = Art("Heading band", "parchment-background");
            iconMount = Art("Illustration mount", "slot-frame", true);
            itemArt = Art("Item icon", null);
            itemArt.preserveAspect = true;
            tradeArt = RectAt("Trade icon", Root, new Rect()).gameObject.AddComponent<RawImage>();
            tradeArt.raycastTarget = false;
            qualityEdge = Art("Quality mark", null);
            qualityFill = Art("Quality ink", null);
            ornament = Art("Dragon divider", "Specialization/DragonDivider");
            ornament.preserveAspect = true;
            rule = Art("Rule", null);
            title = Label("Title", true);
            category = Label("Category");
            quality = Label("Quality");
            primary = Label("Primary", true);
            formula = Label("Damage dice");
            score = Label("Score");
            condition = Label("Condition");
            featureRule = Art("Equipment feature divider", null);
            features = Label("Equipment features");
            facts = Label("Facts");
            details = Label("Details");
        }

        private Image Art(string name, string key, bool sliced = false) =>
            AddImage(RectAt(name, Root, new Rect()), skin.GetSprite(key), Color.white, sliced);

        private Text Label(string name, bool bold = false)
        {
            var label = RectAt(name, Root, new Rect()).gameObject.AddComponent<Text>();
            label.font = skin.InkFont;
            if (skin.InkMaterial) label.material = skin.InkMaterial;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.alignment = TextAnchor.UpperLeft;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        internal float PreferredWidth(bool expanded) => Folio ? (expanded ? 425 : 388) : (expanded ? 386 : 350);

        internal void SetContent(ItemDetails item, Texture texture, ItemTooltipContent content)
        {
            title.text = content.Title;
            category.text = content.Subtitle;
            quality.text = content.QualityLabel;
            qualityFill.color = content.QualityColor;
            primary.text = content.Primary;
            formula.text = content.RollFormula;
            features.text = content.EquipmentFeatures;
            score.text = $"成色　{item.QualityScore} / 100";
            condition.text = content.Condition;
            facts.text = content.Facts;
            details.text = content.Details;
            itemArt.sprite = item.Definition ? item.Definition.Sprite : null;
            itemArt.enabled = itemArt.sprite;
            tradeArt.texture = texture;
            tradeArt.enabled = !itemArt.enabled && texture;
        }

        internal float Layout(float width)
        {
            bool folio = Folio;
            Color ink = folio ? new Color32(55, 35, 23, 255) : new Color32(239, 226, 202, 255);
            Color muted = folio ? new Color32(87, 61, 40, 255) : new Color32(207, 193, 168, 255);
            Color gold = new Color32(248, 216, 150, 255);
            Color rarity = qualityFill.color;
            Color titleInk = Color.Lerp(rarity, new Color32(255, 249, 237, 255), 0.35f);
            paper.color = folio ? Color.white : new Color32(47, 46, 45, 255);
            frame.color = folio ? Color.white : new Color32(192, 178, 151, 255);
            frame.pixelsPerUnitMultiplier = folio ? 1f : 4f;
            header.material = folio ? skin.FolioQualityHeader : null;
            header.color = folio ? rarity : new Color32(71, 67, 60, 255);
            iconMount.color = Color.Lerp(new Color32(171, 142, 101, 255), rarity, 0.45f);
            iconMount.fillCenter = false;
            iconMount.pixelsPerUnitMultiplier = 2.5f;
            qualityEdge.color = new Color32(100, 80, 57, 255);
            rule.color = folio ? new Color32(143, 105, 59, 175) : new Color32(179, 153, 109, 160);
            featureRule.color = rule.color;
            bool hasArt = itemArt.enabled || tradeArt.enabled;
            float inset = folio ? 22 : 16;
            float area = width - 2 * inset;
            float imageSize = folio ? 79 : 42;
            float textLeft = !folio && hasArt ? inset + imageSize + 10 : inset;
            float headerWidth = area - (hasArt ? imageSize + 11 : 0);
            float iconLeft = folio ? width - inset - imageSize : inset;
            float iconTop = folio ? 15 : 13;
            SetRect(iconMount, iconLeft, iconTop, imageSize, imageSize);
            iconMount.enabled = folio && hasArt;
            ItemIconLayout.Fit(itemArt, new Rect(iconLeft + 4, iconTop + 4, imageSize - 8, imageSize - 8));
            if (tradeArt.enabled)
            {
                var texture = tradeArt.texture;
                float fit = (imageSize - 8) / Mathf.Max(texture.width, texture.height);
                var size = new Vector2(texture.width, texture.height) * fit;
                SetRect(tradeArt, iconLeft + (imageSize - size.x) / 2, iconTop + (imageSize - size.y) / 2, size.x, size.y);
            }

            float titleWidth = folio ? headerWidth : headerWidth - 57;
            float y = Line(title, textLeft, folio ? 14 : 10, titleWidth, folio ? 30 : 26, titleInk);
            y = Line(category, textLeft, y + 1, headerWidth, 17, new Color32(228, 203, 166, 255));
            float gradeY = folio ? y + 5 : 11;
            float gradeX = folio ? inset : width - inset - 48;
            float gradeWidth = folio ? headerWidth - 18 : 43;
            SetRect(qualityEdge, gradeX, gradeY + 5, 11, 11);
            SetRect(qualityFill, gradeX + 2, gradeY + 7, 7, 7);
            float gradeBottom = Line(quality, gradeX + 16, gradeY, gradeWidth, 17, gold);

            float headerEnd = Mathf.Max(Mathf.Max(y, gradeBottom), hasArt ? iconTop + imageSize : 0) + (folio ? 11 : 8);
            if (folio) SetRect(header, 0, 0, width, headerEnd);
            else SetRect(header, 5, 5, width - 10, headerEnd - 5);
            ornament.enabled = folio;
            if (folio) SetRect(ornament, width / 2 - 83, headerEnd - 4, 166, 19);
            y = headerEnd + (folio ? 15 : 6);
            y = Line(primary, inset, y, area, folio ? 26 : 24, folio ? ink : gold);
            y = Line(formula, inset, y, area, 18, muted);
            if (!string.IsNullOrEmpty(primary.text)) y += folio ? 6 : 2;
            if (folio && !string.IsNullOrEmpty(condition.text) && area >= 330)
            {
                float half = Mathf.Floor(area / 2);
                float scoreEnd = Line(score, inset, y, half - 4, 19, ink);
                y = Mathf.Max(scoreEnd, Line(condition, inset + half, y, area - half, 19, ink));
            }
            else
            {
                y = Line(score, inset, y, area, 19, ink);
                y = Line(condition, inset, y, area, 19, ink);
            }
            featureRule.enabled = !string.IsNullOrEmpty(features.text);
            if (featureRule.enabled)
            {
                y += 7;
                SetRect(featureRule, inset, y, area, 1);
                y = Line(features, inset, y + 6, area, 19, ink);
            }
            if (!string.IsNullOrEmpty(details.text))
                y = Line(details, inset, y + 5, area, 18, muted);
            y += folio ? 10 : 6;
            SetRect(rule, inset, y, area, 1);
            y = Line(facts, inset, y + (folio ? 7 : 4), area, 18, muted);
            float height = Mathf.Ceil(y + (folio ? 13 : 10));
            float pageTop = folio ? headerEnd : 0f;
            SetRect(paper, 0, pageTop, width, height - pageTop);
            SetRect(frame, 0, pageTop, width, height - pageTop);
            return height;
        }

        private static void SetRect(Graphic graphic, float x, float y, float width, float height)
        {
            graphic.rectTransform.anchoredPosition = new Vector2(x, -y);
            graphic.rectTransform.sizeDelta = new Vector2(width, height);
        }

        private static float Line(Text label, float x, float y, float width, int size, Color color)
        {
            label.enabled = !string.IsNullOrEmpty(label.text);
            if (!label.enabled) return y;
            label.fontSize = size;
            label.color = color;
            SetRect(label, x, y, Mathf.Max(1, width), 0);
            float height = Mathf.Ceil(label.preferredHeight);
            label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            return y + height;
        }
    }
}
