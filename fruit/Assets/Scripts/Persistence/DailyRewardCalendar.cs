using System;
using System.Globalization;

namespace FruitSlash.Persistence
{
    /// <summary>
    /// Pure, testable 7-day login calendar. Works offline using the device's local date.
    /// Claiming on consecutive days advances the streak; missing a day restarts at day 1.
    /// Moving the clock backwards never grants extra claims.
    /// </summary>
    public static class DailyRewardCalendar
    {
        public static readonly int[] Rewards = { 50, 75, 100, 125, 150, 200, 400 };
        public const int CycleLength = 7;
        private const string DateFormat = "yyyy-MM-dd";

        public struct State
        {
            /// <summary>Days already claimed in the cycle shown on the calendar (0..7).</summary>
            public int ClaimedInCycle;
            /// <summary>The calendar slot for today (0..6).</summary>
            public int TodayIndex;
            public bool CanClaimToday;
            public bool StreakWasReset;
        }

        public static State Evaluate(string lastClaimDate, int streakCount, DateTime today)
        {
            var s = new State();
            if (!TryParse(lastClaimDate, out DateTime last))
            {
                s.ClaimedInCycle = 0;
                s.TodayIndex = 0;
                s.CanClaimToday = true;
                return s;
            }

            int days = (today.Date - last.Date).Days;
            int streak = Math.Max(0, Math.Min(CycleLength, streakCount));

            if (days <= 0)
            {
                // Already claimed today (or the clock moved backwards): nothing to claim.
                s.ClaimedInCycle = streak;
                s.TodayIndex = Math.Max(0, streak - 1);
                s.CanClaimToday = false;
            }
            else if (days == 1)
            {
                s.ClaimedInCycle = streak >= CycleLength ? 0 : streak;
                s.TodayIndex = s.ClaimedInCycle;
                s.CanClaimToday = true;
            }
            else
            {
                s.ClaimedInCycle = 0;
                s.TodayIndex = 0;
                s.CanClaimToday = true;
                s.StreakWasReset = streak > 0;
            }

            return s;
        }

        /// <summary>Applies today's claim to the save data. Returns coins granted (0 if not claimable).</summary>
        public static int Claim(SaveData data, DateTime today)
        {
            if (data == null) return 0;
            var state = Evaluate(data.DailyLastClaimDate, data.DailyStreakCount, today);
            if (!state.CanClaimToday) return 0;

            int coins = Rewards[state.TodayIndex];
            data.DailyStreakCount = state.TodayIndex + 1;
            data.DailyLastClaimDate = today.Date.ToString(DateFormat, CultureInfo.InvariantCulture);
            data.Coins += coins;
            return coins;
        }

        private static bool TryParse(string value, out DateTime date)
        {
            return DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }
    }
}
