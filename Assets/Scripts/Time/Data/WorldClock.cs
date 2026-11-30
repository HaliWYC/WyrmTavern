using System;

namespace WyrmTavern.Calendar
{
    public sealed class WorldClock
    {
        public const int MinutesPerDay = 24 * 60;
        public const double RealSecondsPerMinute = 10d;

        private const long LastMinute = (long)int.MaxValue * MinutesPerDay - 1;
        private int naturalPauseCount;
        private double remainingSeconds;

        public long TotalMinutes { get; private set; }
        public int Day => (int)(TotalMinutes / MinutesPerDay) + 1;
        public int Hour => (int)(TotalMinutes % MinutesPerDay) / 60;
        public int Minute => (int)(TotalMinutes % 60);
        public bool NaturalTimePaused => naturalPauseCount > 0;
        public DayPhase Phase => Hour switch
        {
            >= 6 and < 10 => DayPhase.Morning,
            >= 10 and < 17 => DayPhase.Daytime,
            >= 17 and < 20 => DayPhase.Evening,
            _ => DayPhase.Night
        };

        // Absolute minute zero is 00:00 of day one. A long action may cross several dates.
        public event Action<long, long> TimeChanged;

        public WorldClock(int day, int hour, int minute) => SetDate(day, hour, minute);

        public static int StartHour(DayPhase phase) => phase switch
        {
            DayPhase.Morning => 6,
            DayPhase.Daytime => 10,
            DayPhase.Evening => 17,
            DayPhase.Night => 20,
            _ => throw new ArgumentOutOfRangeException(nameof(phase))
        };

        public void SetDate(int day, int hour, int minute)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if (hour < 0 || hour >= 24) throw new ArgumentOutOfRangeException(nameof(hour));
            if (minute < 0 || minute >= 60) throw new ArgumentOutOfRangeException(nameof(minute));
            remainingSeconds = 0d;
            SetTotalMinutes((long)(day - 1) * MinutesPerDay + hour * 60 + minute);
        }

        public void AdvanceRealSeconds(double seconds)
        {
            if (seconds < 0d || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (NaturalTimePaused) return;

            remainingSeconds += seconds;
            if (remainingSeconds < RealSecondsPerMinute) return;
            double minutes = Math.Floor(remainingSeconds / RealSecondsPerMinute);
            remainingSeconds %= RealSecondsPerMinute;
            SetTotalMinutes(TotalMinutes + (long)Math.Min(minutes, LastMinute - TotalMinutes));
        }

        public void AdvanceMinutes(int minutes)
        {
            if (minutes < 0) throw new ArgumentOutOfRangeException(nameof(minutes));
            SetTotalMinutes(Math.Min(TotalMinutes + minutes, LastMinute));
        }

        public IDisposable PauseNaturalTime() => new NaturalPause(this);

        private void SetTotalMinutes(long value)
        {
            if (TotalMinutes == value) return;
            long previous = TotalMinutes;
            TotalMinutes = value;
            TimeChanged?.Invoke(previous, value);
        }

        private sealed class NaturalPause : IDisposable
        {
            private WorldClock owner;

            public NaturalPause(WorldClock clock)
            {
                owner = clock;
                owner.naturalPauseCount++;
            }

            public void Dispose()
            {
                if (owner == null) return;
                owner.naturalPauseCount--;
                owner = null;
            }
        }
    }
}
