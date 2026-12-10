using System;
using System.Globalization;

namespace RobloxMultiUtility
{
    public class SptsCalculator
    {
        public static double ParseNumber(string rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput)) return 0.0;

            string clean = rawInput.Trim().Replace(" ", "").Replace(",", ".");
            int splitIndex = 0;

            while (splitIndex < clean.Length && (char.IsDigit(clean[splitIndex]) || clean[splitIndex] == '.'))
            {
                splitIndex++;
            }

            if (splitIndex == 0) return 0.0;

            if (!double.TryParse(clean.Substring(0, splitIndex), NumberStyles.Any, CultureInfo.InvariantCulture, out double baseVal))
            {
                return 0.0;
            }

            string suffix = clean.Substring(splitIndex).ToLowerInvariant();
            return suffix switch
            {
                "k" => baseVal * 1e3,
                "m" => baseVal * 1e6,
                "b" => baseVal * 1e9,
                "t" => baseVal * 1e12,
                "qa" => baseVal * 1e15,
                "qi" => baseVal * 1e18,
                "sx" => baseVal * 1e21,
                "sp" => baseVal * 1e24,
                "oc" => baseVal * 1e27,
                "no" => baseVal * 1e30,
                "dc" => baseVal * 1e33,
                _ => baseVal
            };
        }

        public static string FormatShortNumber(double value)
        {
            if (value <= 0) return "0";
            string[] suffixes = new string[] { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
            int idx = 0;
            double num = value;

            while (num >= 1000.0 && idx < suffixes.Length - 1)
            {
                num /= 1000.0;
                idx++;
            }

            if (idx == 0) return Math.Round(num).ToString(CultureInfo.InvariantCulture);
            return num.ToString("0.###", CultureInfo.InvariantCulture) + suffixes[idx];
        }

        public static string FormatTime(long totalSeconds)
        {
            if (totalSeconds <= 0) return "00h 00m 00s";

            long days = totalSeconds / 86400;
            long rem = totalSeconds % 86400;
            long hours = rem / 3600;
            rem %= 3600;
            long mins = rem / 60;
            long secs = rem % 60;

            if (days > 0)
            {
                return $"{days}d {hours:D2}h {mins:D2}m {secs:D2}s";
            }
            return $"{hours:D2}h {mins:D2}m {secs:D2}s";
        }

        public long CalculateSeconds(double current, double target, double gain, double interval, out long ticks)
        {
            double needed = target - current;
            double rawTicks = Math.Ceiling(needed / gain);
            ticks = (long)rawTicks;
            return (long)Math.Ceiling(rawTicks * interval);
        }
    }
}
