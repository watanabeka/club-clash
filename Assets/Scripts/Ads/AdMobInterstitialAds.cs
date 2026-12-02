using System;
using System.Collections;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace ClubClash
{
    public sealed class AdMobInterstitialAds : MonoBehaviour, IInterstitialAds, IRewardedContinueAds
    {
        const float CacheLifetime = 55 * 60, LoadTimeout = 60, InterstitialSpacing = 45;
        ClubAdSettings settings;
        GameController game;
        InterstitialAd cached;
        bool prepared, consenting, initializing, initialized, loading, presenting, destroyed;
        bool audioWasPaused, adOpened;
        float nextInterstitialAt;
        int generation;
        float loadedAt, retryAt, consentRetryAt, loadStartedAt, retryDelay = 30;
        Action pendingClose;
        RewardedAd continueAd;
        bool continueLoading, continueEarned;
        int continueGeneration;
        float continueLoadedAt, continueRetryAt, continueLoadStarted;
        public bool ContinueReady => CanRequest && !presenting && !continueLoading && continueAd != null &&
            Time.realtimeSinceStartup - continueLoadedAt < CacheLifetime && continueAd.CanShowAd();

        public bool TrackingPromptPending { get; private set; }
        public bool FullScreenBusy => TrackingPromptPending || consenting || presenting;
        public bool InterstitialReady => game?.InterstitialsRemoved != true && Ready && Time.realtimeSinceStartup >= nextInterstitialAt;
        public int InterstitialOpenedCount { get; private set; }
        public bool PrivacyOptionsRequired => prepared &&
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        bool CanRequest => prepared && initialized && !consenting && ConsentInformation.CanRequestAds() &&
            Application.internetReachability != NetworkReachability.NotReachable;
        bool Ready => CanRequest && !presenting && cached != null &&
            Time.realtimeSinceStartup - loadedAt < CacheLifetime && cached.CanShowAd();

        IEnumerator Start()
        {
            // Desktop verification/capture runs must never make real ad requests.
            if (Application.isEditor || !Application.isMobilePlatform ||
                LaunchArguments.Has("-club-clash-smoke") || LaunchArguments.Has("-club-clash-store-capture")) yield break;
            game = GetComponent<GameController>();
            TrackingPromptPending = true;
            yield return StartupTrackingConsent.Run(new IosTrackingAuthorization(), () => TrackingPromptPending = false);
            settings = ClubAdSettings.Load();
#if UNITY_IOS
            const bool ios = true;
#else
            const bool ios = false;
#endif
            if (settings == null || !settings.Enabled || !settings.Valid(ios)) yield break;
            MobileAdsEventExecutor.Initialize();
            prepared = true;
            GatherConsent();
        }

        void Main(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
        {
            if (this != null && !destroyed) action();
        });

        void GatherConsent()
        {
            if (!prepared || consenting || presenting) return;
            if (game != null && game.ScreenState != GameScreen.Title) return;
            consenting = true;
            consentRetryAt = Time.realtimeSinceStartup + 60;
            try
            {
                ConsentInformation.Update(new ConsentRequestParameters
                {
                    TagForUnderAgeOfConsent = settings.UnderAgeOfConsent
                }, error => Main(() =>
                {
                    if (error != null)
                    {
                        Debug.LogWarning("[ClubAds] Consent update failed: " + error.Message);
                        consenting = false;
                        InitializeIfPermitted();
                        return;
                    }
                    try
                    {
                        ConsentForm.LoadAndShowConsentFormIfRequired(formError => Main(() =>
                        {
                            if (formError != null) Debug.LogWarning("[ClubAds] Consent form failed: " + formError.Message);
                            consenting = false;
                            InitializeIfPermitted();
                        }));
                    }
                    catch (Exception e) { Debug.LogWarning("[ClubAds] " + e.Message); consenting = false; InitializeIfPermitted(); }
                }));
            }
            catch (Exception e) { Debug.LogWarning("[ClubAds] " + e.Message); consenting = false; }
        }

        void InitializeIfPermitted()
        {
            if (!ConsentInformation.CanRequestAds() || initializing) return;
            if (initialized) { retryAt = 0; return; }
            initializing = true;
            try
            {
                MobileAds.SetRequestConfiguration(new RequestConfiguration
                {
                    TagForUnderAgeOfConsent = settings.UnderAgeOfConsent
                        ? TagForUnderAgeOfConsent.True : TagForUnderAgeOfConsent.False
                });
                MobileAds.Initialize(status => Main(() =>
                {
                    initializing = false;
                    if (status == null) return;
                    initialized = true;
                    Load();
                }));
            }
            catch (Exception e) { initializing = false; Debug.LogWarning("[ClubAds] " + e.Message); }
        }

        void Update()
        {
            if (!prepared || destroyed || presenting) return;
            if (!initialized && !initializing && !consenting && Time.realtimeSinceStartup >= consentRetryAt) GatherConsent();
            if (loading && Time.realtimeSinceStartup - loadStartedAt >= LoadTimeout)
            {
                generation++; loading = false; ScheduleRetry();
            }
            if (game?.InterstitialsRemoved == true)
            {
                if (cached != null || loading) ClearCache();
            }
            else if (CanRequest && Time.realtimeSinceStartup >= retryAt && !Ready) Load();
            if (continueLoading && Time.realtimeSinceStartup - continueLoadStarted >= LoadTimeout)
            {
                ClearContinue();
                continueRetryAt = Time.realtimeSinceStartup + 30;
            }
            if (CanRequest && Time.realtimeSinceStartup >= continueRetryAt && !ContinueReady) LoadContinue();
        }

        void Load()
        {
            if (game?.InterstitialsRemoved == true || !CanRequest || presenting || loading || Ready) return;
            ClearCache();
            loading = true;
            loadStartedAt = Time.realtimeSinceStartup;
            int requestGeneration = generation;
#if UNITY_IOS
            string id = settings.InterstitialId(true, Debug.isDebugBuild || LaunchArguments.IsIosSimulator);
#else
            string id = settings.InterstitialId(false, Debug.isDebugBuild);
#endif
            try
            {
                InterstitialAd.Load(id, new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (this == null || destroyed || requestGeneration != generation) { ad?.Destroy(); return; }
                    loading = false;
                    if (error != null || ad == null)
                    {
                        ad?.Destroy(); ScheduleRetry();
                        Debug.LogWarning("[ClubAds] Interstitial load failed: " + error);
                        return;
                    }
                    cached = ad;
                    loadedAt = Time.realtimeSinceStartup;
                    retryDelay = 30;
                    if(Debug.isDebugBuild)Debug.Log("[ClubAds] Interstitial ready.");
                    ad.OnAdFullScreenContentOpened += () => Main(() =>
                    {
                        if (!presenting || cached != ad) return;
                        adOpened = true;
                        InterstitialOpenedCount++;
                    });
                    ad.OnAdFullScreenContentClosed += () => Main(() => Finish(ad));
                    ad.OnAdFullScreenContentFailed += failure => Main(() => Finish(ad));
                }));
            }
            catch (Exception e) { loading = false; ScheduleRetry(); Debug.LogWarning("[ClubAds] " + e.Message); }
        }

        void LoadContinue()
        {
            if (continueLoading || presenting) return;
            string id = settings.RewardedContinueId(Debug.isDebugBuild || LaunchArguments.IsIosSimulator);
            if (string.IsNullOrEmpty(id)) return;
            ClearContinue();
            continueLoading = true;
            continueLoadStarted = Time.realtimeSinceStartup;
            int request = continueGeneration;
            try
            {
                RewardedAd.Load(id, new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (this == null || destroyed || request != continueGeneration) { ad?.Destroy(); return; }
                    continueLoading = false;
                    if (error != null || ad == null)
                    {
                        ad?.Destroy();
                        continueRetryAt = Time.realtimeSinceStartup + 30;
                        Debug.LogWarning("[ClubAds] Continue ad load failed: " + error);
                        return;
                    }
                    continueAd = ad;
                    continueLoadedAt = Time.realtimeSinceStartup;
                    ad.OnAdFullScreenContentOpened += () => Main(() =>
                    {
                        if (presenting && continueAd == ad) adOpened = true;
                    });
                    ad.OnAdFullScreenContentClosed += () => Main(() => EndContinue(ad, continueEarned));
                    ad.OnAdFullScreenContentFailed += _ => Main(() => EndContinue(ad, false));
                }));
            }
            catch (Exception e)
            {
                continueLoading = false;
                continueRetryAt = Time.realtimeSinceStartup + 30;
                Debug.LogWarning("[ClubAds] Continue ad: " + e.Message);
            }
        }

        public void ShowContinue(Action<bool> completed)
        {
            if (!ContinueReady) { completed?.Invoke(false); return; }
            var ad = continueAd;
            continueEarned = false;
            BeginPresentation(() =>
            {
                bool earned = continueEarned;
                continueEarned = false;
                completed?.Invoke(earned);
            });
            try { ad.Show(_ => Main(() => { if (presenting && continueAd == ad) continueEarned = true; })); }
            catch (Exception e) { Debug.LogWarning("[ClubAds] Continue ad: " + e.Message); EndContinue(ad, false); }
        }

        void EndContinue(RewardedAd ad, bool earned)
        {
            if (!presenting || continueAd != ad) return;
            continueEarned = earned;
            try { ClearContinue(); }
            finally { EndPresentation(); }
        }

        void ClearContinue()
        {
            continueGeneration++;
            continueLoading = false;
            var ad = continueAd;
            continueAd = null;
            ad?.Destroy();
        }

        void ScheduleRetry()
        {
            retryAt = Time.realtimeSinceStartup + retryDelay;
            retryDelay = Mathf.Min(retryDelay * 2, 300);
        }

        public void Show(Action closed)
        {
            // Never wait for a load at a result button: absence of an ad is a normal path.
            if (!InterstitialReady) { closed?.Invoke(); return; }
            var ad = cached;
            BeginPresentation(closed);
            try { ad.Show(); }
            catch (Exception e) { Debug.LogWarning("[ClubAds] " + e.Message); Finish(ad); }
        }

        void BeginPresentation(Action closed)
        {
            pendingClose = closed;
            adOpened = false;
            presenting = true;
            audioWasPaused = AudioListener.pause;
            AudioListener.pause = true;
        }

        void Finish(InterstitialAd ad)
        {
            if (!presenting || cached != ad) return;
            try { ClearCache(); }
            finally { EndPresentation(); }
        }

        void EndPresentation()
        {
            if (!presenting) return;
            var callback = pendingClose;
            pendingClose = null;
            presenting = false;
            if (adOpened) nextInterstitialAt = Time.realtimeSinceStartup + InterstitialSpacing;
            AudioListener.pause = audioWasPaused;
            retryAt = 0;
            // The next Update preloads a new, single-use ad after navigation.
            callback?.Invoke();
        }

        public void ShowPrivacyOptions(Action closed)
        {
            if (!PrivacyOptionsRequired || presenting) { closed?.Invoke(); return; }
            ClearCache();
            ClearContinue();
            BeginPresentation(closed);
            try
            {
                ConsentForm.ShowPrivacyOptionsForm(error => Main(() =>
                {
                    if (error != null) Debug.LogWarning("[ClubAds] Privacy form failed: " + error.Message);
                    EndPresentation();
                    InitializeIfPermitted();
                }));
            }
            catch (Exception e) { Debug.LogWarning("[ClubAds] " + e.Message); EndPresentation(); }
        }

        void ClearCache()
        {
            generation++;
            loading = false;
            var old = cached;
            cached = null;
            old?.Destroy();
        }

        void OnDestroy()
        {
            destroyed = true;
            ClearCache();
            ClearContinue();
            continueEarned = false;
            EndPresentation();
        }
    }
}
