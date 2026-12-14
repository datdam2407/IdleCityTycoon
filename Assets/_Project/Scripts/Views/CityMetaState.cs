using System;
using System.Collections.Generic;
using IdleCityTycoon.Core;
using IdleCityTycoon.Modules;
using UnityEngine;

namespace IdleCityTycoon.Views
{
    [Serializable]
    public class CozyMetaSave
    {
        public int gems = 20;
        public int coins = 10;
        public int ideas = 5;
        public int day = 1;
        public int completedQuests = 0;
        public int dailyStreak = 1;
        public bool dailyClaimedToday = false;
        public int adsForGemCount = 0;
        public int freeHireTickets = 3;
        public int seniorHireTickets = 1;
        public double totalIncomeRecorded = 0;
        public double lastDayIncome = 0;
        public int questActionCount = 0;
        public int questGoalCount = 2;
        public List<string> ownedManagers = new List<string>();
        public List<string> ownedVips = new List<string>();
        public List<string> researchedIds = new List<string>();
    }

    public class CityMetaState
    {
        private const string PrefKey = "cozy_city_meta_v1";
        private readonly GameStateManager _game;
        public CozyMetaSave Data { get; private set; }

        public float X2CashSeconds;
        public float SpeedX3Seconds;
        public float ExpandSecondsRemaining;
        public float ExpandTotalSeconds = 300f;
        public string ExpandingModuleId = "";
        public float DeliverySeconds = 90f;
        public bool ShowResearched = true;
        public bool UpgradeMaxMode = false;

        private float _dayClock;
        private double _currentDayIncome;

        public int TotalCityQuests => 40;
        public bool IsQuestReady => Data.questActionCount >= Data.questGoalCount;

        public CityMetaState(GameStateManager game)
        {
            _game = game;
            Load();
            EventBus.OnUpgradePurchased += (_, __, ___) => RegisterQuestStep();
            EventBus.OnModuleUnlocked += _ => RegisterQuestStep();
        }

        public void Load()
        {
            string json = PlayerPrefs.GetString(PrefKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { Data = JsonUtility.FromJson<CozyMetaSave>(json); } catch { Data = null; }
            }
            if (Data == null) Data = new CozyMetaSave();
        }

        public void Save()
        {
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public void ResetAll()
        {
            Data = new CozyMetaSave();
            X2CashSeconds = 0f; SpeedX3Seconds = 0f;
            ExpandSecondsRemaining = 0f; ExpandingModuleId = "";
            Save();
        }

        public double GetMetaBonusMultiplier()
        {
            double mult = 1.0 + Data.ownedManagers.Count * 0.10 + Data.researchedIds.Count * 0.15;
            if (X2CashSeconds > 0f) mult *= 2.0;
            if (SpeedX3Seconds > 0f) mult *= 3.0;
            return mult;
        }

        public double GetDisplayedIncomePerSec() => _game.GetTotalIncomePerSec() * GetMetaBonusMultiplier();

        public void Tick(float dt)
        {
            double baseInc = _game.GetTotalIncomePerSec();
            double extraMult = GetMetaBonusMultiplier() - 1.0;
            if (baseInc > 0 && extraMult > 0)
            {
                double extra = baseInc * extraMult * dt;
                _game.SaveData.totalCash += extra;
                EventBus.RaiseCashChanged(_game.SaveData.totalCash);
            }

            double earned = GetDisplayedIncomePerSec() * dt;
            if (earned > 0)
            {
                Data.totalIncomeRecorded += earned;
                _currentDayIncome += earned;
            }

            _dayClock += dt;
            if (_dayClock >= 90f)
            {
                _dayClock = 0f;
                Data.day++;
                Data.lastDayIncome = Math.Max(Data.lastDayIncome, _currentDayIncome);
                _currentDayIncome = 0;
                Save();
            }

            if (X2CashSeconds > 0f) X2CashSeconds = Mathf.Max(0f, X2CashSeconds - dt);
            if (SpeedX3Seconds > 0f) SpeedX3Seconds = Mathf.Max(0f, SpeedX3Seconds - dt);

            DeliverySeconds -= dt;
            if (DeliverySeconds <= 0f)
            {
                DeliverySeconds = 90f;
                Data.ideas += 1;
                Save();
                EventBus.RaiseNotification("Xe giao hàng đã tới! +1 Bóng đèn ý tưởng");
            }

            if (!string.IsNullOrEmpty(ExpandingModuleId) && ExpandSecondsRemaining > 0f)
            {
                ExpandSecondsRemaining -= dt;
                if (ExpandSecondsRemaining <= 0f) CompleteExpansion();
            }
        }

        private void RegisterQuestStep()
        {
            Data.questActionCount++;
            Save();
        }

        public string GetActiveQuestDescription()
        {
            var city = _game.GetCurrentCity();
            foreach (var m in city.modules)
            {
                var st = _game.SaveData.GetOrCreateModule(m.moduleId);
                if (!st.isUnlocked) return "Mở khu " + m.moduleName;
                foreach (var u in m.upgrades)
                {
                    if (_game.SaveData.GetUpgradeLevel(m.moduleId, u.upgradeId) < u.maxLevel)
                        return "Nâng cấp " + u.name;
                }
            }
            return "Mua xe " + city.transitionCar.carName;
        }

        public double GetActiveQuestReward() => Math.Max(250, Math.Round(1000 * Math.Pow(1.22, Data.completedQuests)));

        public bool ClaimActiveQuest()
        {
            if (!IsQuestReady) return false;
            double reward = GetActiveQuestReward();
            _game.SaveData.totalCash += reward;
            Data.completedQuests = Mathf.Min(TotalCityQuests, Data.completedQuests + 1);
            Data.ideas += 2;
            Data.coins += 5;
            Data.questActionCount = 0;
            Data.questGoalCount = Mathf.Min(10, 2 + Data.completedQuests / 3);
            _game.SaveNow();
            Save();
            EventBus.RaiseCashChanged(_game.SaveData.totalCash);
            EventBus.RaiseNotification("Nhận thưởng nhiệm vụ: +$" + BigNumberFormatter.Format(reward) + " & +2 Ý tưởng!");
            return true;
        }

        public void ActivateX2CashAd()
        {
            X2CashSeconds += 1800f;
            Data.adsForGemCount++;
            if (Data.adsForGemCount >= 3)
            {
                Data.adsForGemCount = 0;
                Data.gems += 15;
                EventBus.RaiseNotification("Đã xem 3 QC! Thưởng thêm +15 Kim cương!");
            }
            else EventBus.RaiseNotification("Đã kích hoạt X2 Tiền trong 30 phút!");
            Save();
        }

        public void ActivateSpeedX3Ad()
        {
            SpeedX3Seconds += 600f;
            EventBus.RaiseNotification("Đã tăng tốc +200% (x3) trong 10 phút!");
            Save();
        }

        public bool StartExpandModule(string modId, float durationSeconds = 300f)
        {
            if (!string.IsNullOrEmpty(ExpandingModuleId))
            {
                EventBus.RaiseNotification("Đang thi công khu vực khác! Hãy bấm Bỏ qua chờ.");
                return false;
            }
            var mod = _game.GetCurrentCity().modules.Find(m => m.moduleId == modId);
            if (mod == null) return false;
            var st = _game.SaveData.GetOrCreateModule(modId);
            if (st.isUnlocked) return false;
            if (_game.SaveData.totalCash < mod.unlockCost)
            {
                EventBus.RaiseOutOfCash(mod.unlockCost, _game.GetCurrentRewardedAdAmount());
                return false;
            }
            _game.SaveData.totalCash -= mod.unlockCost;
            ExpandingModuleId = modId;
            ExpandTotalSeconds = durationSeconds;
            ExpandSecondsRemaining = durationSeconds;
            _game.SaveNow();
            EventBus.RaiseCashChanged(_game.SaveData.totalCash);
            EventBus.RaiseNotification("Bắt đầu thi công " + mod.moduleName + "!");
            return true;
        }

        public bool SkipExpandWithIdeas()
        {
            if (string.IsNullOrEmpty(ExpandingModuleId)) return false;
            if (Data.ideas < 5) { EventBus.RaiseNotification("Cần 5 Bóng đèn ý tưởng để bỏ qua!"); return false; }
            Data.ideas -= 5;
            CompleteExpansion();
            return true;
        }

        public void SkipExpandWithAd()
        {
            if (string.IsNullOrEmpty(ExpandingModuleId)) return;
            ExpandSecondsRemaining -= 900f;
            if (ExpandSecondsRemaining <= 0f) CompleteExpansion();
            else EventBus.RaiseNotification("Đã tua nhanh 15 phút xây dựng!");
        }

        private void CompleteExpansion()
        {
            string modId = ExpandingModuleId;
            ExpandingModuleId = "";
            ExpandSecondsRemaining = 0f;
            var st = _game.SaveData.GetOrCreateModule(modId);
            st.isUnlocked = true;
            _game.RecalculateIncome();
            _game.SaveNow();
            Save();
            EventBus.RaiseModuleUnlocked(modId);
            EventBus.RaiseNotification("Hoàn tất mở rộng khu vực mới!");
        }

        public bool ClaimDailyLogin()
        {
            if (Data.dailyClaimedToday) { EventBus.RaiseNotification("Bạn đã nhận quà điểm danh hôm nay!"); return false; }
            Data.dailyClaimedToday = true;
            if (Data.dailyStreak == 4) Data.gems += 50;
            else if (Data.dailyStreak == 8) Data.gems += 100;
            else if (Data.dailyStreak <= 3) Data.freeHireTickets += Data.dailyStreak;
            else Data.seniorHireTickets += 1;
            Data.dailyStreak = (Data.dailyStreak % 10) + 1;
            Save();
            EventBus.RaiseNotification("Đã nhận thưởng Điểm danh hàng ngày!");
            return true;
        }

        public List<string> PerformHire(bool isSenior)
        {
            string[] pool = { "Barista Anna", "Chef Kenji", "Mgr Marco", "Sales Lisa", "Guard Leo", "Chef Chloe", "VIP Mia", "Host Max" };
            var res = new List<string>();
            int count = isSenior ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                string pick = pool[UnityEngine.Random.Range(0, pool.Length)];
                if (!Data.ownedManagers.Contains(pick)) Data.ownedManagers.Add(pick);
                res.Add(pick);
            }
            Save();
            return res;
        }

        public bool BuyResearch(string id, int currencyType, double cost)
        {
            if (Data.researchedIds.Contains(id)) return false;
            if (currencyType == 0)
            {
                if (_game.SaveData.totalCash < cost) { EventBus.RaiseOutOfCash(cost, _game.GetCurrentRewardedAdAmount()); return false; }
                _game.SaveData.totalCash -= cost;
                EventBus.RaiseCashChanged(_game.SaveData.totalCash);
            }
            else if (currencyType == 1)
            {
                if (Data.ideas < (int)cost) { EventBus.RaiseNotification("Chưa đủ Bóng đèn ý tưởng!"); return false; }
                Data.ideas -= (int)cost;
            }
            else
            {
                if (Data.gems < (int)cost) { EventBus.RaiseNotification("Chưa đủ Kim cương! Xem QC X2 để nhận thêm."); return false; }
                Data.gems -= (int)cost;
            }
            Data.researchedIds.Add(id);
            _game.SaveNow();
            Save();
            EventBus.RaiseNotification("Nghiên cứu thành công! (+15% thu nhập toàn thành phố)");
            return true;
        }

        public int GetTotalEmployees()
        {
            int count = 1 + Data.ownedManagers.Count;
            foreach (var m in _game.GetCurrentCity().modules)
                foreach (var u in m.upgrades)
                    if (u.category == "Staff") count += _game.SaveData.GetUpgradeLevel(m.moduleId, u.upgradeId);
            return count;
        }

        public static string FormatTimer(float sec)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(sec));
            int h = s / 3600; int m = (s % 3600) / 60; int r = s % 60;
            return h > 0 ? h.ToString("00") + ":" + m.ToString("00") + ":" + r.ToString("00") : "00:" + m.ToString("00") + ":" + r.ToString("00");
        }
    }
}
