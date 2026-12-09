using System;
using System.Collections.Concurrent;
using UnityEngine;
using UnityEngine.SceneManagement;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

public class AdsManager : MonoBehaviour
{
    public static AdsManager Instance { get; private set; }

    // ТОЛЬКО тестовые ID Google. Настоящие ID для проверки использовать нельзя!
    private const string BannerUnitId       = "ca-app-pub-3940256099942544/6300978111";
    private const string InterstitialUnitId = "ca-app-pub-3940256099942544/1033173712";
    private const string RewardedUnitId     = "ca-app-pub-3940256099942544/5224354917";

    private const string MenuSceneName = "Main Menu";
    private const float InterstitialMinInterval = 180f;   // 3 минуты

    // Callbacks рекламы могут прийти не из главного потока: складываем в очередь и выполняем в Update
    private readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();
    private float lastInterstitialTime = float.NegativeInfinity;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("AdsManager").AddComponent<AdsManager>();
    }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        InitSdk();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        while (mainThreadQueue.TryDequeue(out Action action))
            action?.Invoke();
    }

    private void Enqueue(Action a) { mainThreadQueue.Enqueue(a); }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == MenuSceneName) ShowBanner();
        else HideBanner();
    }

#if GOOGLE_MOBILE_ADS
    private BannerView banner;
    private InterstitialAd interstitial;
    private RewardedAd rewarded;
    private bool initialized;

    private void InitSdk()
    {
        MobileAds.Initialize(status =>
        {
            Enqueue(() =>
            {
                initialized = true;
                Debug.Log("[Ads] SDK initialized");
                LoadInterstitial();
                LoadRewarded();
                if (SceneManager.GetActiveScene().name == MenuSceneName) ShowBanner();
            });
        });
    }

    // ---------- Banner (меню) ----------
    private void ShowBanner()
    {
        if (!initialized || banner != null) return;
        banner = new BannerView(BannerUnitId, AdSize.Banner, AdPosition.Bottom);
        banner.LoadAd(new AdRequest());
        Debug.Log("[Ads] Banner shown (menu)");
    }

    private void HideBanner()
    {
        if (banner == null) return;
        banner.Destroy();
        banner = null;
        Debug.Log("[Ads] Banner hidden");
    }

    // ---------- Interstitial (между уровнями) ----------
    private void LoadInterstitial()
    {
        if (interstitial != null) { interstitial.Destroy(); interstitial = null; }

        InterstitialAd.Load(InterstitialUnitId, new AdRequest(), (InterstitialAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning("[Ads] Interstitial load failed: " + error);
                return;
            }
            interstitial = ad;
            Debug.Log("[Ads] Interstitial loaded");
        });
    }

    // Показывает рекламу (если можно) и потом вызывает next. Если нельзя, next вызывается сразу.
    public void ShowInterstitialThen(Action next)
    {
        float since = Time.realtimeSinceStartup - lastInterstitialTime;

        if (interstitial == null || !interstitial.CanShowAd() || since < InterstitialMinInterval)
        {
            Debug.Log("[Ads] Interstitial skipped (not ready or less than 3 min since last)");
            next?.Invoke();
            return;
        }

        InterstitialAd ad = interstitial;
        interstitial = null;
        lastInterstitialTime = Time.realtimeSinceStartup;

        ad.OnAdFullScreenContentClosed += () => Enqueue(() => { ad.Destroy(); LoadInterstitial(); next?.Invoke(); });
        ad.OnAdFullScreenContentFailed += (AdError e) => Enqueue(() => { ad.Destroy(); LoadInterstitial(); next?.Invoke(); });

        Debug.Log("[Ads] Interstitial shown (between levels)");
        ad.Show();
    }

    // ---------- Rewarded (бонус) ----------
    private void LoadRewarded()
    {
        if (rewarded != null) { rewarded.Destroy(); rewarded = null; }

        RewardedAd.Load(RewardedUnitId, new AdRequest(), (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning("[Ads] Rewarded load failed: " + error);
                return;
            }
            rewarded = ad;
            Debug.Log("[Ads] Rewarded loaded");
        });
    }

    public bool IsRewardedReady
    {
        get { return rewarded != null && rewarded.CanShowAd(); }
    }

    // onReward вызывается ТОЛЬКО когда игрок досмотрел и заработал награду
    public bool ShowRewarded(Action onReward)
    {
        if (!IsRewardedReady) return false;

        RewardedAd ad = rewarded;
        rewarded = null;

        ad.OnAdFullScreenContentClosed += () => Enqueue(() => { ad.Destroy(); LoadRewarded(); });
        ad.OnAdFullScreenContentFailed += (AdError e) => Enqueue(() => { ad.Destroy(); LoadRewarded(); });

        ad.Show((Reward reward) =>
        {
            Debug.Log("[Ads] Reward earned");
            Enqueue(() => onReward?.Invoke());   // награда ТОЛЬКО здесь
        });
        return true;
    }

#else
    private void InitSdk()
    {
        Debug.LogWarning("[Ads] Google Mobile Ads SDK не найден (нет символа GOOGLE_MOBILE_ADS). Работает заглушка без показа рекламы.");
    }

    private void ShowBanner() { }
    private void HideBanner() { }

    public void ShowInterstitialThen(Action next) { next?.Invoke(); }

    public bool IsRewardedReady { get { return false; } }

    public bool ShowRewarded(Action onReward) { return false; }
#endif
}