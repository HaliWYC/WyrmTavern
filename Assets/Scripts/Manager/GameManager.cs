using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using WyrmTavern.Calendar;
using WyrmTavern.Characters;
using WyrmTavern.Combat;
using WyrmTavern.Items;
using WyrmTavern.Transition;
using WyrmTavern.UI;

namespace WyrmTavern
{
    [DefaultExecutionOrder(-100), DisallowMultipleComponent]
    public sealed class GameManager : Singleton<GameManager>
    {
        [SerializeField, Min(1)] private int startingDay = 1;
        [SerializeField] private DayPhase startingPhase = DayPhase.Morning;
        [SerializeField, Min(1), InspectorName("每位客人接待分钟")] private int guestVisitMinutes = 5;
        [SerializeField, Min(1), InspectorName("每次正式鉴定分钟")] private int appraisalMinutes = 3;
        [SerializeField, Min(0)] private int startingGold = 100;
        [SerializeField] private Texture2D statusBand;
        [SerializeField] private Texture2D calendarPlate;
        [SerializeField] private Texture2D treasuryPlate;
        [SerializeField] private Texture2D statusIcons;
        [SerializeField] private CharacterDefinitionDataSO startingCharacter;
        [SerializeField] private ExpeditionLoadoutDataSO expeditionLoadout;
        [SerializeField, Tooltip("每门专精可指定一棵正式节点树。尚未设计节点的专精留空。")]
        private SpecializationTreeDataSO[] specializationTrees = Array.Empty<SpecializationTreeDataSO>();

        private StatusBarView statusBar;
        private CharacterMenuView menu;
        private int menuClosedFrame = -1;
        private double lastClockSample;

        public WorldClock Clock { get; private set; }
        public int Day => Clock.Day;
        public DayPhase Phase => Clock.Phase;
        public int GuestVisitMinutes => Mathf.Max(1, guestVisitMinutes);
        public int AppraisalMinutes => Mathf.Max(1, appraisalMinutes);
        public int Gold { get; private set; }
        public CharacterDetails PlayerCharacter { get; private set; }
        public ExpeditionPackSession BackpackSession { get; private set; }
        public bool MenuOpen => menu && menu.gameObject.activeSelf;

        public SpecializationTreeDataSO GetSpecializationTree(SpecializationId id)
        {
            if (SpecializationRules.GetGroup(id) == SpecializationGroup.None || specializationTrees == null) return null;
            SpecializationTreeDataSO match = null;
            foreach (var tree in specializationTrees)
            {
                if (!tree || tree.Specialization != id) continue;
                if (match && match != tree) return null;
                match = tree;
            }
            return match;
        }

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

            Clock = new WorldClock(Mathf.Max(1, startingDay), WorldClock.StartHour(startingPhase), 0);
            Gold = Mathf.Max(0, startingGold);
            PlayerCharacter = startingCharacter ? startingCharacter.CreateCharacter() :
                new CharacterDetails(new CharacterIdentity("亚瑟", professionId: "酒馆老板"), CharacterAttributes.Baseline);
            BackpackSession = expeditionLoadout ? expeditionLoadout.CreateSession(PlayerCharacter) :
                new ExpeditionPackSession(PlayerCharacter, null);
            if (!EventSystem.current && !FindAnyObjectByType<EventSystem>())
            {
                var events = new GameObject("UI Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            statusBar = StatusBarView.Create(transform, statusBand, calendarPlate, treasuryPlate, statusIcons);
            statusBar.MenuRequested += OpenCharacterMenu;
            RefreshStatusBar();
        }

        private void OnEnable()
        {
            if (Clock == null) return;
            lastClockSample = Time.realtimeSinceStartupAsDouble;
            Clock.TimeChanged += OnWorldTimeChanged;
            RefreshStatusBar();
        }

        private void OnDisable()
        {
            if (Clock != null) Clock.TimeChanged -= OnWorldTimeChanged;
        }

        private void OnApplicationFocus(bool focused) => lastClockSample = Time.realtimeSinceStartupAsDouble;
        private void OnApplicationPause(bool paused) => lastClockSample = Time.realtimeSinceStartupAsDouble;

        private void OnWorldTimeChanged(long previous, long current) => RefreshStatusBar();

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double elapsed = Math.Max(0d, now - lastClockSample);
            lastClockSample = now;
            if (SceneLoadManager.BlocksLocationInput)
            {
                if (MenuOpen) CloseCharacterMenu();
                return;
            }
            if (Application.isFocused && !MenuOpen && !(BattleManager.IsInitialized && BattleManager.Instance.InBattle))
                Clock.AdvanceRealSeconds(elapsed);
            if (ItemAppraisalPrompt.BlocksInput) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (MenuOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame)
                    CloseCharacterMenu();
                else if (keyboard.mKey.wasPressedThisFrame)
                {
                    if (menu.IsMapSelected) CloseCharacterMenu();
                    else menu.SelectMap();
                }
                else if (keyboard.zKey.wasPressedThisFrame) menu.Cycle(-1);
                else if (keyboard.cKey.wasPressedThisFrame) menu.Cycle(1);
            }
            else if (keyboard.tabKey.wasPressedThisFrame && menuClosedFrame != Time.frameCount)
                OpenCharacterMenu();
            else if (keyboard.mKey.wasPressedThisFrame && menuClosedFrame != Time.frameCount)
                OpenMenu(true);
        }

        public void OpenCharacterMenu() => OpenMenu(false);

        private void OpenMenu(bool openMap)
        {
            if (SceneLoadManager.BlocksLocationInput || MenuOpen) return;
            if (!menu) menu = CharacterMenuView.Create(transform, CloseCharacterMenu, statusBar.DisplayFont);
            menu.ShowCharacter(PlayerCharacter, Gold, BackpackSession.Members[0].Portrait, openMap);
            statusBar.gameObject.SetActive(false);
        }

        public void CloseCharacterMenu()
        {
            if (!MenuOpen) return;
            menu.gameObject.SetActive(false);
            menuClosedFrame = Time.frameCount;
            statusBar.gameObject.SetActive(true);
        }

#if UNITY_EDITOR
        [ContextMenu("背包测试/加入猎人与守卫", true)]
        private bool CanAddBackpackTestCompanions() => Application.isPlaying && expeditionLoadout &&
            BackpackSession != null && BackpackSession.Members.Count == 1;

        [ContextMenu("背包测试/加入猎人与守卫")]
        public void AddBackpackTestCompanions()
        {
            if (!CanAddBackpackTestCompanions()) return;
            expeditionLoadout.AddTestCompanions(BackpackSession);
            if (MenuOpen) menu.RefreshBackpack();
        }
#endif

        public void SetDate(int day, DayPhase phase) => Clock.SetDate(day, WorldClock.StartHour(phase), 0);

        public bool TryCompleteAppraisal(ItemDetails item)
        {
            if (item == null || !item.TryMarkAppraised()) return false;
            Clock.AdvanceMinutes(AppraisalMinutes);
            return true;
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
            statusBar.Refresh(Day, $"{Clock.Hour:00}:{Clock.Minute:00}  {phase}", Gold);
            if (MenuOpen) menu.SetGold(Gold);
        }
    }
}
