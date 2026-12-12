using System;
using System.Collections.Generic;

namespace IdleCityTycoon.Core
{
    [Serializable] public class GameConfigRoot { public AdsConfig adsConfig; public List<CityConfig> cities; }
    [Serializable] public class AdsConfig { public float interstitialGracePeriodSeconds = 180f; public float interstitialCooldownSeconds = 90f; public float rewardedOfferIntervalSeconds = 300f; public double rewardedTimeMultiplierT = 240; public double rewardedCapRatioK = 0.4; }
    [Serializable] public class CityConfig { public int cityId; public string cityName; public string theme; public double startingCash; public int nextCityId; public CarConfig transitionCar; public List<ModuleConfig> modules; }
    [Serializable] public class CarConfig { public string carId; public string carName; public double unlockCost; public string prefabKey; }
    [Serializable] public class ModuleConfig { public string moduleId; public string moduleName; public string moduleType; public int unlockOrder; public double unlockCost; public bool triggerInterstitialOnComplete; public List<UpgradeConfig> upgrades; }
    [Serializable] public class UpgradeConfig { public string upgradeId; public string name; public string category; public double baseCost; public double costMultiplier; public int maxLevel; public double baseIncomePerSec; public double incomeMultiplier; public double globalIncomeBonusPercent; }
}
