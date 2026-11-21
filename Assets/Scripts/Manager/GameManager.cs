using System;
using UnityEngine;
using WyrmTavern.Calendar;
using WyrmTavern.UI;

namespace WyrmTavern
{
    [DisallowMultipleComponent]
    public sealed class GameManager : Singleton<GameManager>
    {
        [SerializeField, Min(1)] private int startingDay = 1;
        [SerializeField] private DayPhase startingPhase = DayPhase.Morning;
        [SerializeField, Min(0)] private int startingGold = 100;
        [SerializeField] private Texture2D statusBand;
        [SerializeField] private Texture2D calendarPlate;
        [SerializeField] private Texture2D treasuryPlate;
        [SerializeField] private Texture2D statusIcons;

        private StatusBarView statusBar;

        public int Day { get; private set; }
        public DayPhase Phase { get; private set; }
        public int Gold { get; private set; }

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
            statusBar = StatusBarView.Create(transform, statusBand, calendarPlate, treasuryPlate, statusIcons);
            RefreshStatusBar();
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
        }
    }
}
