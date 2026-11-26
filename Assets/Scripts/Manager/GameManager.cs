using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using WyrmTavern.Calendar;
using WyrmTavern.Characters;
using WyrmTavern.Transition;
using WyrmTavern.UI;

namespace WyrmTavern
{
    [DefaultExecutionOrder(-100), DisallowMultipleComponent]
    public sealed class GameManager : Singleton<GameManager>
    {
        [SerializeField, Min(1)] private int startingDay = 1;
        [SerializeField] private DayPhase startingPhase = DayPhase.Morning;
        [SerializeField, Min(0)] private int startingGold = 100;
        [SerializeField] private Texture2D statusBand;
        [SerializeField] private Texture2D calendarPlate;
        [SerializeField] private Texture2D treasuryPlate;
        [SerializeField] private Texture2D statusIcons;
        [SerializeField] private CharacterDefinitionDataSO startingCharacter;

        private StatusBarView statusBar;
        private CharacterMenuView menu;
        private int menuClosedFrame = -1;

        public int Day { get; private set; }
        public DayPhase Phase { get; private set; }
        public int Gold { get; private set; }
        public CharacterDetails PlayerCharacter { get; private set; }
        public bool MenuOpen => menu && menu.gameObject.activeSelf;

        // Closing by Escape or mouse must consume that input for the remainder of this frame.
        public static bool MenuBlocksLocationInput => IsInitialized &&
            (Instance.MenuOpen || Instance.menuClosedFrame == Time.frameCount);

        public static int StatusBarHeight => IsInitialized && Instance.statusBar ? StatusBarView.Height : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StartPlaySession() => ResetInstance();

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;

            Day = Mathf.Max(1, startingDay);
            Phase = startingPhase;
            Gold = Mathf.Max(0, startingGold);
            PlayerCharacter = startingCharacter ? startingCharacter.CreateCharacter() :
                new CharacterDetails(new CharacterIdentity("亚瑟", professionId: "酒馆老板"), CharacterAttributes.Baseline);
            if (!EventSystem.current && !FindAnyObjectByType<EventSystem>())
            {
                var events = new GameObject("UI Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            statusBar = StatusBarView.Create(transform, statusBand, calendarPlate, treasuryPlate, statusIcons);
            statusBar.MenuRequested += OpenCharacterMenu;
            RefreshStatusBar();
        }

        private void Update()
        {
            if (SceneLoadManager.BlocksLocationInput)
            {
                if (MenuOpen) CloseCharacterMenu();
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (MenuOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame)
                    CloseCharacterMenu();
                else if (keyboard.zKey.wasPressedThisFrame) menu.Cycle(-1);
                else if (keyboard.cKey.wasPressedThisFrame) menu.Cycle(1);
            }
            else if (keyboard.tabKey.wasPressedThisFrame && menuClosedFrame != Time.frameCount)
                OpenCharacterMenu();
        }

        public void OpenCharacterMenu()
        {
            if (SceneLoadManager.BlocksLocationInput || MenuOpen) return;
            if (!menu) menu = CharacterMenuView.Create(transform, CloseCharacterMenu, statusBar.DisplayFont);
            menu.ShowCharacter(PlayerCharacter, Gold);
            statusBar.gameObject.SetActive(false);
        }

        public void CloseCharacterMenu()
        {
            if (!MenuOpen) return;
            menu.gameObject.SetActive(false);
            menuClosedFrame = Time.frameCount;
            statusBar.gameObject.SetActive(true);
        }

        public void SetDate(int day, DayPhase phase)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if ((uint)phase > (uint)DayPhase.Night)
                throw new ArgumentOutOfRangeException(nameof(phase));
            Day = day;
            Phase = phase;
            RefreshStatusBar();
        }

        public bool TryAddGold(int amount)
        {
            if (amount < 0 || amount > int.MaxValue - Gold) return false;
            Gold += amount;
            RefreshStatusBar();
            return true;
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || amount > Gold) return false;
            Gold -= amount;
            RefreshStatusBar();
            return true;
        }

        private void RefreshStatusBar()
        {
            string phase = Phase switch
            {
                DayPhase.Daytime => "白天",
                DayPhase.Evening => "傍晚",
                DayPhase.Night => "夜晚",
                _ => "早晨"
            };
            statusBar.Refresh(Day, phase, Gold);
            if (MenuOpen) menu.SetGold(Gold);
        }
    }
}
