using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace WyrmTavern.Calendar.Editor
{
    internal static class WorldClockChecks
    {
        private const string MenuPath = "Tools/Wyrm Tavern/Time/验证世界时钟";

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        public static void Run()
        {
            CheckNaturalTime();
            CheckIndependentPauses();
            CheckCalendar();
            Debug.Log("世界时钟验证通过：自然流逝、暂停与行动计时、时段和跨日。");
        }

        private static void CheckNaturalTime()
        {
            var clock = new WorldClock(1, 8, 0);
            var changes = new List<(long from, long to)>();
            clock.TimeChanged += (from, to) => changes.Add((from, to));
            clock.AdvanceRealSeconds(9.75);
            Expect(clock.Minute == 0 && changes.Count == 0, "未满十秒时保留零头");
            clock.AdvanceRealSeconds(10.25);
            Expect(clock.Minute == 2, "跨帧累积二十秒推进两分钟");
            Expect(changes.Count > 0 && changes[0].from == 480 && changes[changes.Count - 1].to == 482,
                "订阅者收到实际经过的分钟区间");
        }

        private static void CheckIndependentPauses()
        {
            var clock = new WorldClock(1, 23, 58);
            clock.AdvanceRealSeconds(8);
            using (clock.PauseNaturalTime())
            {
                var secondPause = clock.PauseNaturalTime();
                secondPause.Dispose();
                secondPause.Dispose();
                clock.AdvanceRealSeconds(60);
                Expect(clock.Hour == 23 && clock.Minute == 58, "关闭内层界面后继续暂停");
                clock.AdvanceMinutes(5);
                Expect(clock.Day == 2 && clock.Hour == 0 && clock.Minute == 3, "暂停期间仍按固定工时跨午夜");
            }
            clock.AdvanceRealSeconds(2);
            Expect(clock.Minute == 4, "暂停前的八秒在恢复后继续累计");
        }

        private static void CheckCalendar()
        {
            var clock = new WorldClock(4, 5, 59);
            Expect(clock.Phase == DayPhase.Night, "凌晨仍是夜晚");
            clock.AdvanceMinutes(1);
            Expect(clock.Phase == DayPhase.Morning, "六点进入早晨");
            clock.AdvanceMinutes(4 * 60);
            Expect(clock.Phase == DayPhase.Daytime, "十点进入白天");
            clock.AdvanceMinutes(7 * 60);
            Expect(clock.Phase == DayPhase.Evening, "十七点进入傍晚");
            clock.AdvanceMinutes(3 * 60);
            Expect(clock.Phase == DayPhase.Night, "二十点进入夜晚");
            clock.AdvanceMinutes(2 * 24 * 60 + 4 * 60);
            Expect(clock.Day == 7 && clock.Hour == 0 && clock.Minute == 0, "长工时跨过多个午夜");
        }

        private static void Expect(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(message);
        }
    }
}
