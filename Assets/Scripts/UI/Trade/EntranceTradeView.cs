using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WyrmTavern.Items;
using WyrmTavern.Character.Appearance;
using WyrmTavern.Characters;
using WyrmTavern.Player;
using WyrmTavern.Transition;
using WyrmTavern.UI;

namespace WyrmTavern.FerryLanding
{
    [RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class EntranceTradeView : MonoBehaviour
    {
        [SerializeField] private TextAsset composition;
        [SerializeField] private CharacterDefinitionDataSO guestDefinition;
        [SerializeField] private ItemDefinitionDataSO[] itemDefinitions;
        [SerializeField] private Texture2D[] artwork;
        [SerializeField] private Rect counterBounds;
        [SerializeField] private Transform counterLayer;
        [SerializeField] private PlayerMovement player;
        [SerializeField] private Texture2D customerParchment, woodButton, hoveredWoodButton, pressedWoodButton;

        // Existing saved entrance scenes may still contain the original two-texture study.
        [SerializeField, HideInInspector] private Texture2D tradeImage, openDoorImage;

        private TradeScreenPlan plan;
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private Camera hallCamera;
        private GameObject canvasObject;
        private RectTransform frame;
        private Rect guestBounds;
        private float foregroundTop = float.PositiveInfinity;
        private RawImage streetDoor, guest;
        private ModularCharacterPortrait guestPortrait;
        public CharacterDetails GuestCharacter { get; private set; }
        private Rect staffExitHit;
        private Vector2[] staffExitPolygon;
        private RawImage[] wares;
        private Font uiFont, inkFont;
        private TradeSidebar sidebar;
        private TradeLedgerView ledger;
        private TradeDeal deal;
        private TradeItemDrag itemDrag;
        private int quotedGold = -1;
        private string transactionStatus;
        private long? settledGold;
        private bool ownsUiFont;
        private enum GuestPhase { BeforeFirstVisit, Entering, AtCounter, LeavingForStreet, LeavingForHall, Empty }
        private GuestPhase guestPhase;
        private bool viewingTrade;
        private float motionBegan;
        private IDisposable guestTimePause;

        public bool IsViewingTrade => viewingTrade;
        public bool IsServingGuest => guestPhase != GuestPhase.BeforeFirstVisit && guestPhase != GuestPhase.Empty;
        private bool GuestMoving => IsServingGuest && guestPhase != GuestPhase.AtCounter;

        public void SetPlayer(PlayerMovement hallPlayer) => player = hallPlayer;

        public void Configure(TextAsset layout, Texture2D[] images, Rect hit, Transform owner, ItemDefinitionDataSO[] definitions = null,
            CharacterDefinitionDataSO guest = null)
        {
            composition = layout;
            itemDefinitions = definitions;
            guestDefinition = guest;
            artwork = images;
            counterBounds = hit;
            counterLayer = owner;
        }

        public void Configure(Texture2D image, Texture2D door, Rect bounds, Transform layer = null)
        {
            tradeImage = image;
            openDoorImage = door;
            counterBounds = bounds;
            counterLayer = layer;
        }

        public void ConfigureTradeSkin(Texture2D note, Texture2D button, Texture2D hover = null, Texture2D pressed = null)
        {
            customerParchment = note;
            woodButton = button;
            hoveredWoodButton = hover;
            pressedWoodButton = pressed;
        }

        private void Awake()
        {
            if (composition)
            {
                plan = JsonUtility.FromJson<TradeScreenPlan>(composition.text);
                plan.BindItemDefinitions(itemDefinitions);
                foreach (var texture in artwork) textures.Add(texture.name, texture);
            }
            else if (tradeImage)
            {
                plan = LegacyPlan();
            }
            else
            {
                enabled = false;
                return;
            }
            if (composition) deal = new TradeDeal(plan);
            hallCamera = GetComponent<Camera>();
            canvasObject = new GameObject("Trade screen", typeof(Canvas), typeof(Image));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var backdrop = canvasObject.GetComponent<Image>();
            backdrop.color = Color.black;
            backdrop.raycastTarget = false;

            frame = new GameObject("Keeper's view", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            frame.SetParent(canvasObject.transform, false);
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.zero;
            FitTradeFrame(TradeRect());
            foreach (var layer in plan.layers)
            {
                var image = ImageLayer(layer.id, layer.src, layer.Bounds);
                if (layer.id == "guest")
                {
                    guest = image;
                    guestBounds = layer.Bounds;
                    if (guestDefinition)
                    {
                        GuestCharacter = guestDefinition.CreateCharacter();
                        guestPortrait = ModularCharacterPortrait.CreateForGuest(guest, GuestCharacter);
                        float width = GuestAspect * guestBounds.height;
                        guestBounds = new Rect(guestBounds.center.x - width * .5f, guestBounds.y, width, guestBounds.height);
                        Place(guest, guestBounds);
                    }
                }
                if (layer.id == "counter" || layer.id == "guest-worktop")
                    foregroundTop = Mathf.Min(foregroundTop, layer.y);
                if (layer.id == "hatch" && layer.hit != null)
                {
                    staffExitHit = layer.hit.Bounds;
                    staffExitPolygon = layer.hotspotPolygon;
                }
                if (layer.id == "hall" && plan.door != null && !string.IsNullOrEmpty(plan.door.src))
                {
                    streetDoor = ImageLayer("Open street door", plan.door.src, plan.door.Bounds);
                    streetDoor.enabled = false;
                }
            }
            wares = new RawImage[plan.items.Length];
            for (int i = 0; i < wares.Length; i++)
            {
                var item = plan.items[i];
                wares[i] = ImageLayer(item.label, item.src, default);
                PositionItem(i);
            }
            uiFont = Font.CreateDynamicFontFromOSFont(
                new[] { "PingFang SC", "Microsoft YaHei", "Noto Sans CJK SC", "Hiragino Sans GB", "Arial Unicode MS" }, 16);
            ownsUiFont = uiFont != null;
            if (!uiFont) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (streetDoor)
                sidebar = new TradeSidebar(frame, new Vector2(plan.width, plan.height), uiFont,
                    woodButton, hoveredWoodButton, pressedWoodButton);
            if (woodButton && customerParchment && plan.customer != null)
                BuildLedger();
            if (deal != null && plan.table != null && plan.cabinet != null)
                itemDrag = new TradeItemDrag(frame, plan, deal, wares);
            canvasObject.SetActive(false);
        }

        private void BuildLedger()
        {
            inkFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Songti SC", "STSong", "SimSun", "Noto Serif CJK SC" }, 16);
            ledger = new TradeLedgerView(frame, new Vector2(plan.width, plan.height), inkFont ? inkFont : uiFont,
                uiFont, customerParchment, woodButton);
            ledger.Confirmed += CompleteTrade;
            RefreshLedger();
        }

        private TradeScreenPlan LegacyPlan()
        {
            textures.Add(tradeImage.name, tradeImage);
            var previous = new TradeScreenPlan
            {
                width = tradeImage.width, height = tradeImage.height,
                layers = new[] { new TradeScreenPlan.Artwork { id = "hall", src = tradeImage.name,
                    w = tradeImage.width, h = tradeImage.height } },
                items = Array.Empty<TradeScreenPlan.Item>()
            };
            if (openDoorImage)
            {
                textures.Add(openDoorImage.name, openDoorImage);
                previous.door = new TradeScreenPlan.Artwork { src = openDoorImage.name, x = 1196, y = 44,
                    w = openDoorImage.width, h = openDoorImage.height };
            }
            return previous;
        }

        private RawImage ImageLayer(string label, string src, Rect bounds)
        {
            var image = new GameObject(label, typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(frame, false);
            image.texture = textures[Path.GetFileNameWithoutExtension(src)];
            image.raycastTarget = false;
            Place(image, bounds);
            return image;
        }

        private void Place(RawImage image, Rect r) => Place(image.rectTransform, r);

        private void Place(RectTransform t, Rect r)
        {
            t.anchorMin = new Vector2(r.xMin / plan.width, 1f - r.yMax / plan.height);
            t.anchorMax = new Vector2(r.xMax / plan.width, 1f - r.yMin / plan.height);
            t.offsetMin = t.offsetMax = Vector2.zero;
        }

        private void PositionItem(int i)
        {
            var item = plan.items[i];
            TradeItemDrag.PlaceItem(wares[i], new Vector2(plan.width, plan.height), TradeItemDrag.GetCells(plan, item),
                item.quarterTurns, item.flipped);
            wares[i].enabled = !item.delivered && (!item.guestItem || guestPhase == GuestPhase.AtCounter);
        }

        private void UpdateWares()
        {
            for (int i = 0; i < wares.Length; i++) PositionItem(i);
        }

        private float GuestAspect => guestPortrait && guestPortrait.ShowsFigure
            ? guestPortrait.FullAspect
            : (float)guest.texture.width / guest.texture.height;

        private void StartArrival()
        {
            if (!guest || IsServingGuest) return;
            guestPhase = plan.arrival == null ? GuestPhase.AtCounter : GuestPhase.Entering;
            HoldGuestClock();
            motionBegan = Time.unscaledTime;
            guest.gameObject.SetActive(true);
            transactionStatus = null;
            settledGold = null;
            ledger?.Open();
            UpdateWares();
            RefreshLedger();
            UpdateGuestMotion();
        }

        private void HoldGuestClock()
        {
            if (IsServingGuest && guestTimePause == null && GameManager.IsInitialized)
                guestTimePause = GameManager.Instance.Clock.PauseNaturalTime();
        }

        private void StartDeparture(bool toHall)
        {
            if (guestPhase != GuestPhase.AtCounter) return;
            guestPhase = toHall ? GuestPhase.LeavingForHall : GuestPhase.LeavingForStreet;
            motionBegan = Time.unscaledTime;
            deal?.PackGuestWares();
            if (sidebar != null) sidebar.ChoosingDestination = false;
            CancelTradePointer();
            UpdateWares();
            RefreshLedger();
            if (plan.arrival == null) FinishDeparture();
        }

        private void UpdateGuestMotion()
        {
            if (!GuestMoving) return;
            var a = plan.arrival;
            bool entering = guestPhase == GuestPhase.Entering;
            bool toHall = guestPhase == GuestPhase.LeavingForHall;
            float elapsed = Time.unscaledTime - motionBegan;
            float progress = Mathf.Clamp01((elapsed - (entering ? a.hold : 0f)) / Mathf.Max(a.duration, .001f));
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            float step = Mathf.Sin(4f * Mathf.PI * progress);
            float rise = 1.1f * Mathf.Sin(Mathf.PI * progress) * step * step;
            float towardCounter = entering ? eased : 1f - eased;
            float height = Mathf.Lerp(toHall ? a.endHeight : a.startHeight, a.endHeight, towardCounter) + rise;
            if (guestPortrait)
            {
                bool walking = progress > 0 && progress < 1;
                var facing = entering ? CharacterIdleFacing.Down : toHall ? CharacterIdleFacing.Left : CharacterIdleFacing.Up;
                int frameIndex = walking ? guestPortrait.WalkFrameAt(facing, elapsed - (entering ? a.hold : 0f)) : 0;
                guestPortrait.SetPose(facing, frameIndex, walking);
            }
            float width = height * GuestAspect;
            float footX = Mathf.Lerp(toHall ? -width * .5f : a.startFootX, a.endFootX, towardCounter);
            float footY = Mathf.Lerp(toHall ? a.endFootY : a.startFootY, a.endFootY, towardCounter);
            guestBounds = new Rect(footX - width * .5f, footY - height, width, height);
            Place(guest, guestBounds);
            if (streetDoor) streetDoor.enabled = !toHall && towardCounter < .45f;
            if (progress < 1f) return;
            if (entering)
            {
                guestPhase = GuestPhase.AtCounter;
                UpdateWares();
                RefreshLedger();
            }
            else FinishDeparture();
        }

        private void FinishDeparture()
        {
            if (guestPhase != GuestPhase.LeavingForHall && guestPhase != GuestPhase.LeavingForStreet) return;
            guestPhase = GuestPhase.Empty;
            guest.gameObject.SetActive(false);
            if (streetDoor) streetDoor.enabled = false;
            guestTimePause?.Dispose();
            guestTimePause = null;
            if (GameManager.IsInitialized)
                GameManager.Instance.Clock.AdvanceMinutes(GameManager.Instance.GuestVisitMinutes);
        }

        private void OnDestroy()
        {
            guestTimePause?.Dispose();
            if (ownsUiFont && uiFont) Destroy(uiFont);
            if (inkFont) Destroy(inkFont);
        }

        private void OnDisable() => CancelTradePointer();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelTradePointer();
        }

        private void CancelTradePointer()
        {
            itemDrag?.Cancel();
            ledger?.CancelPointer();
            if (frame) ItemTooltipView.Hide(frame);
        }

        private bool IsStaffExit(Vector2 point)
        {
            if (!staffExitHit.Contains(point)) return false;
            if (staffExitPolygon == null || staffExitPolygon.Length < 3) return true;
            // Every edge of the convex board must put the point on the same side.
            bool positive = false, negative = false;
            var a = staffExitPolygon[staffExitPolygon.Length - 1];
            foreach (var b in staffExitPolygon)
            {
                float cross = (b.x - a.x) * (point.y - a.y) - (b.y - a.y) * (point.x - a.x);
                positive |= cross > .001f;
                negative |= cross < -.001f;
                if (positive && negative) return false;
                a = b;
            }
            return true;
        }

        private void Update()
        {
            // Directly opened editor scenes may load Persistent after the entrance has started.
            HoldGuestClock();
            if (GameManager.MenuBlocksLocationInput || SceneLoadManager.BlocksLocationInput || ItemAppraisalPrompt.BlocksInput)
            {
                CancelTradePointer();
                return;
            }
            // The customer's route keeps progressing when the keeper switches back to the hall.
            UpdateGuestMotion();
            if (player && player.IsInside) return;

            var pointer = Pointer.current;
            Vector2 screen = pointer != null ? pointer.position.ReadValue() : Vector2.zero;
            bool inPlayArea = pointer != null && screen.y < Screen.height - GameManager.StatusBarHeight;
            bool pressed = inPlayArea && pointer.press.wasPressedThisFrame;
            if (viewingTrade)
            {
                var gui = new Vector2(screen.x, Screen.height - screen.y);
                var fit = TradeRect();
                FitTradeFrame(fit);
                var pt = new Vector2((gui.x - fit.x) / fit.width * plan.width, (gui.y - fit.y) / fit.height * plan.height);
                bool inTradeFrame = inPlayArea && fit.Contains(gui);
                bool pointerDown = pointer != null && pointer.press.isPressed;
                var keyboard = Keyboard.current;
                bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
                float scroll = inTradeFrame && Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
                if (GameManager.IsInitialized && GameManager.Instance.Gold != quotedGold) RefreshLedger();
                if (sidebar != null && sidebar.ChoosingDestination && (escape || pressed))
                {
                    if (!escape && inTradeFrame && sidebar.IsOver(pt) && (ledger == null || !ledger.Covers(pt)))
                        StartDeparture(sidebar.IsHallChoice(pt));
                    sidebar.ChoosingDestination = false;
                    RefreshSidebar(pt, inTradeFrame, pointerDown);
                    return;
                }
                bool captured;
                if (itemDrag != null && itemDrag.Active)
                {
                    if (escape)
                    {
                        itemDrag.Cancel();
                        return;
                    }
                    captured = HandleItemPointer(pt, inTradeFrame, ledger != null && ledger.Covers(pt), pressed, pointerDown, keyboard);
                }
                else
                {
                    captured = ledger != null && ledger.HandlePointer(pt, inTradeFrame, pressed && inTradeFrame, pointerDown, scroll);
                    if (!captured && !escape && !GuestMoving)
                        captured = HandleItemPointer(pt, inTradeFrame, false, pressed, pointerDown, keyboard);
                }

                bool leave = !captured && pressed && inTradeFrame && IsStaffExit(pt);
                if (leave || escape)
                {
                    ItemTooltipView.Hide(frame);
                    ledger?.HandlePointer(Vector2.zero, false, false, false, 0f);
                    canvasObject.SetActive(false);
                    viewingTrade = false;
                }
                else
                {
                    if (!captured && pressed && inTradeFrame) ActAt(pt);
                    bool canInspect = inTradeFrame && !captured && !pointerDown && pointer is Mouse &&
                        !GuestMoving && (sidebar == null || (!sidebar.IsOver(pt) && !sidebar.ChoosingDestination));
                    int index = canInspect && itemDrag != null ? itemDrag.ItemIndexAt(pt) : -1;
                    if (index >= 0)
                    {
                        var item = plan.items[index];
                        if (Mouse.current.rightButton.wasPressedThisFrame)
                        {
                            ItemAppraisalPrompt.Open(frame, item);
                            return;
                        }
                        ItemTooltipView.Show(frame, item, screen, wares[index].texture, item.quarterTurns);
                    }
                    else ItemTooltipView.Hide(frame);
                }
                RefreshSidebar(pt, inTradeFrame && !captured, pointerDown);
                return;
            }
            if (!pressed || !hallCamera.pixelRect.Contains(screen) ||
                (counterLayer && !counterLayer.gameObject.activeInHierarchy)) return;

            var counterPoint = hallCamera.ScreenToWorldPoint(screen);
            if (counterLayer) counterPoint = counterLayer.InverseTransformPoint(counterPoint);
            if (!counterBounds.Contains(counterPoint)) return;

            if (streetDoor && !GuestMoving) streetDoor.enabled = false;
            FitTradeFrame(TradeRect());
            canvasObject.SetActive(true);
            viewingTrade = true;
            if (guestPhase == GuestPhase.BeforeFirstVisit) StartArrival();
            RefreshLedger();
            RefreshSidebar(Vector2.zero, false, false);
        }

        private void RefreshSidebar(Vector2 point, bool inFrame, bool down)
        {
            if (sidebar == null) return;
            string caption = streetDoor.enabled ? "关闭街门" : "打开街门";
            if (guest) caption = IsServingGuest ? "送客" : "迎客";
            sidebar.Refresh(point, inFrame, down, GuestMoving, caption);
        }

        private bool HandleItemPointer(Vector2 point, bool inFrame, bool blocked, bool pressed, bool down, Keyboard keyboard)
        {
            if (itemDrag == null) return false;
            bool captured = itemDrag.HandlePointer(point, inFrame, blocked, pressed, down,
                keyboard != null && keyboard.qKey.wasPressedThisFrame,
                keyboard != null && keyboard.rKey.wasPressedThisFrame,
                keyboard != null && keyboard.fKey.wasPressedThisFrame, out bool moved);
            if (moved)
            {
                transactionStatus = null;
                settledGold = null;
                UpdateWares();
                RefreshLedger();
            }
            return captured;
        }

        private void ActAt(Vector2 point)
        {
            if (GuestMoving) return;
            if (sidebar != null && sidebar.IsOver(point))
            {
                if (!guest) streetDoor.enabled = !streetDoor.enabled;
                else if (guestPhase == GuestPhase.AtCounter) sidebar.ChoosingDestination = true;
                else StartArrival();
                return;
            }
            if (guest && guest.gameObject.activeSelf && point.y < foregroundTop && guestBounds.Contains(point))
            {
                if (ledger != null && !ledger.IsOpen) ledger.Open();
                return;
            }
            if (streetDoor && point.y < foregroundTop &&
                (composition ? plan.door.Bounds : LegacyDoorBounds()).Contains(point))
                streetDoor.enabled = !streetDoor.enabled;
        }

        private void RefreshLedger()
        {
            if (ledger == null || deal == null) return;
            bool canTrade = guestPhase == GuestPhase.AtCounter;
            ledger.SetGuestVisible(canTrade);
            quotedGold = GameManager.IsInitialized ? GameManager.Instance.Gold : 0;
            var quote = deal.GetQuote(quotedGold);
            ledger.SetGuest(plan.customer.name, deal.GuestBudget, deal.WantedCategoryLabel);
            var lines = new List<TradeLedgerView.Line>(quote.Lines.Count);
            foreach (var line in quote.Lines)
                lines.Add(new TradeLedgerView.Line(line.Name, line.SignedGold < 0, Math.Abs(line.SignedGold)));
            ledger.SetDeal(lines, quote.NetGold, canTrade && GameManager.IsInitialized && quote.CanComplete,
                transactionStatus ?? (lines.Count > 0 ? quote.BlockReason : null), settledGold);
        }

        private void CompleteTrade()
        {
            if (guestPhase != GuestPhase.AtCounter || !GameManager.IsInitialized) return;
            var wallet = GameManager.Instance;
            long netGold = deal.GetQuote(wallet.Gold).NetGold;
            if (deal.TryComplete(wallet, out transactionStatus))
            {
                settledGold = netGold;
                UpdateWares();
            }
            RefreshLedger();
        }

        private Rect LegacyDoorBounds() => Rect.MinMaxRect((streetDoor.enabled ? 614f : 664f) * 2, 58f, 1486f, 352f);

        private Rect TradeRect()
        {
            int top = GameManager.StatusBarHeight;
            var available = new Vector2(Screen.width, Mathf.Max(1, Screen.height - top));
            float scale = Mathf.Min(available.x / plan.width, available.y / plan.height);
            var size = new Vector2(plan.width * scale, plan.height * scale);
            return new Rect(new Vector2(0f, top) + (available - size) * .5f, size);
        }

        private void FitTradeFrame(Rect fit)
        {
            frame.anchoredPosition = new Vector2(fit.x, Screen.height - fit.yMax);
            frame.sizeDelta = fit.size;
            sidebar?.Fit(fit.width / plan.width);
            ledger?.Fit(fit.width / plan.width);
        }
    }
}
