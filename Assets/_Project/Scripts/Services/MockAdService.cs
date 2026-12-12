using System;
using IdleCityTycoon.Core;
using UnityEngine;

namespace IdleCityTycoon.Services
{
    public interface IAdService
    {
        bool TickAndCheckRewardOffer(float deltaTime);
        void TryShowInterstitial(string placementReason);
        void ShowRewarded(string placementReason, Action onRewardEarned);
    }

    public class MockAdService : IAdService
    {
        private readonly AdsConfig _cfg;
        private float _sessionTime;
        private float _lastInterstitialTime = -9999f;
        private float _rewardOfferTimer;

        public MockAdService(AdsConfig cfg) => _cfg = cfg ?? new AdsConfig();

        public bool TickAndCheckRewardOffer(float deltaTime)
        {
            _sessionTime += deltaTime;
            _rewardOfferTimer += deltaTime;
            if (_rewardOfferTimer >= _cfg.rewardedOfferIntervalSeconds) { _rewardOfferTimer = 0f; return true; }
            return false;
        }

        public void TryShowInterstitial(string placementReason)
        {
            if (_sessionTime < _cfg.interstitialGracePeriodSeconds) return;
            if (_sessionTime - _lastInterstitialTime < _cfg.interstitialCooldownSeconds) return;
            _lastInterstitialTime = _sessionTime;
            Debug.Log($"[MockAds] INTERSTITIAL: {placementReason}");
            EventBus.RaiseNotification($"[MOCK INTERSTITIAL AD] {placementReason}");
        }

        public void ShowRewarded(string placementReason, Action onRewardEarned)
        {
            Debug.Log($"[MockAds] REWARDED: {placementReason}");
            onRewardEarned?.Invoke();
        }
    }
}
