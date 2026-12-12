using System;

namespace IdleCityTycoon.Core
{
    public static class BigNumberFormatter
    {
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "aa", "ab", "ac", "ad", "ae", "af", "ag" };

        public static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "0";
            if (value < 0) return "-" + Format(-value);
            if (value < 1000) return Math.Floor(value).ToString("0");
            int idx = 0;
            double scaled = value;
            while (scaled >= 1000 && idx < Suffixes.Length - 1) { scaled /= 1000.0; idx++; }
            return scaled >= 100 ? $"{scaled:0.#}{Suffixes[idx]}" : $"{scaled:0.##}{Suffixes[idx]}";
        }
    }
}
