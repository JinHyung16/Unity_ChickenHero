using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

public static class Ads
{
    private const string LiveRewardedId = "ca-app-pub-8565031548250803/4594100405";
    private const string LiveInterstitialId = "ca-app-pub-8565031548250803/6832095981";

    private static string RewardedId => Debug.isDebugBuild ? "ca-app-pub-3940256099942544/5224354917" : LiveRewardedId;
    private static string InterstitialId => Debug.isDebugBuild ? "ca-app-pub-3940256099942544/1033173712" : LiveInterstitialId;

    private static RewardedAd rewarded;
    private static InterstitialAd interstitial;
    private static bool ready, started;
    private static float nextLoad;

    public static void Init()
    {
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        if (Application.isEditor) { Start(); return; }
        ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
            {
                if (updateError != null || formError != null) Debug.LogWarning($"consent: {updateError?.Message} {formError?.Message}");
                if (ConsentInformation.CanRequestAds()) Start();
            }));
        if (ConsentInformation.CanRequestAds()) Start();
    }

    private static void Start()
    {
        if (started) return;
        started = true;
        MobileAds.Initialize(_ => { ready = true; Load(); });
    }

    public static bool RewardReady
    {
        get
        {
            if (rewarded != null && rewarded.CanShowAd()) return true;
            Load();
            return false;
        }
    }

    private static void Load()
    {
        if (!ready || Time.realtimeSinceStartup < nextLoad) return;
        nextLoad = Time.realtimeSinceStartup + 10f;
        if (rewarded == null) RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) => rewarded = ad);
        if (interstitial == null && InterstitialId.Length > 0) InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) => interstitial = ad);
    }

    public static void ShowReward(Action done)
    {
        if (!RewardReady) return;
        var ad = rewarded;
        rewarded = null;
        bool earned = false;
        Action close = () => { ad.Destroy(); nextLoad = 0f; Load(); if (earned) done(); };
        ad.OnAdFullScreenContentClosed += close;
        ad.OnAdFullScreenContentFailed += error => close();
        ad.Show(_ => earned = true);
    }

    public static void ShowInterstitial()
    {
        var ad = interstitial;
        if (ad == null || !ad.CanShowAd()) { Load(); return; }
        interstitial = null;
        ad.OnAdFullScreenContentClosed += () => { ad.Destroy(); nextLoad = 0f; Load(); };
        ad.Show();
    }
}
