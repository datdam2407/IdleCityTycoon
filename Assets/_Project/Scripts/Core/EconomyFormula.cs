using System;

namespace IdleCityTycoon.Core
{
    public static class EconomyFormula
    {
        public static double GetUpgradeCost(UpgradeConfig cfg, int currentLevel)
        {
            if (cfg == null) return 0;
            double mult = cfg.costMultiplier <= 0 ? 1.0 : cfg.costMultiplier;
            return Math.Round(cfg.baseCost * Math.Pow(mult, currentLevel));
        }

        public static double GetUpgradeIncomePerSec(UpgradeConfig cfg, int currentLevel)
        {
            if (cfg == null || currentLevel <= 0 || cfg.baseIncomePerSec <= 0) return 0;
            double mult = cfg.incomeMultiplier <= 0 ? 1.0 : cfg.incomeMultiplier;
            return cfg.baseIncomePerSec * Math.Pow(mult, currentLevel - 1);
        }

        public static double CalculateRewardedAdCash(double incomePerSec, double nextTargetCost, AdsConfig ads)
        {
            double t = ads != null ? ads.rewardedTimeMultiplierT : 240;
            double k = ads != null ? ads.rewardedCapRatioK : 0.4;
            double capByNextUpgrade = Math.Max(50, Math.Round(nextTargetCost * k));
            if (incomePerSec <= 0) return capByNextUpgrade;
            return Math.Max(25, Math.Min(Math.Round(incomePerSec * t), capByNextUpgrade));
        }
    }
}
