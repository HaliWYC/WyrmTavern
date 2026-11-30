using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WyrmTavern.Characters;
using WyrmTavern.Items;
using static WyrmTavern.UI.CharacterSheetView;

namespace WyrmTavern.UI
{
    public sealed class BackpackPageView : MonoBehaviour
    {
        private const float Width = 1848;
        private const float Height = 915;
        private const float Cell = 100;
        private static readonly Color32 Ink = new(60, 42, 30, 255);
        private static readonly Color32 Muted = new(99, 77, 56, 255);
        private static readonly Color32 RedInk = new(129, 49, 32, 255);
        private static readonly Color32 RuleInk = new(110, 78, 46, 100);
        private static readonly (ItemCategory? category, string title)[] Filters =
        {
            (null, "全部"), (ItemCategory.Equipment, "装备"), (ItemCategory.Supply, "补给品"),
            (ItemCategory.Material, "材料"), (ItemCategory.Tool, "工具"),
            (ItemCategory.Miscellaneous, "杂物"), (ItemCategory.CredentialAndRelic, "凭证与遗物")
        };

        private MenuSkinDataSO skin;
        private Font font;
        private Action<int> cycleCharacter;
        private CharacterDetails character;
        private Sprite portrait;
        private readonly Dictionary<CharacterEquipmentSlot, RectTransform> equipmentSlots = new();
        private RectTransform stage;
        private RectTransform carrier;
        private RectTransform grid;
        private RectTransform gridItems;
        private RectTransform lootPanel;
        private RectTransform lootBody;
        private Text sideTitle;
        private QuiverItemDetails openQuiver;
        private readonly Image[] tabs = new Image[Filters.Length];
        private CharacterSheetScroll lootList;
        private Text weight;
        private ItemCategory? filter;
        private ItemDetails selected;
        private ExpeditionPackSession session;

        private ItemDetails dragItem;
        private bool dragFromPack;
        private CharacterEquipmentSlot? dragWornSlot;
        private int dragTurns;
        private bool dragFlipped;
        private int dragPointer;
        private Camera dragCamera;
        private CanvasGroup sourceGraphic;
        private Vector2 lastPointer;
        private Vector2 grip;
        private RectTransform ghost;
        private Image footprint;

        public static BackpackPageView Create(RectTransform parent, CharacterDetails character, Font font,
            Sprite portrait = null, Action<int> cycleCharacter = null)
        {
            var root = RectAt("Backpack page", parent, new Rect());
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var page = root.gameObject.AddComponent<BackpackPageView>();
            page.skin = MenuSkinDataSO.Load();
            page.font = page.skin.InkFont ? page.skin.InkFont : font;
            page.cycleCharacter = cycleCharacter;
            page.Build();
            page.Refresh(character, portrait);
            return page;
        }

        public void Refresh(CharacterDetails next, Sprite portrait = null)
        {
            if (character != next)
            {
                selected = null;
                openQuiver = null;
                filter = null;
            }
            character = next;
            this.portrait = portrait;
            session = GameManager.IsInitialized ? GameManager.Instance.BackpackSession : null;
            RedrawCarrier();
            RedrawContents();
        }

        private void Build()
        {
            stage = RectAt("Backpack body", (RectTransform)transform, new Rect(0, 0, Width, Height));
            stage.anchorMin = stage.anchorMax = stage.pivot = Vector2.one * .5f;
            stage.anchoredPosition = Vector2.zero;
            OnRectTransformDimensionsChange();
            carrier = Face("Carrier", stage, new Rect(0, 0, 542, Height), "panel-frame").rectTransform;
            var pack = Face("Backpack panel", stage, new Rect(562, 0, Width - 562, Height), "panel-frame").rectTransform;
            Label(pack, new Rect(30, 20, 340, 59), "随身背包", 39, Ink, bold: true);
            Label(pack, new Rect(677, 26, 162, 42), $"{CharacterBackpack.Columns} × {CharacterBackpack.Rows}", 25,
                Muted, TextAnchor.MiddleRight);
            for (int i = 0; i < Filters.Length; i++)
            {
                var (category, title) = Filters[i];
                var tab = Face("Filter " + (category?.ToString() ?? "all"), pack, new Rect(29 + i * 178, 93, 165, 53), "item-row");
                Label(tab.rectTransform, new Rect(4, 0, 157, 52), title, 25, Ink, TextAnchor.MiddleCenter);
                BindButton(tab, () =>
                {
                    filter = category;
                    selected = null;
                    openQuiver = null;
                    RedrawContents();
                });
                tabs[i] = tab;
            }
            float gw = CharacterBackpack.Columns * Cell, gh = CharacterBackpack.Rows * Cell;
            Face("Pack border", pack, new Rect(24, 173, gw + 12, gh + 12), "slot-frame");
            grid = RectAt("Pack grid", pack, new Rect(30, 179, gw, gh));
            AddImage(grid, null, new Color32(242, 220, 175, 192));
            grid.gameObject.AddComponent<RectMask2D>();
            for (int x = 1; x < CharacterBackpack.Columns; x++)
                AddImage(RectAt("Column", grid, new Rect(x * Cell - 1, 0, 2, gh)), null, RuleInk);
            for (int y = 1; y < CharacterBackpack.Rows; y++)
                AddImage(RectAt("Row", grid, new Rect(0, y * Cell - 1, gw, 2)), null, RuleInk);
            gridItems = RectAt("Packed goods", grid, new Rect(0, 0, gw, gh));
            lootPanel = Face("Loot area", pack, new Rect(861, 173, 395, gh + 12), "panel-frame").rectTransform;
            sideTitle = Label(lootPanel, new Rect(23, 16, 348, 55), "战利品", 32, Ink, bold: true);
            Line(lootPanel, 23, 80, 348);
            lootBody = RectAt("Loot contents", lootPanel, new Rect(0, 82, 395, gh - 72));
            Line(pack, 29, 819, 1227);
            weight = Label(pack, new Rect(30, 832, 1224, 57), "", 32, Ink, TextAnchor.MiddleRight, true);
            weight.name = "Pack weight";
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!stage) return;
            var size = ((RectTransform)transform).rect.size;
            stage.localScale = Vector3.one * Mathf.Max(0f, Mathf.Min(size.x / Width, size.y / Height));
        }

        private void RedrawCarrier()
        {
            equipmentSlots.Clear();
            Clear(carrier);
            if (character == null) return;
            if (cycleCharacter != null && session != null && session.Members.Count > 1)
            {
                Arrow(25, "‹", "Previous carrier", -1);
                Arrow(458, "›", "Next carrier", 1);
            }
            Label(carrier, new Rect(92, 25, 358, 58), character.DisplayName, 37, Ink, TextAnchor.MiddleCenter, true);
            Line(carrier, 25, 103, 492);
            Label(carrier, new Rect(27, 121, 180, 44), "穿戴", 29, Ink, bold: true);
            var doll = RectAt("Equipped items", carrier, new Rect(0, 183, 542, 520));
            DrawEquipment(doll, character, portrait, skin, (parent, rect, value) =>
                Label(parent, rect, value, 22, Ink, TextAnchor.MiddleCenter), BindEquipmentSlot);
            Line(carrier, 25, 731, 492);
            Label(carrier, new Rect(29, 758, 192, 47), "角色等级", 24, Muted);
            Label(carrier, new Rect(239, 758, 267, 47), character.CharacterLevel.ToString(), 28, Ink, TextAnchor.MiddleRight);
            Label(carrier, new Rect(29, 817, 192, 47), "体魄", 24, Muted);
            Label(carrier, new Rect(239, 817, 267, 47), character.Attributes.Constitution.ToString(), 28, Ink, TextAnchor.MiddleRight);
        }

        private void BindEquipmentSlot(CharacterEquipmentSlot slot, Image frame, EquipmentItemDetails item)
        {
            frame.name = "Equipment slot " + slot;
            equipmentSlots.Add(slot, frame.rectTransform);
            if (item == null) return;
            frame.raycastTarget = true;
            if (item is QuiverItemDetails quiver)
                BindButton(frame, () => ShowQuiver(quiver));
            frame.gameObject.AddComponent<BackpackItemHandle>().Bind(this, item, slot: slot);
        }

        private void Arrow(float x, string mark, string name, int direction)
        {
            var face = Face(name, carrier, new Rect(x, 27, 59, 55), "resource-plate");
            Label(face.rectTransform, new Rect(0, -1, 59, 55), mark, 36, Ink, TextAnchor.MiddleCenter);
            BindButton(face, () => cycleCharacter(direction));
        }

        private void RedrawContents()
        {
            CancelDrag();
            float scroll = lootList?.Scroll.verticalNormalizedPosition ?? 1f;
            Clear(gridItems);
            Clear(lootBody);
            lootList = null;
            for (int i = 0; i < Filters.Length; i++)
                tabs[i].sprite = skin.GetSprite(Filters[i].category == filter ? "navigation-selected" : "item-row");
            if (character == null)
            {
                weight.text = "";
                return;
            }
            weight.text = $"负重　{Kilograms(character.CarriedWeightGrams)} / {Kilograms(character.NormalCarryWeightGrams)} kg";
            weight.color = character.CarriedWeightGrams > character.NormalCarryWeightGrams ? RedInk : Ink;
            if (selected != null && character.Backpack.Find(selected.InstanceId)?.Item != selected)
                selected = null;
            foreach (var entry in character.Backpack.Entries)
                DrawPackedItem(entry);
            if (openQuiver != null && openQuiver != character.Equipment.Quiver && character.Backpack.Find(openQuiver.InstanceId)?.Item != openQuiver)
                openQuiver = null;
            sideTitle.text = openQuiver == null ? "战利品" : $"箭袋　{openQuiver.Count} / {openQuiver.Capacity}";
            if (openQuiver != null) DrawQuiver(openQuiver);
            else DrawLoot(scroll);
        }

        private void DrawPackedItem(CharacterBackpack.Entry entry)
        {
            var item = entry.Item;
            if (filter.HasValue && item.Definition?.Category != filter.Value) return;
            Vector2Int size = item.GetOccupiedSize(entry.QuarterTurns);
            var box = new Rect(entry.Cell.x * Cell + 2, entry.Cell.y * Cell + 2, size.x * Cell - 4, size.y * Cell - 4);
            var face = Face("Packed " + item.InstanceId, gridItems, box, item == selected ? "navigation-selected" : "item-row");
            ItemArt(face.rectTransform, item, box.size, entry.QuarterTurns, entry.Flipped);
            ItemTooltipTarget.Bind(face, item, entry.QuarterTurns);
            BindButton(face, () => { selected = item; ShowQuiver(item as QuiverItemDetails); });
            face.gameObject.AddComponent<BackpackItemHandle>().Bind(this, item, entry);
        }

        private void ShowQuiver(QuiverItemDetails quiver)
        {
            openQuiver = quiver;
            RedrawContents();
        }

        private void DrawQuiver(QuiverItemDetails quiver)
        {
            var equipment = character.Equipment;
            float height = lootBody.rect.height;
            var list = new CharacterSheetScroll("Quiver list", lootBody, new Rect(15, 11, 364, height - 86), skin);
            var loose = character.Backpack.Entries.Select(entry => entry.Item).ToList();
            var types = quiver.LoadedArrows.Concat(loose).Select(item => item.Definition).OfType<ArrowDefinitionDataSO>()
                .Distinct().OrderBy(type => type.DefinitionId, StringComparer.Ordinal);
            foreach (var type in types)
            {
                int count = quiver.CountOf(type);
                var spare = loose.FirstOrDefault(item => item.Definition == type);
                float width = list.Width - 2;
                var row = Face("Arrows " + type.DefinitionId, list.Content, new Rect(1, list.Reserve(138), width, 130), "item-row").rectTransform;
                if (type.Sprite) DrawItemIcon("Arrow", row, new Rect(7, 7, 39, 63), type.Sprite, Color.white);
                Label(row, new Rect(51, 5, width - 59, 31), type.DisplayName, 24, Ink, bold: true);
                Label(row, new Rect(51, 37, width - 59, 28), $"袋内 {count}　背包 {loose.Count(item => item.Definition == type)}", 19, Muted);
                var arrowInfo = AddImage(RectAt("Arrow information", row, new Rect(0, 0, width, 72)), null, Color.clear);
                arrowInfo.canvasRenderer.cullTransparentMesh = false;
                ItemTooltipTarget.Bind(arrowInfo, quiver.PeekArrow(type.DefinitionId) ?? spare);
                bool current = quiver.SelectedArrow == type;
                float buttonWidth = (width - 32) / 3;
                QuiverButton(row, 8, 77, buttonWidth, current ? "已选" : "选用", !current && count > 0 && !character.IsBattlePreparationLocked,
                    () => equipment.TrySelectArrow(type, quiver));
                QuiverButton(row, 16 + buttonWidth, 77, buttonWidth, "装一支", equipment.CanLoadArrow(spare, quiver),
                    () => equipment.TryLoadArrow(spare, quiver));
                QuiverButton(row, 24 + 2 * buttonWidth, 77, buttonWidth, "取一支", equipment.CanUnloadArrow(type, quiver),
                    () => equipment.TryUnloadArrow(type, quiver));
            }
            if (list.Height == 0)
                Label(list.Content, new Rect(8, list.Reserve(46), list.Width - 16, 46), "暂无箭矢", 24, Muted, TextAnchor.MiddleCenter);
            list.Finish();
            var back = Face("Back to loot", lootBody, new Rect(22, height - 60, 347, 54), "resource-plate");
            Label(back.rectTransform, new Rect(4, 0, 339, 54), "返回战利品", 24, Ink, TextAnchor.MiddleCenter);
            BindButton(back, () => ShowQuiver(null));
        }

        private void QuiverButton(RectTransform row, float x, float y, float width, string caption, bool available, Func<bool> action)
        {
            var face = Face(caption, row, new Rect(x, y, width, 44), "resource-plate");
            Label(face.rectTransform, new Rect(2, 0, width - 4, 44), caption, 20, available ? Ink : Muted, TextAnchor.MiddleCenter);
            BindButton(face, () => { if (action()) RedrawContents(); });
            face.GetComponent<Button>().interactable = available;
        }

        private void DrawLoot(float scroll)
        {
            float height = lootBody.rect.height;
            if (selected != null)
            {
                var footer = Face("Return item", lootBody, new Rect(22, height - 60, 347, 54), "resource-plate");
                Label(footer.rectTransform, new Rect(8, 0, 331, 53), "放回 · " + selected.DisplayName, 24,
                    RedInk, TextAnchor.MiddleCenter);
                BindButton(footer, () =>
                {
                    if (session?.TryReturn(character, selected) == true)
                    {
                        selected = null;
                        RedrawContents();
                    }
                });
                height -= 68;
            }
            if (session == null || session.Loot.Count == 0)
            {
                Label(lootBody, new Rect(20, 30, 350, 45), "暂无战利品", 23, Muted, TextAnchor.MiddleCenter);
                return;
            }
            lootList = new CharacterSheetScroll("Loot list", lootBody, new Rect(15, 11, 364, height - 22), skin);
            // Display like items together, while always transferring the particular instance shown on the card.
            var groups = new Dictionary<(ItemDefinitionDataSO, ItemQuality, int), List<ItemDetails>>();
            foreach (var item in session.Loot)
            {
                var key = (item.Definition, item.Quality, item.QualityScore);
                if (!groups.TryGetValue(key, out var goods))
                    groups.Add(key, goods = new List<ItemDetails>());
                goods.Add(item);
            }
            foreach (var goods in groups.Values) LootCard(goods[0], goods.Count);
            lootList.Finish();
            lootList.Scroll.verticalNormalizedPosition = scroll;
        }

        private void LootCard(ItemDetails item, int count)
        {
            float w = lootList.Width - 2;
            var face = Face("Loot " + item.DefinitionId, lootList.Content, new Rect(1, lootList.Reserve(90), w, 82), "item-row");
            ItemTooltipTarget.Bind(face, item);
            var sprite = item.Definition?.Sprite;
            if (sprite) DrawItemIcon("Goods", face.rectTransform, new Rect(7, 7, 61, 68), sprite, Color.white);
            Label(face.rectTransform, new Rect(77, 5, w - 150, 37), item.DisplayName, 23, Ink, bold: true);
            Label(face.rectTransform, new Rect(77, 44, w - 150, 27), $"{Kilograms(item.WeightGrams)} kg　×{count}", 19, Muted);
            Label(face.rectTransform, new Rect(w - 68, 10, 56, 60), "装入", 21, RedInk, TextAnchor.MiddleCenter, true);
            BindButton(face, () =>
            {
                if (session.TryTake(character, item)) AfterTake(item);
            });
            face.gameObject.AddComponent<BackpackItemHandle>().Bind(this, item);
        }

        private void AfterTake(ItemDetails item)
        {
            if (item != null && filter.HasValue && item.Definition?.Category != filter.Value) filter = null;
            selected = item;
            RedrawContents();
        }

        private void ItemArt(RectTransform parent, ItemDetails item, Vector2 bounds, int turns, bool flipped)
        {
            var sprite = item.Definition?.Sprite;
            if (!sprite)
            {
                Label(parent, new Rect(5, 3, bounds.x - 10, bounds.y - 6), item.DisplayName, 21, Ink, TextAnchor.MiddleCenter);
                return;
            }
            var art = RectAt("Item art", parent, new Rect());
            bool sideways = (turns & 1) != 0;
            var size = (sideways ? new Vector2(bounds.y, bounds.x) : bounds) - Vector2.one * 10;
            var image = AddImage(art, sprite, Color.white);
            ItemIconLayout.Fit(image, new Rect((bounds - size) * .5f, size));
            art.localRotation = Quaternion.Euler(0f, 0f, -90f * turns);
            // At odd quarter turns the sprite's local Y axis runs across the screen.
            art.localScale = new Vector3(flipped && !sideways ? -1f : 1f, flipped && sideways ? -1f : 1f, 1f);
        }

        internal void BeginDrag(ItemDetails item, CharacterBackpack.Entry entry, CharacterEquipmentSlot? wornSlot,
            RectTransform source, PointerEventData e)
        {
            if (dragItem != null || !isActiveAndEnabled) return;
            ItemTooltipView.Hide(source.GetComponent<ItemTooltipTarget>());
            dragItem = item;
            dragFromPack = entry != null;
            dragWornSlot = wornSlot;
            dragTurns = entry?.QuarterTurns ?? 0;
            dragFlipped = entry?.Flipped ?? false;
            dragPointer = e.pointerId;
            dragCamera = e.pressEventCamera;
            Vector2 point = TopLeftPoint(source, e.pressPosition, dragCamera);
            grip = dragFromPack ? new Vector2(Mathf.Clamp01(point.x / source.rect.width), Mathf.Clamp01(point.y / source.rect.height))
                : Vector2.one * .5f;
            lastPointer = e.position;
            Transform hide = wornSlot.HasValue ? source.Find("物件") : dragFromPack ? source : null;
            if (hide)
            {
                if (!hide.TryGetComponent(out sourceGraphic)) sourceGraphic = hide.gameObject.AddComponent<CanvasGroup>();
                sourceGraphic.alpha = 0f;
            }
            footprint = AddImage(RectAt("Landing cells", grid, new Rect()), null, Color.clear);
            ghost = RectAt("Carried goods", stage, new Rect());
            ShowGhost();
        }

        internal void Drag(PointerEventData e)
        {
            if (dragItem == null || dragPointer != e.pointerId) return;
            lastPointer = e.position;
            ShowGhost();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (dragItem == null || keyboard == null) return;
            int turn = (keyboard.rKey.wasPressedThisFrame ? 1 : 0) - (keyboard.qKey.wasPressedThisFrame ? 1 : 0);
            bool mirror = keyboard.fKey.wasPressedThisFrame;
            if (turn == 0 && !mirror) return;
            if (turn != 0)
            {
                grip = turn > 0 ? new Vector2(1f - grip.y, grip.x) : new Vector2(grip.y, 1f - grip.x);
                dragTurns = (dragTurns + (dragFlipped ? -turn : turn)) & 3;
            }
            if (mirror)
            {
                grip.x = 1f - grip.x;
                dragFlipped = !dragFlipped;
            }
            Clear(ghost);
            ShowGhost();
        }

        private Vector2Int DropCell(Vector2 position)
        {
            var size = (Vector2)dragItem.GetOccupiedSize(dragTurns) * Cell;
            Vector2 origin = (TopLeftPoint(grid, position, dragCamera) - Vector2.Scale(grip, size)) / Cell;
            return new Vector2Int(Mathf.RoundToInt(origin.x), Mathf.RoundToInt(origin.y));
        }

        private CharacterEquipmentSlot? EquipmentSlotAt(Vector2 position)
        {
            foreach (var pair in equipmentSlots)
                if (RectTransformUtility.RectangleContainsScreenPoint(pair.Value, position, dragCamera))
                    return pair.Key;
            return null;
        }

        private CharacterBackpack.Entry SwapTargetAt(Vector2 position)
        {
            bool loadingArrow = dragFromPack && dragItem?.Definition is ArrowDefinitionDataSO;
            if (!dragWornSlot.HasValue && !loadingArrow) return null;
            var cell = Vector2Int.FloorToInt(TopLeftPoint(grid, position, dragCamera) / Cell);
            foreach (var entry in character.Backpack.Entries)
                if ((!loadingArrow || entry.Item is QuiverItemDetails) && entry.Cells.Contains(cell) &&
                    (!filter.HasValue || entry.Item.Definition?.Category == filter))
                    return entry;
            return null;
        }

        private bool LoadInto(QuiverItemDetails quiver, bool commit) => commit
            ? character.Equipment.TryLoadArrow(dragItem, quiver)
            : character.Equipment.CanLoadArrow(dragItem, quiver);

        private bool PlaceInEquipmentSlot(CharacterEquipmentSlot slot, bool commit)
        {
            if (!dragFromPack) return false;
            if (dragItem.Definition is ArrowDefinitionDataSO && character.Equipment.GetItem(slot) is QuiverItemDetails quiver)
                return LoadInto(quiver, commit);
            if (!(dragItem is EquipmentItemDetails gear)) return false;
            return commit ? character.Equipment.TryEquipFromBackpack(slot, gear) : character.Equipment.CanEquipFromBackpack(slot, gear);
        }

        private bool PlaceInPack(Vector2Int cell, ItemDetails swapTarget, bool commit)
        {
            if (dragFromPack && dragItem.Definition is ArrowDefinitionDataSO && swapTarget is QuiverItemDetails quiver)
                return LoadInto(quiver, commit);
            if (dragWornSlot is CharacterEquipmentSlot slot && dragItem is EquipmentItemDetails worn)
                return commit
                    ? character.Equipment.TryMoveToBackpack(slot, worn, cell, dragTurns, dragFlipped, swapTarget)
                    : character.Equipment.CanMoveToBackpack(slot, worn, cell, dragTurns, dragFlipped, swapTarget);
            if (!commit) return character.Backpack.CanPlace(dragItem, cell, dragTurns);
            return dragFromPack
                ? character.Backpack.TryPlace(dragItem, cell, dragTurns, dragFlipped)
                : session.TryTake(character, dragItem, cell, dragTurns, dragFlipped);
        }

        private void ShowGhost()
        {
            var slot = EquipmentSlotAt(lastPointer);
            bool overGrid = RectTransformUtility.RectangleContainsScreenPoint(grid, lastPointer, dragCamera);
            var swap = overGrid ? SwapTargetAt(lastPointer) : null;
            Vector2 size = (Vector2)dragItem.GetOccupiedSize(dragTurns) * Cell;
            // A compact icon beside the cursor keeps the slot or swap target visible.
            bool compact = slot.HasValue || swap != null;
            var point = TopLeftPoint(stage, lastPointer, dragCamera) +
                (compact ? new Vector2(13, 8) : -Vector2.Scale(grip, size));
            ghost.anchoredPosition = new Vector2(point.x, -point.y);
            ghost.localScale = Vector3.one * (compact ? 48f / Mathf.Max(size.x, size.y) : 1f);
            ghost.sizeDelta = size;
            if (ghost.childCount == 0 || !ghost.GetChild(ghost.childCount - 1).gameObject.activeSelf)
                ItemArt(ghost, dragItem, size, dragTurns, dragFlipped);

            if (slot.HasValue && slot != dragWornSlot)
            {
                var frame = equipmentSlots[slot.Value];
                Highlight(frame, Vector2.zero, frame.rect.size, PlaceInEquipmentSlot(slot.Value, false));
            }
            else if (overGrid)
            {
                var cell = DropCell(lastPointer);
                var bounds = swap?.Cells ?? new RectInt(cell, dragItem.GetOccupiedSize(dragTurns));
                Highlight(grid, (Vector2)bounds.position * Cell, (Vector2)bounds.size * Cell,
                    PlaceInPack(cell, swap?.Item, false));
            }
            else footprint.enabled = false;
        }

        private void Highlight(RectTransform parent, Vector2 origin, Vector2 size, bool valid)
        {
            footprint.enabled = true;
            var rect = footprint.rectTransform;
            if (rect.parent != parent) rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(origin.x, -origin.y);
            rect.sizeDelta = size;
            footprint.color = valid
                ? new Color32(85, 118, 64, 100) : new Color32(158, 58, 42, 110);
        }

        internal void Drop(PointerEventData e)
        {
            if (dragItem == null || dragPointer != e.pointerId) return;
            ItemDetails item = dragItem;
            var slot = EquipmentSlotAt(e.position);
            if (slot.HasValue)
            {
                var previous = character.Equipment.GetItem(slot.Value);
                if (PlaceInEquipmentSlot(slot.Value, true))
                {
                    if (item.Definition is ArrowDefinitionDataSO)
                    {
                        selected = null;
                        ShowQuiver((QuiverItemDetails)previous);
                        return;
                    }
                    RedrawCarrier();
                    AfterTake(previous);
                    return;
                }
            }
            if (RectTransformUtility.RectangleContainsScreenPoint(grid, e.position, dragCamera))
            {
                var target = SwapTargetAt(e.position)?.Item;
                if (PlaceInPack(DropCell(e.position), target, true))
                {
                    if (dragFromPack && target is QuiverItemDetails quiver && item.Definition is ArrowDefinitionDataSO)
                    {
                        selected = null;
                        ShowQuiver(quiver);
                        return;
                    }
                    if (dragWornSlot.HasValue) RedrawCarrier();
                    AfterTake(item);
                    return;
                }
            }
            else if (openQuiver == null && dragFromPack && RectTransformUtility.RectangleContainsScreenPoint(lootPanel, e.position, dragCamera))
            {
                if (session?.TryReturn(character, item) == true)
                {
                    selected = null;
                    RedrawContents();
                    return;
                }
            }
            CancelDrag();
        }

        private void OnDisable() => CancelDrag();

        private void CancelDrag()
        {
            dragItem = null;
            dragWornSlot = null;
            if (sourceGraphic) sourceGraphic.alpha = 1f;
            sourceGraphic = null;
            if (ghost) Dispose(ghost.gameObject);
            if (footprint) Dispose(footprint.gameObject);
            ghost = null;
            footprint = null;
        }

        private static Vector2 TopLeftPoint(RectTransform rect, Vector2 screen, Camera camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, camera, out Vector2 local);
            return new Vector2(local.x - rect.rect.xMin, rect.rect.yMax - local.y);
        }

        private static string Kilograms(long grams) =>
            (grams / 1000m).ToString("0.###", CultureInfo.InvariantCulture);

        private static void Clear(Transform holder)
        {
            for (int i = holder.childCount - 1; i >= 0; i--)
                Dispose(holder.GetChild(i).gameObject);
        }

        private static void Dispose(GameObject child)
        {
            child.SetActive(false);
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        private void Line(RectTransform parent, float x, float y, float width) =>
            Face("Divider", parent, new Rect(x, y, width, 3), "divider");

        private Image Face(string name, RectTransform parent, Rect bounds, string sprite) =>
            AddImage(RectAt(name, parent, bounds), skin.GetSprite(sprite), Color.white, true);

        private Text Label(RectTransform parent, Rect rect, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            var text = RectAt(value, parent, rect).gameObject.AddComponent<Text>();
            text.text = value;
            text.font = font;
            text.material = skin.InkMaterial;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(18, size);
            text.resizeTextMaxSize = size;
            return text;
        }

        private static void BindButton(Image face, UnityAction action)
        {
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
        }
    }
}
