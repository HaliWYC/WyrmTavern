using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WyrmTavern.Items;
using static WyrmTavern.UI.CharacterSheetView;

namespace WyrmTavern.UI
{
    public sealed class ItemAppraisalPrompt : MonoBehaviour
    {
        private static ItemAppraisalPrompt active;
        private static int closedFrame = -1;
        private Component source;
        private ItemDetails item;
        private IDisposable pause;
        private MenuSkinDataSO skin;
        public static bool BlocksInput => active || closedFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPrompt()
        {
            active = null;
            closedFrame = -1;
        }

        public static void Open(Component owner, ItemDetails item)
        {
            if (BlocksInput || !owner || !owner.gameObject.activeInHierarchy || item == null || !GameManager.IsInitialized) return;
            var manager = GameManager.Instance;
            var root = new GameObject("Item appraisal", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(ItemAppraisalPrompt));
            root.transform.SetParent(manager.transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            active = root.GetComponent<ItemAppraisalPrompt>();
            active.source = owner;
            active.item = item;
            active.skin = MenuSkinDataSO.Load();
            active.pause = manager.Clock.PauseNaturalTime();
            ItemTooltipView.Hide(owner);
            active.Build(manager.AppraisalMinutes);
        }

        private void Build(int minutes)
        {
            var backdrop = gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.12f, 0.08f, 0.04f, 0.42f);
            var panel = RectAt("Appraisal page", (RectTransform)transform, new Rect(0, 0, 466, 215));
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
            AddImage(panel, skin.GetSprite("parchment-background"), Color.white);
            AddImage(RectAt("Frame", panel, new Rect(0, 0, 466, 215)), skin.GetSprite("panel-frame"), Color.white, true);
            Label(panel, "Item", new Rect(20, 20, 426, 46), item.DisplayName, 32);
            if (item.IsAppraised)
            {
                Label(panel, "Record", new Rect(16, 76, 434, 45),
                    $"已鉴定　{ItemTooltipContent.Build(item).QualityLabel}　成色 {item.QualityScore} / 100", 23);
                Button(panel, "Close", new Rect(138, 143, 190, 48), "收起", Close);
                return;
            }
            Label(panel, "Duration", new Rect(18, 76, 430, 45), $"鉴定耗时　{minutes} 分钟", 25);
            Button(panel, "Cancel", new Rect(38, 143, 178, 48), "取消", Close);
            Button(panel, "Confirm", new Rect(250, 143, 178, 48), "鉴定", Confirm);
        }

        private void Label(RectTransform parent, string name, Rect bounds, string value, int size)
        {
            var text = RectAt(name, parent, bounds).gameObject.AddComponent<Text>();
            text.font = skin.InkFont;
            if (skin.InkMaterial) text.material = skin.InkMaterial;
            text.fontSize = size;
            text.color = new Color32(58, 41, 29, 255);
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.text = value;
        }

        private void Button(RectTransform parent, string name, Rect bounds, string title, UnityAction action)
        {
            var face = AddImage(RectAt(name, parent, bounds), skin.GetSprite("resource-plate"), Color.white, true);
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(action);
            Label(face.rectTransform, "Label", new Rect(0, 0, bounds.width, bounds.height), title, 23);
        }

        private bool HasSource => source && source.gameObject.activeInHierarchy;

        private void Confirm()
        {
            if (active == this && HasSource && GameManager.IsInitialized)
                GameManager.Instance.TryCompleteAppraisal(item);
            Close();
        }

        private void Update()
        {
            if (!HasSource || Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
        }

        private void Close()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDisable()
        {
            pause?.Dispose();
            pause = null;
            if (active != this) return;
            active = null;
            closedFrame = Time.frameCount;
        }
    }
}
