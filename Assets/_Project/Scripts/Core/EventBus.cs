using System;

namespace IdleCityTycoon.Core
{
    public static class EventBus
    {
        public static event Action<double> OnCashChanged;
        public static event Action<double> OnIncomeChanged;
        public static event Action<string, string, int> OnUpgradePurchased;
        public static event Action<string> OnModuleUnlocked;
        public static event Action<ModuleConfig> OnModuleCompleted;
        public static event Action<CityConfig> OnCityCompleted;
        public static event Action<double> OnRewardedOfferAvailable;
        public static event Action<double, double> OnOutOfCash;
        public static event Action<string> OnNotification;
        public static event Action OnStateReloaded;

        public static void RaiseCashChanged(double cash) => OnCashChanged?.Invoke(cash);
        public static void RaiseIncomeChanged(double income) => OnIncomeChanged?.Invoke(income);
        public static void RaiseUpgradePurchased(string moduleId, string upgradeId, int level) => OnUpgradePurchased?.Invoke(moduleId, upgradeId, level);
        public static void RaiseModuleUnlocked(string moduleId) => OnModuleUnlocked?.Invoke(moduleId);
        public static void RaiseModuleCompleted(ModuleConfig module) => OnModuleCompleted?.Invoke(module);
        public static void RaiseCityCompleted(CityConfig city) => OnCityCompleted?.Invoke(city);
        public static void RaiseRewardedOfferAvailable(double amount) => OnRewardedOfferAvailable?.Invoke(amount);
        public static void RaiseOutOfCash(double targetCost, double rewardAmount) => OnOutOfCash?.Invoke(targetCost, rewardAmount);
        public static void RaiseNotification(string message) => OnNotification?.Invoke(message);
        public static void RaiseStateReloaded() => OnStateReloaded?.Invoke();

        public static void ClearAll()
        {
            OnCashChanged = null; OnIncomeChanged = null; OnUpgradePurchased = null;
            OnModuleUnlocked = null; OnModuleCompleted = null; OnCityCompleted = null;
            OnRewardedOfferAvailable = null; OnOutOfCash = null; OnNotification = null; OnStateReloaded = null;
        }
    }
}
