using System;
using IdleCityTycoon.Core;
using IdleCityTycoon.Services;

namespace IdleCityTycoon.Modules
{
    public class GameStateManager
    {
        public GameConfigRoot Config { get; }
        public PlayerSaveData SaveData { get; private set; }
        private readonly LocalSaveManager _saveManager;
        private readonly IAdService _adService;
        private float _autoSaveTimer;
        private double _cachedIncomePerSec;

        public GameStateManager(GameConfigRoot config, LocalSaveManager saveManager, IAdService adService)
        {
            Config = config; _saveManager = saveManager; _adService = adService;
        }

        public void Initialize()
        {
            var firstCity = Config.cities[0];
            SaveData = _saveManager.LoadOrCreate(firstCity.cityId, firstCity.startingCash);
            EnsureStarterModulesUnlocked();
            RecalculateIncome();
            EventBus.RaiseStateReloaded();
        }

        public void ApplyExternalSaveData(PlayerSaveData newData)
        {
            SaveData = newData; EnsureStarterModulesUnlocked(); RecalculateIncome();
            _saveManager.Save(SaveData); EventBus.RaiseStateReloaded();
        }

        public CityConfig GetCurrentCity()
        {
            foreach (var c in Config.cities) if (c.cityId == SaveData.currentCityId) return c;
            return Config.cities[0];
        }

        public double GetTotalIncomePerSec() => _cachedIncomePerSec;
        public void SaveNow() => _saveManager.Save(SaveData);

        public void Tick(float deltaTime)
        {
            if (_cachedIncomePerSec > 0) { SaveData.totalCash += _cachedIncomePerSec * deltaTime; EventBus.RaiseCashChanged(SaveData.totalCash); }
            _autoSaveTimer += deltaTime;
            if (_autoSaveTimer >= 30f) { _autoSaveTimer = 0f; SaveNow(); }
            if (_adService.TickAndCheckRewardOffer(deltaTime)) EventBus.RaiseRewardedOfferAvailable(GetCurrentRewardedAdAmount());
        }

        public double GetGlobalBonusMultiplier()
        {
            double bonusPercent = 0;
            foreach (var mod in GetCurrentCity().modules)
            {
                if (!string.Equals(mod.moduleType, "Decoration", StringComparison.OrdinalIgnoreCase)) continue;
                if (!SaveData.GetOrCreateModule(mod.moduleId).isUnlocked) continue;
                foreach (var upg in mod.upgrades)
                {
                    int lvl = SaveData.GetUpgradeLevel(mod.moduleId, upg.upgradeId);
                    if (lvl > 0) bonusPercent += upg.globalIncomeBonusPercent * lvl;
                }
            }
            return 1.0 + (bonusPercent / 100.0);
        }

        public void RecalculateIncome()
        {
            double baseIncome = 0;
            foreach (var mod in GetCurrentCity().modules)
            {
                if (!string.Equals(mod.moduleType, "Service", StringComparison.OrdinalIgnoreCase)) continue;
                if (!SaveData.GetOrCreateModule(mod.moduleId).isUnlocked) continue;
                foreach (var upg in mod.upgrades)
                    baseIncome += EconomyFormula.GetUpgradeIncomePerSec(upg, SaveData.GetUpgradeLevel(mod.moduleId, upg.upgradeId));
            }
            _cachedIncomePerSec = baseIncome * GetGlobalBonusMultiplier();
            EventBus.RaiseIncomeChanged(_cachedIncomePerSec);
        }

        public bool TryUnlockModule(string moduleId)
        {
            var mod = FindModuleConfig(moduleId);
            if (mod == null) return false;
            var state = SaveData.GetOrCreateModule(moduleId);
            if (state.isUnlocked) return true;
            if (SaveData.totalCash < mod.unlockCost) { TriggerOutOfCash(mod.unlockCost); return false; }
            SaveData.totalCash -= mod.unlockCost;
            state.isUnlocked = true;
            RecalculateIncome(); SaveNow();
            EventBus.RaiseCashChanged(SaveData.totalCash);
            EventBus.RaiseModuleUnlocked(moduleId);
            EventBus.RaiseNotification($"Đã mở khóa {mod.moduleName}!");
            return true;
        }

        public bool TryBuyUpgrade(string moduleId, string upgradeId)
        {
            var mod = FindModuleConfig(moduleId);
            if (mod == null) return false;
            var state = SaveData.GetOrCreateModule(moduleId);
            if (!state.isUnlocked) return false;
            UpgradeConfig upgCfg = null;
            foreach (var u in mod.upgrades) if (u.upgradeId == upgradeId) { upgCfg = u; break; }
            if (upgCfg == null) return false;
            int currentLevel = SaveData.GetUpgradeLevel(moduleId, upgradeId);
            if (currentLevel >= upgCfg.maxLevel) return false;
            double cost = EconomyFormula.GetUpgradeCost(upgCfg, currentLevel);
            if (SaveData.totalCash < cost) { TriggerOutOfCash(cost); return false; }

            SaveData.totalCash -= cost;
            int newLevel = currentLevel + 1;
            SaveData.SetUpgradeLevel(moduleId, upgradeId, newLevel);
            RecalculateIncome();
            EventBus.RaiseCashChanged(SaveData.totalCash);
            EventBus.RaiseUpgradePurchased(moduleId, upgradeId, newLevel);
            CheckModuleCompletion(mod, state);
            SaveNow();
            return true;
        }

        public bool AreAllModulesCompleted()
        {
            foreach (var mod in GetCurrentCity().modules)
                if (!SaveData.GetOrCreateModule(mod.moduleId).isCompleted) return false;
            return true;
        }

        public bool TryBuyTransitionCar()
        {
            var city = GetCurrentCity();
            if (!AreAllModulesCompleted()) { EventBus.RaiseNotification("Hãy hoàn thành tất cả công trình trước khi mua xe!"); return false; }
            if (SaveData.totalCash < city.transitionCar.unlockCost) { TriggerOutOfCash(city.transitionCar.unlockCost); return false; }

            SaveData.totalCash -= city.transitionCar.unlockCost;
            if (!SaveData.unlockedCars.Contains(city.transitionCar.carId)) SaveData.unlockedCars.Add(city.transitionCar.carId);
            _adService.TryShowInterstitial($"Hoàn thành {city.cityName} - Lái {city.transitionCar.carName} qua màn!");
            EventBus.RaiseCityCompleted(city);

            CityConfig nextCity = null;
            foreach (var c in Config.cities) if (c.cityId == city.nextCityId) { nextCity = c; break; }
            if (nextCity != null)
            {
                SaveData.currentCityId = nextCity.cityId;
                SaveData.totalCash = nextCity.startingCash;
                SaveData.moduleStates.Clear();
                EnsureStarterModulesUnlocked();
                RecalculateIncome();
                EventBus.RaiseNotification($"Chào mừng tới {nextCity.cityName}!");
            }
            else EventBus.RaiseNotification($"Chúc mừng! Bạn đã mua {city.transitionCar.carName} và phá đảo Thành phố {city.cityId}!");

            SaveNow(); EventBus.RaiseStateReloaded();
            return true;
        }

        public double GetCurrentRewardedAdAmount() => EconomyFormula.CalculateRewardedAdCash(_cachedIncomePerSec, GetNextRelevantTargetCost(), Config.adsConfig);

        public void WatchRewardedAdForCash(string reason, double customTargetCost = 0)
        {
            double target = customTargetCost > 0 ? customTargetCost : GetNextRelevantTargetCost();
            double reward = EconomyFormula.CalculateRewardedAdCash(_cachedIncomePerSec, target, Config.adsConfig);
            _adService.ShowRewarded(reason, () =>
            {
                SaveData.totalCash += reward; SaveNow();
                EventBus.RaiseCashChanged(SaveData.totalCash);
                EventBus.RaiseNotification($"+{BigNumberFormatter.Format(reward)} vàng từ quảng cáo!");
            });
        }

        private void CheckModuleCompletion(ModuleConfig mod, ModuleProgressState state)
        {
            if (state.isCompleted) return;
            foreach (var upg in mod.upgrades) if (SaveData.GetUpgradeLevel(mod.moduleId, upg.upgradeId) < upg.maxLevel) return;
            state.isCompleted = true;
            EventBus.RaiseModuleCompleted(mod);
            EventBus.RaiseNotification($"Hoàn thiện 100% {mod.moduleName}!");
            if (mod.triggerInterstitialOnComplete) _adService.TryShowInterstitial($"Hoàn thành mục {mod.moduleName}");
        }

        private void TriggerOutOfCash(double neededCost) => EventBus.RaiseOutOfCash(neededCost, EconomyFormula.CalculateRewardedAdCash(_cachedIncomePerSec, neededCost, Config.adsConfig));

        private double GetNextRelevantTargetCost()
        {
            var city = GetCurrentCity();
            double lowest = double.MaxValue;
            foreach (var mod in city.modules)
            {
                var state = SaveData.GetOrCreateModule(mod.moduleId);
                if (!state.isUnlocked) { if (mod.unlockCost > 0 && mod.unlockCost < lowest) lowest = mod.unlockCost; continue; }
                foreach (var upg in mod.upgrades)
                {
                    int lvl = SaveData.GetUpgradeLevel(mod.moduleId, upg.upgradeId);
                    if (lvl < upg.maxLevel) { double c = EconomyFormula.GetUpgradeCost(upg, lvl); if (c < lowest) lowest = c; }
                }
            }
            return lowest < double.MaxValue ? lowest : city.transitionCar.unlockCost;
        }

        private void EnsureStarterModulesUnlocked()
        {
            foreach (var mod in GetCurrentCity().modules)
                if (mod.unlockCost <= 0) SaveData.GetOrCreateModule(mod.moduleId).isUnlocked = true;
        }

        private ModuleConfig FindModuleConfig(string moduleId)
        {
            foreach (var m in GetCurrentCity().modules) if (m.moduleId == moduleId) return m;
            return null;
        }
    }
}
