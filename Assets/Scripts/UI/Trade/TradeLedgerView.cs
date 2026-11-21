using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace WyrmTavern.FerryLanding
{
    internal sealed class TradeLedgerView
    {
        public readonly struct Line
        {
            public string Name { get; }
            public bool FromGuest { get; }
            public int Gold { get; }

            public Line(string name, bool fromGuest, int gold)
            {
                Name = name;
                FromGuest = fromGuest;
                Gold = gold;
            }
        }

        private enum DragTarget { None, Paper, Scrollbar }

        private const float RowHeight = 18f;
        private static readonly Vector2 PanelSize = new Vector2(270f, 320f);
        private static readonly Vector2 ListSize = new Vector2(199f, 91f);
        private static readonly Rect Header = new Rect(32f, 31f, 205f, 32f);
        private static readonly Rect CloseButton = new Rect(207f, 36f, 29f, 24f);
        private static readonly Rect ListArea = new Rect(35f, 145f, ListSize.x, ListSize.y);
        private static readonly Rect TrackArea = new Rect(191f, 0f, 8f, ListSize.y);
        private static readonly Rect ConfirmButton = new Rect(168f, 243f, 67f, 26f);
        private static readonly Color Ink = new Color32(58, 35, 20, 255);
        private static readonly Color LightInk = new Color32(81, 51, 31, 255);
        private static readonly Color Expense = new Color32(120, 24, 26, 255);
        private static readonly Color Income = new Color32(32, 87, 48, 255);
        private static readonly Color ButtonInk = new Color32(250, 225, 174, 255);
        private static readonly Color DisabledWood = new Color32(153, 138, 120, 255);

        private readonly Vector2 designSize;
        private readonly Font inkFont;
        private readonly RectTransform panel;
        private readonly RawImage confirmPlate;
        private readonly Text guestName;
        private readonly Text guestBudget;
        private readonly Text guestCategory;
        private readonly Text emptyList;
        private readonly Text netAmount;
        private readonly Text dealStatus;
        private readonly ScrollRect scroll;
        private readonly Scrollbar scrollbar;
        private readonly RectTransform content;
        private readonly List<LedgerRow> rows = new List<LedgerRow>();
        private readonly List<Line> displayedLines = new List<Line>();
        private readonly List<FontSize> textSizes = new List<FontSize>();

        private Vector2 position = new Vector2(12f, 12f);
        private Vector2 dragOffset;
        private DragTarget dragTarget;
        private float fittedScale = 1f;
        private bool guestVisible;
        private bool canConfirm;
        private bool canScroll;

        public bool IsOpen { get; private set; } = true;
        public event Action Confirmed;

        private sealed class LedgerRow
        {
            public RectTransform Rect { get; }
            public Text Ownership { get; }
            public Text Name { get; }
            public Text Price { get; }

            public LedgerRow(RectTransform rect, Text ownership, Text name, Text price)
            {
                Rect = rect;
                Ownership = ownership;
                Name = name;
                Price = price;
            }
        }

        private readonly struct FontSize
        {
            public Text Text { get; }
            public int Normal { get; }
            public int Minimum { get; }

            public FontSize(Text text, int normal, int minimum)
            {
                Text = text;
                Normal = normal;
                Minimum = minimum;
            }
        }

        public TradeLedgerView(RectTransform frame, Vector2 designSize, Font inkFont,
            Font buttonFont, Texture2D parchment, Texture2D woodButton)
        {
            this.designSize = designSize;
            this.inkFont = inkFont;
            var paper = Graphic<RawImage>("Trade Ledger", frame, Bounds, designSize);
            paper.texture = parchment;
            panel = paper.rectTransform;

            Label("Ledger Header", panel, Header, PanelSize, "交易清单", 20, Ink, bold: true);
            Button("Close Ledger", CloseButton, "×", buttonFont, woodButton, 21);
            guestName = Label("Ledger Guest Name", panel, new Rect(35f, 57f, 200f, 24f),
                PanelSize, "", 17, Ink, bold: true, minimum: 12);
            guestBudget = Label("Ledger Guest Budget", panel, new Rect(35f, 82f, 200f, 18f),
                PanelSize, "", 13, Ink, minimum: 9);
            guestCategory = Label("Ledger Wanted Category", panel, new Rect(35f, 101f, 200f, 18f),
                PanelSize, "", 13, Ink, minimum: 9);
            Rule(122f);
            Label("Ledger Goods Heading", panel, new Rect(35f, 125f, 138f, 18f),
                PanelSize, "柜台物品", 12, LightInk);
            Label("Ledger Gold Heading", panel, new Rect(171f, 125f, 48f, 18f),
                PanelSize, "金币", 12, LightInk, TextAnchor.MiddleRight);

            scroll = Component<ScrollRect>("Ledger Entries", panel, ListArea, PanelSize);
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.inertia = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Component<RectMask2D>("Ledger Viewport", scroll.transform,
                new Rect(0f, 0f, 187f, ListSize.y), ListSize);
            scroll.viewport = viewport.rectTransform;
            content = NewRect("Ledger Lines", scroll.viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1f);
            scroll.content = content;
            scrollbar = MakeScrollbar(scroll.transform);
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            emptyList = Label("Ledger Empty", scroll.viewport, new Rect(0f, 9f, 187f, 26f),
                new Vector2(187f, ListSize.y), "台面上没有待交易物品", 12, LightInk);

            Rule(240f);
            netAmount = Label("Trade Net Amount", panel, new Rect(35f, 243f, 130f, 26f),
                PanelSize, "", 15, Ink, bold: true, minimum: 9);
            confirmPlate = Button("Confirm Trade", ConfirmButton, "成交", buttonFont, woodButton, 15);
            dealStatus = Label("Trade Status", panel, new Rect(35f, 269f, 200f, 16f),
                PanelSize, "", 11, LightInk, minimum: 8);

            SetDeal(Array.Empty<Line>(), 0, false, "");
            LayoutLines();
            UpdateVisibility();
        }

        public void SetGuest(string name, int budget, string wantedCategory)
        {
            guestName.text = name;
            guestBudget.text = $"客人预算   {Coins(budget)} 金币";
            guestCategory.text = $"求购   {wantedCategory}";
        }

        public void SetDeal(IReadOnlyList<Line> lines, long netGold, bool canConfirm, string status,
            long? lastSettledGold = null)
        {
            this.canConfirm = canConfirm;
            bool showReceipt = lines.Count == 0 && lastSettledGold.HasValue;
            long amount = showReceipt ? lastSettledGold.Value : netGold;
            string receipt = showReceipt ? "已" : "";
            if (amount < 0)
            {
                netAmount.text = $"{receipt}支出  {Coins(amount)} 金币";
                netAmount.color = Expense;
            }
            else if (amount > 0)
            {
                netAmount.text = $"{receipt}收入  +{Coins(amount)} 金币";
                netAmount.color = Income;
            }
            else
            {
                netAmount.text = showReceipt ? "已结算  0 金币" : "净额  0 金币";
                netAmount.color = Ink;
            }
            dealStatus.text = status;
            confirmPlate.color = canConfirm ? Color.white : DisabledWood;
            UpdateLines(lines);
        }

        public void Fit(float scale)
        {
            if (Mathf.Approximately(scale, fittedScale)) return;
            fittedScale = scale;
            foreach (FontSize textSize in textSizes) AdjustFontSize(textSize);
            LayoutLines();
        }

        public void Open()
        {
            IsOpen = true;
            UpdateVisibility();
        }

        public void Close()
        {
            IsOpen = false;
            UpdateVisibility();
        }

        public void SetGuestVisible(bool visible)
        {
            if (guestVisible == visible) return;
            guestVisible = visible;
            UpdateVisibility();
        }

        public void CancelPointer() => dragTarget = DragTarget.None;

        public bool Covers(Vector2 point) => panel.gameObject.activeInHierarchy && Bounds.Contains(point);

        public bool HandlePointer(Vector2 point, bool inFrame, bool pressed, bool down, float wheel)
        {
            if (!panel.gameObject.activeSelf) return false;
            Vector2 local = point - position;
            if (dragTarget != DragTarget.None)
            {
                if (!down) CancelPointer();
                else if (dragTarget == DragTarget.Paper)
                {
                    position = Vector2.Max(Vector2.zero, Vector2.Min(point - dragOffset, designSize - PanelSize));
                    Place(panel, Bounds, designSize);
                }
                else
                {
                    ScrollTo(local.y);
                }
                return true;
            }

            if (!inFrame || !Bounds.Contains(point)) return false;
            if (canScroll && ListArea.Contains(local) && !Mathf.Approximately(wheel, 0f))
            {
                float notches = Mathf.Clamp(Mathf.Abs(wheel) / 120f, 1f, 5f) * Mathf.Sign(wheel);
                float overflow = RowHeight * displayedLines.Count - ListSize.y;
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + 2f * RowHeight * notches / overflow);
            }
            if (!pressed) return true;

            if (CloseButton.Contains(local)) Close();
            else if (Header.Contains(local))
            {
                dragTarget = DragTarget.Paper;
                dragOffset = local;
            }
            else if (canScroll && TrackArea.Contains(local - ListArea.position))
            {
                dragTarget = DragTarget.Scrollbar;
                ScrollTo(local.y);
            }
            else if (canConfirm && ConfirmButton.Contains(local))
            {
                Confirmed?.Invoke();
            }
            return true;
        }

        private Rect Bounds => new Rect(position, PanelSize);

        private void UpdateVisibility()
        {
            bool visible = IsOpen && guestVisible;
            panel.gameObject.SetActive(visible);
            if (!visible) CancelPointer();
        }

        private void ScrollTo(float localY)
        {
            float handle = scrollbar.size * TrackArea.height;
            float travel = Mathf.Max(1f, TrackArea.height - handle);
            float offset = localY - ListArea.y - TrackArea.y - handle * .5f;
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(offset / travel);
        }

        private void UpdateLines(IReadOnlyList<Line> lines)
        {
            bool changed = lines.Count != displayedLines.Count;
            for (int i = 0; i < lines.Count && !changed; i++)
            {
                var old = displayedLines[i];
                var next = lines[i];
                changed = old.Name != next.Name || old.FromGuest != next.FromGuest || old.Gold != next.Gold;
            }
            if (!changed)
            {
                emptyList.enabled = lines.Count == 0;
                return;
            }

            displayedLines.Clear();
            for (int i = 0; i < lines.Count; i++)
            {
                Line line = lines[i];
                if (rows.Count <= i) rows.Add(MakeRow());
                LedgerRow row = rows[i];
                row.Rect.gameObject.SetActive(true);
                row.Ownership.text = line.FromGuest ? "客人" : "玩家";
                row.Name.text = line.Name;
                row.Price.text = (line.FromGuest ? "-" : "+") + Coins(line.Gold);
                row.Price.color = line.FromGuest ? Expense : Income;
                displayedLines.Add(line);
            }
            for (int i = lines.Count; i < rows.Count; i++) rows[i].Rect.gameObject.SetActive(false);
            emptyList.enabled = lines.Count == 0;
            LayoutLines();
        }

        private void LayoutLines()
        {
            canScroll = displayedLines.Count * RowHeight > ListSize.y;
            scrollbar.gameObject.SetActive(canScroll);
            content.sizeDelta = new Vector2(0f, Mathf.Max(ListSize.y, displayedLines.Count * RowHeight) * fittedScale);
            for (int i = 0; i < displayedLines.Count; i++)
            {
                RectTransform rect = rows[i].Rect;
                rect.offsetMax = new Vector2(0f, -i * RowHeight * fittedScale);
                rect.offsetMin = new Vector2(0f, -(i + 1) * RowHeight * fittedScale);
            }
            if (!canScroll) content.anchoredPosition = Vector2.zero;
        }

        private LedgerRow MakeRow()
        {
            var rect = NewRect("Ledger Line", content);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1f);
            var rowSize = new Vector2(187f, RowHeight);
            Text ownership = Label("Trade Direction", rect, new Rect(0f, 0f, 30f, RowHeight),
                rowSize, "", 11, LightInk);
            Text name = Label("Trade Item", rect, new Rect(31f, 0f, 103f, RowHeight),
                rowSize, "", 13, Ink, minimum: 9);
            Text price = Label("Trade Line Amount", rect, new Rect(138f, 0f, 46f, RowHeight),
                rowSize, "", 13, Ink, TextAnchor.MiddleRight, bold: true, minimum: 8);
            return new LedgerRow(rect, ownership, name, price);
        }

        private Scrollbar MakeScrollbar(Transform parent)
        {
            var track = Graphic<Image>("Ledger Scrollbar", parent, TrackArea, ListSize);
            track.color = new Color32(130, 91, 48, 145);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            var handle = Graphic<Image>("Ledger Scroll Thumb", track.rectTransform,
                new Rect(1f, 0f, TrackArea.width - 2f, TrackArea.height), TrackArea.size);
            handle.color = new Color32(100, 61, 31, 255);
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.transition = Selectable.Transition.None;
            bar.value = 1f;
            bar.gameObject.SetActive(false);
            return bar;
        }

        private RawImage Button(string name, Rect bounds, string text, Font font, Texture2D wood, int size)
        {
            var image = Graphic<RawImage>(name, panel, bounds, PanelSize);
            image.texture = wood;
            Label("Label", image.rectTransform, new Rect(Vector2.zero, bounds.size), bounds.size,
                text, size, ButtonInk, TextAnchor.MiddleCenter, bold: true, font: font);
            return image;
        }

        private void Rule(float y)
        {
            var line = Graphic<Image>("Ink Rule", panel, new Rect(35f, y, 199f, 1f), PanelSize);
            line.color = new Color32(110, 67, 41, 150);
        }

        private Text Label(string name, Transform parent, Rect bounds, Vector2 parentSize, string value,
            int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft,
            bool bold = false, int minimum = 0, Font font = null)
        {
            var label = Graphic<Text>(name, parent, bounds, parentSize);
            label.font = font ? font : inkFont;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = alignment;
            label.color = color;
            label.text = value;
            var setting = new FontSize(label, size, minimum);
            textSizes.Add(setting);
            AdjustFontSize(setting);
            return label;
        }

        private void AdjustFontSize(FontSize setting)
        {
            setting.Text.fontSize = Mathf.Max(1, Mathf.RoundToInt(setting.Normal * fittedScale));
            setting.Text.resizeTextForBestFit = setting.Minimum > 0;
            if (setting.Minimum == 0) return;
            setting.Text.resizeTextMaxSize = setting.Text.fontSize;
            setting.Text.resizeTextMinSize = Mathf.Max(1, Mathf.RoundToInt(setting.Minimum * fittedScale));
        }

        private static T Graphic<T>(string name, Transform parent, Rect bounds, Vector2 parentSize) where T : Graphic
        {
            T graphic = Component<T>(name, parent, bounds, parentSize);
            graphic.raycastTarget = false;
            return graphic;
        }

        private static T Component<T>(string name, Transform parent, Rect bounds, Vector2 parentSize) where T : Component
        {
            RectTransform rect = NewRect(name, parent);
            Place(rect, bounds, parentSize);
            return rect.gameObject.AddComponent<T>();
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Place(RectTransform rect, Rect bounds, Vector2 parentSize)
        {
            rect.anchorMin = new Vector2(bounds.xMin / parentSize.x, 1f - bounds.yMax / parentSize.y);
            rect.anchorMax = new Vector2(bounds.xMax / parentSize.x, 1f - bounds.yMin / parentSize.y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static string Coins(long amount) => amount.ToString("N0", CultureInfo.InvariantCulture);
    }
}
