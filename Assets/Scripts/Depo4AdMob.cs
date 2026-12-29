using System;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

/// <summary>
/// Loads Google test interstitial ads and displays one at the Game Over transition.
/// Replace the test IDs only when the app owner/adult account holder supplies approved IDs.
/// </summary>
public sealed class Depo4AdMob : MonoBehaviour
{
#if UNITY_ANDROID
    private const string InterstitialUnitId = "ca-app-pub-3940256099942544/1033173712";
#else
    private const string InterstitialUnitId = "unused";
#endif

    private InterstitialAd interstitial;
    private bool initialized;
    private bool loading;
    private bool pendingGameOver;
    private bool showing;
    private int loadRetries;

    private void Start()
    {
#if UNITY_ANDROID
        MobileAds.Initialize((InitializationStatus status) =>
        {
            if (status == null)
            {
                Debug.LogError("[AdMob] SDK initialization returned no status.");
                return;
            }

            initialized = true;
            Debug.Log("[AdMob] Google Mobile Ads initialized. Loading test interstitial.");
            LoadInterstitial();
        });
#else
        Debug.Log("[AdMob] Interstitial ads are configured for Android builds.");
#endif
    }

    public void ShowGameOverAd()
    {
#if UNITY_ANDROID
        pendingGameOver = true;
        TryShowInterstitial();
#endif
    }

    private void LoadInterstitial()
    {
#if UNITY_ANDROID
        if (!initialized || loading || interstitial != null) return;
        loading = true;

        InterstitialAd.Load(InterstitialUnitId, new AdRequest(),
            (InterstitialAd ad, LoadAdError error) =>
            {
                loading = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[AdMob] Test interstitial load failed: " + error);
                    if (loadRetries < 2)
                    {
                        loadRetries++;
                        Invoke(nameof(LoadInterstitial), 15f);
                    }
                    return;
                }

                loadRetries = 0;
                interstitial = ad;
                RegisterAdEvents(ad);
                Debug.Log("[AdMob] Test interstitial is ready.");
                TryShowInterstitial();
            });
#endif
    }

    private void TryShowInterstitial()
    {
#if UNITY_ANDROID
        if (!pendingGameOver || showing || interstitial == null || !interstitial.CanShowAd())
            return;

        pendingGameOver = false;
        showing = true;
        Debug.Log("[AdMob] Showing test interstitial after Game Over.");
        interstitial.Show();
#endif
    }

    private void RegisterAdEvents(InterstitialAd ad)
    {
        ad.OnAdFullScreenContentClosed += () =>
        {
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                showing = false;
                DestroyCurrentAd();
                LoadInterstitial();
            });
        };

        ad.OnAdFullScreenContentFailed += (AdError error) =>
        {
            Debug.LogWarning("[AdMob] Interstitial failed to open: " + error);
            MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                showing = false;
                DestroyCurrentAd();
                LoadInterstitial();
            });
        };
    }

    private void DestroyCurrentAd()
    {
        if (interstitial == null) return;
        interstitial.Destroy();
        interstitial = null;
    }

    private void OnDestroy()
    {
        CancelInvoke(nameof(LoadInterstitial));
        DestroyCurrentAd();
    }
}
