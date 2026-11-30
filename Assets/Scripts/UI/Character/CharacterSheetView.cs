using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WyrmTavern.Characters;
using WyrmTavern.Items;

namespace WyrmTavern.UI
{
    /// <summary>Read-only character sheet, shared by the tavern menu and other character viewers.</summary>
    public sealed class CharacterSheetView : MonoBehaviour
    {
        private static readonly Vector2 DesignSize = new(1848, 915);
        private static readonly Color32 Ink = new(54, 41, 30, 255);
        private static readonly Color32 HeadingInk = new(73, 46, 25, 255);
        private static readonly Color32 Muted = new(88, 72, 56, 255);
        private static readonly Color32 EmptySlot = new(103, 94, 80, 115);
        private static readonly (CharacterEquipmentSlot slot, string label, string icon)[] Slots =
        {
            (CharacterEquipmentSlot.Head, "头甲", "helmet"), (CharacterEquipmentSlot.Torso, "胸甲", "chest"),
            (CharacterEquipmentSlot.Hands, "手甲", "gloves"), (CharacterEquipmentSlot.Feet, "足甲", "boots"),
            (CharacterEquipmentSlot.Ring1, "戒指一", "ring"), (CharacterEquipmentSlot.OffHand, "左手", "dagger"),
            (CharacterEquipmentSlot.Necklace, "项链", "amulet"), (CharacterEquipmentSlot.Belt, "腰带", "belt"),
            (CharacterEquipmentSlot.Bracelet, "手环", "bracelet"), (CharacterEquipmentSlot.Adornment, "佩饰", "trinket"),
            (CharacterEquipmentSlot.Ring2, "戒指二", "ring"), (CharacterEquipmentSlot.MainHand, "右手", "sword")
        };

        private MenuSkinDataSO skin;
        private RectTransform stage;
        private Font font;
        private CharacterDetails character;
        private CharacterSheetScroll status;
        private CharacterSheetScroll specializations;
        private CharacterSheetScroll traits;
        private bool showingInjuries;
        private RectTransform equipmentPage;
        private RectTransform injuriesPage;
        private Image equipmentTab;
        private Image injuryTab;

        public static CharacterSheetView Create(RectTransform parent, CharacterDetails character, Font font, Sprite portrait = null)
        {
            var root = new GameObject("Character sheet", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var sheet = root.AddComponent<CharacterSheetView>();
            sheet.skin = MenuSkinDataSO.Load();
            sheet.font = font;
            sheet.Refresh(character, portrait);
            return sheet;
        }

        public void Refresh(CharacterDetails next, Sprite portrait = null)
        {
            // Reopening the same person's sheet retains three independent scroll positions.
            bool same = next != null && character != null && next.InstanceId == character.InstanceId;
            if (!same) showingInjuries = false;
            float statusPosition = same && status != null ? status.Scroll.verticalNormalizedPosition : 1f;
            float specPosition = same && specializations != null ? specializations.Scroll.verticalNormalizedPosition : 1f;
            float traitPosition = same && traits != null ? traits.Scroll.verticalNormalizedPosition : 1f;
            if (stage != null)
            {
                stage.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(stage.gameObject);
                else DestroyImmediate(stage.gameObject);
            }
            character = next;
            stage = RectAt("Sheet body", (RectTransform)transform, new Rect(Vector2.zero, DesignSize));
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
            stage.anchoredPosition = Vector2.zero;
            Fit();
            status = specializations = traits = null;
            if (next == null) return;

            DrawPaperDoll(portrait);
            DrawRadar();
            DrawStatus();
            DrawSpecializations();
            DrawTraits();
            status.Scroll.verticalNormalizedPosition = statusPosition;
            specializations.Scroll.verticalNormalizedPosition = specPosition;
            traits.Scroll.verticalNormalizedPosition = traitPosition;
        }

        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            if (stage == null) return;
            var size = ((RectTransform)transform).rect.size;
            float scale = Mathf.Min(size.x / DesignSize.x, size.y / DesignSize.y);
            stage.localScale = Vector3.one * Mathf.Max(0, scale);
        }

        internal static RectTransform RectAt(string name, RectTransform parent, Rect bounds)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
            return rect;
        }

        internal static Image AddImage(RectTransform rect, Sprite sprite, Color tint, bool sliced = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = tint;
            image.raycastTarget = false;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            return image;
        }

        internal static void DrawItemIcon(string name, RectTransform parent, Rect bounds, Sprite sprite, Color tint)
        {
            var image = AddImage(RectAt(name, parent, new Rect()), sprite, tint);
            ItemIconLayout.Fit(image, bounds);
        }

        private Image Art(RectTransform parent, Rect bounds, string key, bool sliced = false) =>
            AddImage(RectAt(key, parent, bounds), skin.GetSprite(key), Color.white, sliced);

        private Text Label(RectTransform parent, Rect bounds, string value, int size,
            Color color, TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            var label = RectAt(value, parent, bounds).gameObject.AddComponent<Text>();
            label.font = font;
            label.material = skin.InkMaterial;
            label.fontSize = size;
            label.text = value;
            label.supportRichText = false;
            label.alignment = alignment;
            label.color = color;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(18, size);
            label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }

        private RectTransform Panel(string title, Rect bounds, bool showTitle = true)
        {
            var panel = RectAt(title, stage, bounds);
            AddImage(panel, skin.GetSprite("panel-frame"), Color.white, true);
            if (showTitle) Heading(panel, title, 24, 16, bounds.width - 48);
            return panel;
        }

        private void Heading(RectTransform panel, string title, float x, float y, float width)
        {
            Label(panel, new Rect(x, y, width, 46), title, 32, HeadingInk, bold: true);
            float lineStart = title.Length * 34 + 16;
            Art(panel, new Rect(x + lineStart, y + 24, width - lineStart, 3), "divider", true);
        }

        private void DrawPaperDoll(Sprite portrait)
        {
            var panel = Panel("人物", new Rect(48, 0, 542, 915), false);
            DrawLevel(panel);
            equipmentTab = BodyTab("角色", 184, false);
            injuryTab = BodyTab("伤势", 305, true);
            var bodyBounds = new Rect(0, 161, 542, 520);
            equipmentPage = RectAt("装备与立绘", panel, bodyBounds);
            injuriesPage = RectAt("部位伤势", panel, bodyBounds);
            DrawEquipment(equipmentPage, character, portrait, skin, (parent, rect, value) =>
                Label(parent, rect, value, 22, Ink, TextAnchor.MiddleCenter));
            DrawInjuryParts(injuriesPage);
            SelectBodyTab(showingInjuries);

            Heading(panel, "身份", 24, 692, 494);
            CharacterIdentity identity = character.Identity;
            IdentityValue(panel, 25, 758, "种族", identity.RaceId);
            IdentityValue(panel, 274, 758, "亚种", identity.SubraceId);
            IdentityValue(panel, 25, 804, "国度", identity.NationId);
            IdentityValue(panel, 274, 804, "出身", identity.BackgroundId);
            IdentityValue(panel, 25, 850, "职业", identity.ProfessionId);
        }

        private void DrawLevel(RectTransform parent)
        {
            var header = RectAt("等级与成长", parent, new Rect(23, 11, 496, 140));
            Label(header, new Rect(0, 0, 326, 57), character.DisplayName, 43, HeadingInk, bold: true);
            Label(header, new Rect(320, 5, 176, 48), $"等级  {character.CharacterLevel}", 29, Ink, TextAnchor.MiddleRight);
            var (earned, required) = character.Progression.GetLevelExperience();
            Label(header, new Rect(0, 59, 58, 34), "经验", 23, Muted);
            var track = Art(header, new Rect(66, 69, 247, 14), "meter-track", true).rectTransform;
            float fill = required > 0d ? Mathf.Clamp01((float)(earned / required)) : 1f;
            if (fill > 0f)
                Art(track, new Rect(2, 2, 243f * fill, 10), "meter-fill", true).color = new Color32(170, 120, 51, 255);
            Label(header, new Rect(319, 57, 177, 37), required > 0d ? $"{earned:0.##} / {required:0.##}" : "已满级",
                23, Ink, TextAnchor.MiddleRight);
            Label(header, new Rect(0, 98, 235, 33), $"累计经验  {character.Progression.TotalExperience:0.##}", 21, Muted);
            Label(header, new Rect(238, 98, 258, 33), $"未分配专注点  {character.AvailableFocusPoints}", 21,
                Muted, TextAnchor.MiddleRight);
            Art(header, new Rect(0, 139, 496, 3), "divider", true);
        }

        private Image BodyTab(string title, float y, bool injuries)
        {
            var face = Art(stage, new Rect(0, y, 51, 112), "resource-plate", true);
            face.gameObject.name = title + "竖签";
            Label(face.rectTransform, new Rect(6, 11, 39, 89), string.Join("\n", title.ToCharArray()),
                28, HeadingInk, TextAnchor.MiddleCenter);
            BindButton(face, () => SelectBodyTab(injuries));
            return face;
        }

        private static void BindButton(Graphic face, UnityEngine.Events.UnityAction click)
        {
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(click);
        }

        private void SelectBodyTab(bool injuries)
        {
            showingInjuries = injuries;
            equipmentPage.gameObject.SetActive(!injuries);
            injuriesPage.gameObject.SetActive(injuries);
            TintBodyTab(equipmentTab, !injuries);
            TintBodyTab(injuryTab, injuries);
        }

        private void TintBodyTab(Image tab, bool active)
        {
            tab.sprite = skin.GetSprite(active ? "navigation-selected" : "resource-plate");
            tab.color = active ? Color.white : new Color32(222, 213, 190, 215);
            var caption = tab.GetComponentInChildren<Text>();
            caption.color = active ? HeadingInk : Muted;
            caption.fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
        }

        internal static void DrawEquipment(RectTransform panel, CharacterDetails character, Sprite portrait,
            MenuSkinDataSO skin, Action<RectTransform, Rect, string> drawSlotLabel,
            Action<CharacterEquipmentSlot, Image, EquipmentItemDetails> bindSlot = null)
        {
            if (portrait)
            {
                var art = AddImage(RectAt("人物立绘", panel, new Rect(94, 4, 354, 511)), portrait, Color.white);
                art.preserveAspect = true;
            }

            for (int i = 0; i < Slots.Length; i++)
            {
                var (slot, label, key) = Slots[i];
                var item = character.Equipment.GetItem(slot);
                if (slot == CharacterEquipmentSlot.MainHand && character.Equipment.OffHandWeapon?.WeaponDefinition?.IsBow == true)
                {
                    label = "箭袋";
                    key = "quiver";
                }
                bool sharedSlot = item != null &&
                    ((slot == CharacterEquipmentSlot.OffHand && item == character.Equipment.GetItem(CharacterEquipmentSlot.MainHand)) ||
                     (slot == CharacterEquipmentSlot.Ring2 && item == character.Equipment.GetItem(CharacterEquipmentSlot.Ring1)));
                int x = i < 6 ? 18 : 452;
                int y = 4 + (i % 6) * 86;
                var cell = RectAt(label, panel, new Rect(x, y, 72, 55));
                var frame = AddImage(cell, skin.GetSprite("slot-frame"), Color.white, true);
                Sprite icon = sharedSlot ? skin.GetSprite("Icons/linked") : item?.Definition?.Sprite;
                if (!icon && item is WeaponItemDetails weapon)
                    icon = skin.GetSprite("Icons/" + weapon.WeaponDefinition.NormalAttackSpecialization.ToString().ToLowerInvariant());
                if (!icon && item is ShieldItemDetails) icon = skin.GetSprite("Icons/shield");
                if (!icon) icon = skin.GetSprite("Icons/" + key);
                if (icon)
                {
                    DrawItemIcon("物件", cell, new Rect(8, 3.5f, 56, 48), icon, item == null ? EmptySlot : Color.white);
                }
                drawSlotLabel(panel, new Rect(x - 4, y + 55, 80, 28), label);
                ItemTooltipTarget.Bind(frame, item);
                bindSlot?.Invoke(slot, frame, item);
            }
        }

        private void DrawInjuryParts(RectTransform panel)
        {
            Heading(panel, "部位伤势", 23, 0, 496);
            var figure = new Rect(132, 46, 278, 278f * 320f / 192f);
            Art(panel, figure, "injury-silhouette").preserveAspect = true;
            var meridians = Art(panel, figure, "injury-meridians");
            meridians.preserveAspect = true;
            meridians.enabled = meridians.sprite != null;

            var regions = new Dictionary<BodyPart, (CharacterInjuryRegionGraphic area, Image row)>();
            BodyPart? selected = null;
            void SelectPart(BodyPart part)
            {
                selected = selected == part ? null : (BodyPart?)part;
                foreach (var entry in regions)
                {
                    bool active = entry.Key == selected;
                    entry.Value.area.Select(active);
                    entry.Value.row.color = active ? new Color32(139, 101, 62, 22) : Color.clear;
                }
            }

            foreach (var injury in character.Injuries)
            {
                var part = injury.BodyPart;
                string name = BodyPartName(part);
                var area = RectAt(name + "定位", panel, figure).gameObject.AddComponent<CharacterInjuryRegionGraphic>();
                area.Configure(injury);
                BindButton(area, () => SelectPart(part));

                var position = CharacterInjuryLayout.Readout(part);
                var row = AddImage(RectAt(name + "伤势", panel, position), null, Color.clear);
                BindButton(row, () => SelectPart(part));
                regions.Add(part, (area, row));
                bool left = position.x < figure.x;
                float textX = left ? 0 : 39;
                var ink = injury.InjuryProgress > 0 || injury.InjuryStackCount > 0 ? new Color32(145, 47, 34, 255) : Muted;
                var icon = RectAt(name + "图标", row.rectTransform, new Rect(left ? 109 : 0, 10, 36, 36));
                var sprite = skin.GetSprite("Icons/injury-" + part.ToString().ToLowerInvariant());
                if (sprite) AddImage(icon, sprite, ink).preserveAspect = true;
                else icon.gameObject.AddComponent<CharacterInjuryRegionGraphic>().Configure(injury, asIcon: true);
                Label(row.rectTransform, new Rect(textX, 0, 58, 30), name, 23, HeadingInk, bold: true);
                Label(row.rectTransform, new Rect(textX + 57, 0, 48, 30), $"{injury.InjuryStackCount} 层", 19, ink, TextAnchor.MiddleRight);
                Label(row.rectTransform, new Rect(textX, 30, 105, 29), $"进度  {injury.InjuryProgress}", 20, ink);
            }
        }

        private void IdentityValue(RectTransform panel, int x, int y, string name, string value)
        {
            Label(panel, new Rect(x, y, 57, 39), name, 23, Muted);
            Label(panel, new Rect(x + 67, y, 178, 39), string.IsNullOrWhiteSpace(value) ? "—" : value,
                25, Ink);
        }

        private void DrawRadar()
        {
            var panel = Panel("六维属性", new Rect(606, 0, 593, 358));
            CharacterAttributes a = character.Attributes;
            var graph = RectAt("六维图", panel, new Rect(184, 84, 225, 218)).gameObject.AddComponent<CharacterRadarGraphic>();
            graph.raycastTarget = false;
            graph.SetScores(a);
            RadarLabel(panel, 219, 47, "力量", a.Strength);
            RadarLabel(panel, 395, 107, "灵巧", a.Dexterity);
            RadarLabel(panel, 395, 237, "智力", a.Intelligence);
            RadarLabel(panel, 219, 304, "体魄", a.Constitution);
            RadarLabel(panel, 45, 237, "感知", a.Perception);
            RadarLabel(panel, 45, 107, "意志", a.Willpower);
        }

        private void RadarLabel(RectTransform panel, int x, int y, string stat, int value) =>
            Label(panel, new Rect(x, y, 155, 36), $"{stat}  {value}", 25, Ink, TextAnchor.MiddleCenter);

        private void DrawStatus()
        {
            var panel = Panel("人物状态", new Rect(606, 374, 593, 541));
            status = new CharacterSheetScroll("人物状态列表", panel, new Rect(25, 70, 543, 448), skin);
            Meter("生命", character.CurrentHitPoints, character.MaxHitPoints, new Color32(187, 105, 90, 255));
            Meter("魔力", character.CurrentMana, character.MaxMana, new Color32(121, 162, 191, 255));
            Meter("耐力", character.CurrentStamina, character.MaxStamina, new Color32(157, 174, 108, 255));
            Meter("饱食", character.Hunger, character.MaxHunger, new Color32(207, 167, 95, 255));
            Meter("健康", character.Health, character.MaxHealth, new Color32(123, 179, 151, 255));
            Group(status, "战斗属性");
            Readout("行动状态", character.IsDead ? "死亡" : character.IsDown ? "倒地" : "可行动");
            Readout("每回合移动", $"{character.MovementCellsPerTurn} 格");
            Readout("物理攻击", Signed(character.PhysicalAttack));
            var gear = character.Equipment;
            var weapon = WeaponItemDetails.SelectNormalAttack(gear.MainHandWeapon, gear.OffHandWeapon)?.WeaponDefinition;
            string damage = "—";
            if (weapon)
            {
                long bonus = (long)character.PhysicalAttack + weapon.AttackDamageBonus +
                    character.Specializations.GetWeaponDamageBonus(weapon.NormalAttackSpecialization);
                damage = $"{weapon.AttackDiceCount}d{weapon.AttackDieSides}";
                if (bonus != 0) damage += bonus.ToString("+0;-0");
            }
            Readout("普攻基础伤害", damage);
            Readout("武器命中加值", weapon ? Signed(weapon.AccuracyModifier) : "—");
            Readout("法术强度", Signed(character.SpellPower));
            Readout("自身物防", Signed(character.PhysicalDefense));
            Readout("自身魔抗", Signed(character.MagicResistance));
            Readout("命中修正", Signed(character.AccuracyModifier));
            Readout("闪避修正", Signed(character.EvasionModifier));
            Readout("暴击率", $"{character.CriticalChancePercent:0.##}%");
            Readout("抗暴率", $"{character.CriticalResistancePercent:0.##}%");
            Readout("先攻加成", Signed(character.InitiativeBonus));
            Readout("韧性", $"{character.TenacityPercent}%");
            Readout("每回合恢复耐力", character.StaminaRecoveryPerTurn.ToString());
            Group(status, "装备防护");
            ProtectionRow("盾牌", gear.Shield?.CurrentProtection);
            foreach (var (slot, label, _) in Slots)
                if (slot is CharacterEquipmentSlot.Head or CharacterEquipmentSlot.Torso or CharacterEquipmentSlot.Hands or CharacterEquipmentSlot.Feet)
                    ProtectionRow(label, (gear.GetItem(slot) as ArmorItemDetails)?.CurrentProtection);
            status.Finish();
        }

        private void ProtectionRow(string name, ProtectionValues? protection)
        {
            Readout(name, protection is ProtectionValues value
                ? $"物防 {value.PhysicalResistance}　魔抗 {value.MagicResistance}" : "—");
        }

        private static string Signed(int value) => value > 0 ? "+" + value : value.ToString();

        private static string BodyPartName(BodyPart part) => part switch
        {
            BodyPart.Head => "头部", BodyPart.Torso => "躯干", BodyPart.Hands => "手部",
            BodyPart.Feet => "足部", BodyPart.Tail => "尾部", _ => part.ToString()
        };

        private void Meter(string name, int current, int max, Color tint)
        {
            float y = status.Reserve(47);
            Label(status.Content, new Rect(4, y, 88, 44), name, 26, Ink);
            var track = Art(status.Content, new Rect(102, y + 17, 241, 12), "meter-track", true).rectTransform;
            float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0;
            if (ratio > 0)
                Art(track, new Rect(2, 2, 237 * ratio, 8), "meter-fill", true).color = tint;
            Label(status.Content, new Rect(354, y, status.Width - 357, 44), $"{current} / {max}",
                25, Ink, TextAnchor.MiddleRight);
        }

        private void Readout(string name, string value)
        {
            float y = status.Reserve(43);
            Label(status.Content, new Rect(4, y, status.Width * .48f, 43), name, 24, Muted);
            Label(status.Content, new Rect(status.Width * .48f, y, status.Width * .52f - 3, 43), value,
                25, Ink, TextAnchor.MiddleRight);
        }

        private void Group(CharacterSheetScroll list, string title)
        {
            float y = list.Reserve(43);
            Label(list.Content, new Rect(4, y, 160, 42), title, 22, HeadingInk, bold: true);
            float x = title.Length * 23 + 17;
            Art(list.Content, new Rect(x, y + 24, list.Width - x - 4, 2), "divider", true);
        }

        private void DrawSpecializations()
        {
            var panel = Panel("专精", new Rect(1215, 0, 633, 474));
            specializations = new CharacterSheetScroll("专精列表", panel, new Rect(23, 71, 587, 380), skin);
            foreach (SpecializationGroup group in Enum.GetValues(typeof(SpecializationGroup)))
            {
                if (group == SpecializationGroup.None) continue;
                Group(specializations, GroupName(group));
                int column = 0;
                float y = 0;
                foreach (SpecializationId id in SpecializationRules.All)
                {
                    if (SpecializationRules.GetGroup(id) != group) continue;
                    if (column == 0) y = specializations.Reserve(65);
                    float width = (specializations.Width - 8) / 2;
                    var row = Art(specializations.Content, new Rect(column * (width + 8), y, width, 58), "item-row", true).rectTransform;
                    var icon = SpecializationIcon(id);
                    if (icon) AddImage(RectAt("图标", row, new Rect(8, 6, 46, 46)), icon, Color.white).preserveAspect = true;
                    int left = icon ? 64 : 16;
                    Label(row, new Rect(left, 2, width - left - 65, 53), SpecializationName(id), 25, Ink);
                    Label(row, new Rect(width - 80, 2, 66, 53), character.Specializations.GetLevel(id).ToString(),
                        25, HeadingInk, TextAnchor.MiddleRight, true);
                    column = 1 - column;
                }
            }
            specializations.Finish();
        }

        private Sprite SpecializationIcon(SpecializationId id) =>
            id == SpecializationId.None ? null : skin.GetSprite("Icons/" + id.ToString().ToLowerInvariant());

        internal static string GroupName(SpecializationGroup group) => group switch
        {
            SpecializationGroup.Physical => "武器", SpecializationGroup.Magic => "魔法", SpecializationGroup.Gathering => "采集",
            SpecializationGroup.Crafting => "制造", SpecializationGroup.Daily => "日常", _ => group.ToString()
        };

        internal static string SpecializationName(SpecializationId id) => id switch
        {
            SpecializationId.Sword => "剑术", SpecializationId.Spear => "矛术", SpecializationId.Shield => "盾牌",
            SpecializationId.Dagger => "匕首", SpecializationId.Hammer => "锤术", SpecializationId.Bow => "弓术",
            SpecializationId.Fire => "火焰", SpecializationId.Frost => "冰霜", SpecializationId.Light => "光明",
            SpecializationId.Shadow => "暗影", SpecializationId.Life => "生命", SpecializationId.Necromancy => "死灵",
            SpecializationId.Metal => "金属", SpecializationId.Corrosion => "腐蚀", SpecializationId.Logging => "砍伐",
            SpecializationId.Digging => "挖掘", SpecializationId.Harvesting => "取材", SpecializationId.Smithing => "锻造",
            SpecializationId.PotionMaking => "炼药", SpecializationId.ScrollCrafting => "卷轴制作",
            SpecializationId.Appraisal => "鉴定", SpecializationId.Cooking => "烹饪", SpecializationId.Trading => "交易",
            _ => id.ToString()
        };

        private void DrawTraits()
        {
            var panel = Panel("特性", new Rect(1215, 490, 633, 425));
            traits = new CharacterSheetScroll("特性列表", panel, new Rect(23, 69, 587, 334), skin);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            const float gap = 9f;
            float x = 0f;
            float rowHeight = 0f;
            foreach (var entry in character.Traits.Entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.TraitId) || !seen.Add(entry.TraitId)) continue;
                var chip = CreateTraitChip(entry);
                if (x > 0f && x + chip.rect.width > traits.Width)
                {
                    traits.Reserve(rowHeight + gap);
                    x = 0f;
                    rowHeight = 0f;
                }
                chip.anchoredPosition = new Vector2(x, -traits.Height);
                x += chip.rect.width + gap;
                rowHeight = Mathf.Max(rowHeight, chip.rect.height);
            }
            traits.Reserve(rowHeight);
            if (seen.Count == 0)
            {
                float y = traits.Reserve(49);
                Label(traits.Content, new Rect(5, y, traits.Width - 10, 48), "暂无特性", 24, Muted);
            }
            traits.Finish();
        }

        private RectTransform CreateTraitChip(CharacterTraits.Entry entry)
        {
            var definition = entry.Definition;
            string name = definition && !string.IsNullOrWhiteSpace(definition.DisplayName)
                ? definition.DisplayName : entry.TraitId;
            int tier = definition ? definition.QualityTier : -1;
            Color pigment = skin.GetTraitInk(tier);
            var frame = Art(traits.Content, new Rect(0, 0, 125, 54), "trait-chip", true);
            frame.color = Color.Lerp(Color.white, pigment, .58f);

            string mark = tier switch
            {
                < 0 => "?", 0 => "I", 1 => "II", 2 => "III", 3 => "IV", 4 => "V",
                _ => ((long)tier + 1).ToString()
            };
            var stamp = AddImage(RectAt("品质印", frame.rectTransform, new Rect(8, 10, 34, 34)),
                null, pigment).rectTransform;
            var rank = Label(stamp, new Rect(1, 0, 32, 34), mark, 21, new Color32(255, 241, 208, 255), TextAnchor.MiddleCenter);
            // The seal can grow for future, higher-numbered quality tiers.
            float stampWidth = Mathf.Max(34, Mathf.Ceil(rank.preferredWidth) + 10);
            stamp.sizeDelta = new Vector2(stampWidth, 34);
            rank.rectTransform.sizeDelta = stamp.sizeDelta;

            float nameX = stampWidth + 16;
            var label = Label(frame.rectTransform, new Rect(nameX, 0, 100, 54), name, 25, Ink);
            label.resizeTextForBestFit = false;
            float width = Mathf.Min(traits.Width, Mathf.Max(120, nameX + Mathf.Ceil(label.preferredWidth) + 13));
            label.rectTransform.sizeDelta = new Vector2(width - nameX - 10, 54);
            float height = Mathf.Max(54, Mathf.Ceil(label.preferredHeight) + 12);
            label.rectTransform.sizeDelta = new Vector2(label.rectTransform.rect.width, height);
            stamp.anchoredPosition = new Vector2(8, -(height - 34) * .5f);
            frame.rectTransform.sizeDelta = new Vector2(width, height);
            return frame.rectTransform;
        }
    }
}
