using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WyrmTavern.Characters;
using static WyrmTavern.UI.CharacterSheetView;

namespace WyrmTavern.UI
{
    public sealed class SpecializationPageView : MonoBehaviour
    {
        private const int Width = 1848;
        private const int Height = 915;
        private const int RightWidth = 1368;
        private const int Milestones = SpecializationRules.StandardMasteryLevel / SpecializationRules.LevelsPerTier;
        private static readonly string[] TierLabels = { "第一层", "第二层", "第三层", "第四层", "第五层", "第六层" };
        private static readonly Color32 Ink = new(59, 42, 32, 255);
        private static readonly Color32 Muted = new(94, 73, 51, 255);
        private static readonly Color32 RedInk = new(127, 50, 33, 255);
        private static readonly Color32 GreenInk = new(52, 83, 66, 255);
        private static readonly Color32 Ochre = new(171, 117, 58, 255);
        private static readonly Color32 Faint = new(102, 72, 42, 55);

        private MenuSkinDataSO skin;
        private Font font;
        private CharacterDetails character;
        private Sprite portrait;
        private RectTransform stage;
        private CharacterSheetScroll branchList;
        private CharacterSheetScroll nodeList;
        private SpecializationId selected = SpecializationId.Sword;
        private SpecializationId lastCombat = SpecializationId.Sword;
        private SpecializationId lastCivil = SpecializationId.Logging;
        private float combatScroll = 1f;
        private float civilScroll = 1f;
        private float nodeScroll = 1f;

        private bool IsCombat => IsCombatGroup(SpecializationRules.GetGroup(selected));
        private static bool IsCombatGroup(SpecializationGroup group) =>
            group == SpecializationGroup.Physical || group == SpecializationGroup.Magic;

        public static SpecializationPageView Create(RectTransform parent, CharacterDetails character, Font font,
            Sprite portrait = null)
        {
            var rect = RectAt("Specialization page", parent, new Rect());
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var page = rect.gameObject.AddComponent<SpecializationPageView>();
            page.skin = MenuSkinDataSO.Load();
            page.font = page.skin.InkFont ? page.skin.InkFont : font;
            page.Refresh(character, portrait);
            return page;
        }

        public void Refresh(CharacterDetails next, Sprite nextPortrait = null)
        {
            if (character != null && next != null && character.InstanceId == next.InstanceId) SavePositions();
            else
            {
                selected = lastCombat = SpecializationId.Sword;
                lastCivil = SpecializationId.Logging;
                combatScroll = civilScroll = nodeScroll = 1f;
            }
            character = next;
            portrait = nextPortrait;
            if (!portrait && next != null && GameManager.IsInitialized && GameManager.Instance.PlayerCharacter == next)
                portrait = skin.GetSprite("portrait-arthur");
            Rebuild();
        }

        private void SavePositions()
        {
            if (branchList != null)
            {
                if (IsCombat) combatScroll = branchList.Scroll.verticalNormalizedPosition;
                else civilScroll = branchList.Scroll.verticalNormalizedPosition;
            }
            if (nodeList != null) nodeScroll = nodeList.Scroll.verticalNormalizedPosition;
        }

        private void Select(SpecializationId next)
        {
            if (selected == next) return;
            SavePositions();
            selected = next;
            if (IsCombat) lastCombat = next;
            else lastCivil = next;
            nodeScroll = 1f;
            Rebuild();
        }

        private void Rebuild()
        {
            if (stage)
            {
                stage.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(stage.gameObject);
                else DestroyImmediate(stage.gameObject);
            }
            branchList = nodeList = null;
            stage = RectAt("Specialization body", (RectTransform)transform, new Rect(0, 0, Width, Height));
            stage.anchorMin = stage.anchorMax = stage.pivot = Vector2.one * .5f;
            stage.anchoredPosition = Vector2.zero;
            OnRectTransformDimensionsChange();
            if (character == null) return;
            DrawIndex();
            DrawTraining();
            DrawTree();
            branchList.Scroll.verticalNormalizedPosition = IsCombat ? combatScroll : civilScroll;
            if (nodeList != null) nodeList.Scroll.verticalNormalizedPosition = nodeScroll;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!stage) return;
            Vector2 size = ((RectTransform)transform).rect.size;
            stage.localScale = Vector3.one * Mathf.Max(0f, Mathf.Min(size.x / Width, size.y / Height));
        }

        private void DrawIndex()
        {
            var panel = Face(stage, new Rect(0, 0, 458, Height), "panel-frame", "Discipline index").rectTransform;
            if (portrait)
            {
                var frame = Face(panel, new Rect(26, 25, 89, 94), "slot-frame").rectTransform;
                var crop = RectAt("Portrait crop", frame, new Rect(5, 5, 79, 84));
                crop.gameObject.AddComponent<RectMask2D>();
                float width = 154;
                float height = width * portrait.rect.height / portrait.rect.width;
                AddImage(RectAt("Portrait", crop, new Rect((79 - width) / 2f, -2, width, height)), portrait, Color.white);
            }
            float textStart = portrait ? 135 : 30;
            Label(panel, textStart, 26, 428 - textStart, 49, character.DisplayName, 37, Ink, bold: true);
            Label(panel, textStart, 79, 428 - textStart, 31, $"角色等级   {character.CharacterLevel}", 22, Muted);
            Line(panel, 25, 138, 408);
            Icon(panel, new Rect(31, 160, 54, 54), "Specialization/FocusSeal");
            Label(panel, 101, 161, 245, 51, "未分配专注点", 27, Ink);
            Label(panel, 338, 156, 70, 58, character.AvailableFocusPoints.ToString(), 41, RedInk, TextAnchor.MiddleRight, true);
            Filter(panel, 25, "战斗", true);
            Filter(panel, 233, "非战斗", false);
            Label(panel, 44, 300, 77, 32, "投入", 19, Muted, TextAnchor.MiddleCenter);
            Label(panel, 161, 300, 144, 32, "门类", 19, Muted);
            Label(panel, 322, 300, 64, 32, "等级", 19, Muted, TextAnchor.MiddleRight);
            branchList = new CharacterSheetScroll("Branches", panel, new Rect(23, 337, 412, 552), skin);
            foreach (SpecializationGroup group in Enum.GetValues(typeof(SpecializationGroup)))
            {
                if (group == SpecializationGroup.None || IsCombatGroup(group) != IsCombat) continue;
                float y = branchList.Reserve(40);
                Label(branchList.Content, 12, y, 90, 38, GroupName(group), 22, RedInk, bold: true);
                Line(branchList.Content, 78, y + 20, branchList.Width - 92);
                foreach (var id in SpecializationRules.All)
                    if (SpecializationRules.GetGroup(id) == group) BranchRow(id);
            }
            branchList.Finish();
        }

        private void Filter(RectTransform parent, float x, string title, bool combat)
        {
            bool current = IsCombat == combat;
            var plate = Face(parent, new Rect(x, 233, 201, 54), current ? "navigation-selected" : "item-row",
                combat ? "Combat disciplines" : "Civil disciplines");
            Label(plate.rectTransform, 4, 1, 193, 50, title, 27, current ? RedInk : Ink, TextAnchor.MiddleCenter, current);
            ButtonOn(plate, () => Select(combat ? lastCombat : lastCivil));
        }

        private void BranchRow(SpecializationId id)
        {
            float y = branchList.Reserve(57);
            float width = branchList.Width - 2;
            bool active = id == selected;
            var face = Face(branchList.Content, new Rect(1, y, width, 53), active ? "navigation-selected" : "item-row", "Branch " + id);
            var row = face.rectTransform;
            Label(row, 9, 1, 79, 50, character.Specializations.GetInvestedFocusPoints(id).ToString(), 24, active ? RedInk : Muted, TextAnchor.MiddleCenter);
            BranchIcon(row, new Rect(89, 8, 37, 37), id);
            Label(row, 137, 0, width - 204, 52, SpecializationName(id), 26, active ? RedInk : Ink, bold: active);
            Label(row, width - 73, 0, 54, 52, character.Specializations.GetLevel(id).ToString(), 25, Ink, TextAnchor.MiddleRight);
            ButtonOn(face, () => Select(id));
        }

        private void DrawTraining()
        {
            var panel = Face(stage, new Rect(480, 0, RightWidth, 259), "panel-frame", "Training").rectTransform;
            int level = character.Specializations.GetLevel(selected);
            var emblem = Face(panel, new Rect(31, 28, 89, 90), "slot-frame").rectTransform;
            BranchIcon(emblem, new Rect(11, 11, 67, 67), selected);
            Label(panel, 142, 21, 370, 61, SpecializationName(selected), 47, Ink, bold: true);
            Label(panel, 144, 85, 370, 37, GroupName(SpecializationRules.GetGroup(selected)) + "专精", 23, Muted);
            Label(panel, 493, 25, 154, 38, $"等级  {level}", 29, Ink, bold: true);
            double xp = character.Specializations.GetExperienceIntoLevel(selected);
            double needed = SpecializationRules.GetExperienceForNextLevel(level);
            Label(panel, 634, 25, 223, 38, $"经验  {xp:0.##} / {needed:0.##}", 22, Muted, TextAnchor.MiddleRight);
            Meter(panel, 495, 78, 361, (float)(xp / needed));
            int focus = character.Specializations.GetInvestedFocusPoints(selected);
            int max = SpecializationRules.MaxInvestedFocusPerBranch;
            Label(panel, 922, 24, 179, 41, "本门专注", 26, Ink);
            Label(panel, 918, 68, 180, 46, $"{focus} / {max}", 34, RedInk, bold: true);
            bool canInvest = character.CanInvestFocus(selected);
            var invest = Face(panel, new Rect(1112, 35, 218, 67), canInvest ? "navigation-selected" : "item-row", "Invest focus");
            Label(invest.rectTransform, 4, 0, 210, 66, "投入专注点", 26, canInvest ? RedInk : Muted, TextAnchor.MiddleCenter, canInvest);
            ButtonOn(invest, () =>
            {
                if (character.TryInvestFocus(selected)) Refresh(character, portrait);
            }, canInvest);
            Line(panel, 30, 146, RightWidth - 60);
            TrainingStat(panel, 42, "训练速度", $"{character.GetTrainingMultiplier(selected):0.##}×");
            TrainingStat(panel, 497, "预计上限", $"{character.GetTrainingSoftLimit(selected)} 级");
            TrainingStat(panel, 922, "专精点", character.Specializations.GetAvailablePoints(selected).ToString());
        }

        private void TrainingStat(RectTransform parent, float x, string title, string value)
        {
            Label(parent, x, 167, 305, 32, title, 21, Muted);
            Label(parent, x, 199, 316, 43, value, 30, Ink, bold: true);
        }

        private void DrawTree()
        {
            var panel = Face(stage, new Rect(480, 278, RightWidth, 637), "panel-frame", "Training tree").rectTransform;
            Label(panel, 35, 22, 260, 58, "专精修习", 36, Ink, bold: true);
            var ornament = Icon(panel, new Rect(556, 36, 256, 39), "Specialization/DragonDivider");
            if (ornament) ornament.color = new Color32(255, 255, 255, 230);
            int level = character.Specializations.GetLevel(selected);
            int interval = SpecializationRules.LevelsPerTier;
            int reachedTiers = Mathf.Clamp(level / interval, 0, Milestones);
            Label(panel, 1018, 29, 308, 45, $"已解锁   {reachedTiers} / {Milestones} 层", 24, Muted, TextAnchor.MiddleRight);

            const float columnWidth = 197f;
            const float origin = 68f;
            const float axisY = 172f;
            const float start = origin + columnWidth * .5f;
            float track = Milestones * columnWidth;
            Face(panel, new Rect(origin, axisY, track, 3), "divider").color = new Color32(232, 211, 170, 205);
            float progress = Mathf.Clamp((float)level / interval, 0, Milestones) * columnWidth;
            if (progress > 0) Solid(panel, new Rect(origin, axisY, progress, 3), Ochre);
            Solid(panel, new Rect(origin - 1, axisY - 4, 3, 11), Ochre);
            Label(panel, origin - 31, 123, 62, 34, "0 级", 19, Muted, TextAnchor.MiddleCenter);
            for (int i = 0; i < Milestones; i++)
            {
                int threshold = (i + 1) * interval;
                var step = RectAt("Milestone " + threshold, panel, new Rect(start + i * columnWidth, 113, columnWidth, 115));
                bool reached = i < reachedTiers;
                if (reached)
                    Face(step, new Rect((columnWidth - 108) / 2, 0, 108, 45), "resource-plate");
                Label(step, 0, 0, columnWidth, 44, $"{threshold} 级", 25, reached ? RedInk : Ink, TextAnchor.MiddleCenter, reached);
                float tickX = origin + i * columnWidth;
                for (int minor = 1; minor <= 4; minor++)
                    Solid(panel, new Rect(tickX + minor * columnWidth / 5, axisY - 2, 2, 7), Faint);
                Solid(panel, new Rect(tickX + columnWidth - 1, axisY - 7, 3, 16), reached ? RedInk : Ochre);
                string title = i < TierLabels.Length ? TierLabels[i] : $"第{i + 1}层";
                Label(step, 2, 75, columnWidth - 4, 36, title, 26, reached ? RedInk : Ink, TextAnchor.MiddleCenter);
            }
            Line(panel, 34, 244, RightWidth - 68);
            var mark = Icon(panel, new Rect((RightWidth - 216) / 2f, 307, 216, 216), "tavern-crest");
            if (mark) mark.color = new Color32(125, 98, 70, 62);
            var tree = GameManager.IsInitialized ? GameManager.Instance.GetSpecializationTree(selected) : null;
            if (tree != null && tree.Nodes.Count > 0)
                DrawNodes(panel, tree, start, columnWidth);
            else
                Label(panel, 160, 528, RightWidth - 320, 46, "本门尚未收录节点", 26, Muted, TextAnchor.MiddleCenter);
        }

        private void DrawNodes(RectTransform panel, SpecializationTreeDataSO tree, float start, float columnWidth)
        {
            nodeList = new CharacterSheetScroll("Learnable nodes", panel, new Rect(start, 257, RightWidth - start - 17, 355), skin);
            int[] rows = new int[SpecializationRules.FinalTier];
            int maxRows = 0;
            foreach (var node in tree.Nodes)
            {
                if (node == null || node.Tier < 1 || node.Tier > rows.Length) continue;
                int column = node.Tier - 1;
                int row = rows[column]++;
                maxRows = Mathf.Max(maxRows, rows[column]);
                bool learned = character.Specializations.HasLearned(selected, node.NodeId);
                bool available = character.Specializations.CanLearn(tree, node.NodeId);
                float w = columnWidth - 12;
                var face = Face(nodeList.Content, new Rect(column * columnWidth + 6, row * 113f + 5, w, 101),
                    learned || available ? "navigation-selected" : "item-row", "Node " + node.NodeId);
                string nodeName = string.IsNullOrEmpty(node.DisplayName) ? node.NodeId : node.DisplayName;
                string style = GetStyleName(tree, node.StyleId);
                if (!string.IsNullOrEmpty(style)) Label(face.rectTransform, 6, 3, w - 12, 23, style, 18, Muted, TextAnchor.MiddleCenter);
                Label(face.rectTransform, 8, 24, w - 16, 38, nodeName, 23, learned ? GreenInk : Ink, TextAnchor.MiddleCenter, available || learned);
                string cost = $"{SpecializationRules.GetTierCost(node.Tier)} 点";
                Label(face.rectTransform, 7, 65, w - 14, 28, learned ? "已习得" : available ? $"修习 · {cost}" : $"需 {cost}", 18,
                    learned ? GreenInk : available ? RedInk : Muted, TextAnchor.MiddleCenter);
                ButtonOn(face, () =>
                {
                    if (character.Specializations.TryLearn(tree, node.NodeId)) Refresh(character, portrait);
                }, available);
            }
            nodeList.Reserve(maxRows * 113f + 8);
            nodeList.Finish();
        }

        private static string GetStyleName(SpecializationTreeDataSO tree, string id)
        {
            if (!string.IsNullOrEmpty(id))
                foreach (var style in tree.Styles)
                    if (style != null && style.StyleId == id) return style.DisplayName;
            return null;
        }

        private Image Face(RectTransform parent, Rect bounds, string key, string name = null) =>
            AddImage(RectAt(name ?? key, parent, bounds), skin.GetSprite(key), Color.white, true);

        private Image Icon(RectTransform parent, Rect bounds, string key)
        {
            var sprite = skin.GetSprite(key);
            if (!sprite) return null;
            var image = AddImage(RectAt(key, parent, bounds), sprite, Color.white);
            image.preserveAspect = true;
            return image;
        }

        private void BranchIcon(RectTransform parent, Rect bounds, SpecializationId id) =>
            Icon(parent, bounds, "Icons/" + id.ToString().ToLowerInvariant());

        private static void Solid(RectTransform parent, Rect bounds, Color color) =>
            AddImage(RectAt("Rule", parent, bounds), null, color);

        private void Line(RectTransform parent, float x, float y, float width) =>
            Solid(parent, new Rect(x, y, width, 2), Faint);

        private void Meter(RectTransform parent, float x, float y, float w, float progress)
        {
            Face(parent, new Rect(x, y, w, 15), "meter-track");
            if (progress > 0f)
                Face(parent, new Rect(x + 2, y + 2, (w - 4) * Mathf.Clamp01(progress), 11), "meter-fill").color = Ochre;
        }

        private void Label(RectTransform parent, float x, float y, float w, float h, string value,
            int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            var text = RectAt(value, parent, new Rect(x, y, w, h)).gameObject.AddComponent<Text>();
            text.font = font;
            text.material = skin.InkMaterial;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = alignment;
            text.supportRichText = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(size, 18);
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
        }

        private static void ButtonOn(Image face, UnityAction click, bool enabled = true)
        {
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.interactable = enabled;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.highlightedColor = new Color32(255, 246, 214, 255);
            colors.pressedColor = new Color32(218, 185, 134, 255);
            colors.disabledColor = new Color32(213, 202, 179, 235);
            button.colors = colors;
            button.onClick.AddListener(click);
        }
    }
}
