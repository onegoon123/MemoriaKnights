using GoogleMobileAds.Api;
using System;
using UnityEngine;
using BackEnd;
using System.Threading.Tasks;

public static class AdMobManager
{
    private static RewardedAd rewardedAd;
    private static BannerView bannerView;
    private static string adUnitId = "ca-app-pub-5627500128444864/4740183527";
    //private static string adUnitId = "ca-app-pub-3940256099942544/5224354917"; // 테스트 ID

    // 배너 광고 테스트 ID
    private static string bannerAdUnitId = "ca-app-pub-5627500128444864/2583188817";

    // SDK 초기화 완료 여부
    public static bool IsSdkInitialized { get; private set; } = false;

    // 리워드 광고 초기화 완료 여부
    public static bool IsRewardedInitialized { get; private set; } = false;

    // SDK 초기화 (내부용)
    private static Task EnsureSdkInitialized()
    {
        var tcs = new TaskCompletionSource<bool>();
        if (IsSdkInitialized)
        {
            tcs.SetResult(true);
            return tcs.Task;
        }

        MobileAds.Initialize(initStatus =>
        {
            IsSdkInitialized = true;
            Debug.Log("AdMob SDK Initialized");
            tcs.SetResult(true);
        });

        return tcs.Task;
    }

    public static async Task InitializeRewarded()
    {
        await EnsureSdkInitialized();

        if (IsRewardedInitialized) return;

        LoadRewardedAd();
        LoadInterstitialAd(); // 전면 광고도 같이 로드
        IsRewardedInitialized = true;
    }

    public static async Task InitializeBanner()
    {
        await EnsureSdkInitialized();
        LoadBannerAd();
    }

    private static void LoadRewardedAd()
    {
        var adRequest = new AdRequest();
        RewardedAd.Load(adUnitId, adRequest, (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogError("보상형 광고 로딩 실패: " + error);
                return;
            }
            Debug.Log("보상형 광고 로딩 성공");
            rewardedAd = ad;

            // 광고 닫힘 이벤트
            rewardedAd.OnAdFullScreenContentClosed += () =>
            {
                Debug.Log("광고 닫힘");
                LoadRewardedAd(); // 광고 다시 로딩
            };

            // 광고 표시 실패 이벤트
            rewardedAd.OnAdFullScreenContentFailed += (err) =>
            {
                Debug.LogError("광고 표시 실패: " + err);
            };

        });
    }

    // 배너 위치 설정 (Top, Bottom, TopLeft, TopRight, BottomLeft, BottomRight, Center)
    public static AdPosition bannerPosition = AdPosition.Top;

    // 배너 로드 완료 시 이벤트
    public static event Action OnBannerLoaded;

    public static void LoadBannerAd()
    {
        // 광고 제거 상품 구매자라면 배너 로드 안 함
        if (BackendGameData.userData != null && BackendGameData.userData.isAdRemove)
        {
            Debug.Log("광고 제거 구매자: 배너 광고 로드 안 함");
            DestroyBannerAd();
            return;
        }

        // 기존 배너가 있다면 제거
        if (bannerView != null)
        {
            bannerView.Destroy();
            bannerView = null;
        }

        // 화면 하단에 배너 생성
        AdSize adSize = AdSize.Banner;
        bannerView = new BannerView(bannerAdUnitId, adSize, bannerPosition);

        // 광고 로드 이벤트 핸들러 추가
        bannerView.OnBannerAdLoaded += () =>
        {
            Debug.Log("배너 광고 로드 성공");
            OnBannerLoaded?.Invoke();
        };

        // 광고 요청 및 로드
        var adRequest = new AdRequest();
        bannerView.LoadAd(adRequest);
        Debug.Log("배너 광고 로드 요청됨");
    }

    public static void DestroyBannerAd()
    {
        if (bannerView != null)
        {
            bannerView.Destroy();
            bannerView = null;
            Debug.Log("배너 광고 제거됨");
            OnBannerLoaded?.Invoke(); // 제거 시에도 UI 갱신을 위해 호출
        }
    }

    // 현재 배너의 높이(픽셀) 반환
    public static float GetBannerHeightInPixels()
    {
        if (bannerView != null)
        {
            return bannerView.GetHeightInPixels();
        }
        return 0f;
    }

    public static void ShowRewardedAd(Action<Reward> reward)
    {
        // [Fix] 광고 재생 전 소유권 재검증 (타이밍 문제 해결)
        IAPManager.CheckAdRemoveOwnership((validationResult) =>
        {
            // 검증 완료 후 isAdRemove 체크
            if (BackendGameData.userData != null && BackendGameData.userData.isAdRemove)
            {
                Debug.Log("광고 제거 구매자: 광고 스킵하고 보상 지급");
                reward?.Invoke(null);
                return;
            }

            // 광고 표시
            if (rewardedAd != null && rewardedAd.CanShowAd())
            {
                rewardedAd.Show(reward);
            }
            else
            {
                Debug.Log("보상형 광고가 아직 로딩되지 않거나 표시할 수 없습니다.");
            }
        });
    }

    // 광고 가능한 경우 true
    public static bool CheckAdAvailability()
    {
        var bro = Backend.Utils.GetServerTime();
        if (bro.IsSuccess())
        {
            string serverTimeStr = bro.GetReturnValuetoJSON()["utcTime"].ToString();
            DateTime serverTime = DateTime.Parse(serverTimeStr);
            DateTime today = serverTime.Date;

            if (BackendGameData.userData == null)
            {
                // 데이터가 아직 로드되지 않은 경우.
                return false;
            }

            if (!string.IsNullOrEmpty(BackendGameData.userData.lastAdWatchDate))
            {
                // [Change] 30분 쿨타임으로 변경
                DateTime lastWatchDate = DateTime.Parse(BackendGameData.userData.lastAdWatchDate);

                // 현재 시간이 마지막 시청 시간 + 30분보다 아직 이르다면 (쿨타임 중)
                if (serverTime < lastWatchDate.AddMinutes(30))
                {
                    TimeSpan remain = lastWatchDate.AddMinutes(30) - serverTime;
                    Debug.Log($"광고 시청 쿨타임 중입니다. (남은 시간: {remain.TotalMinutes:F0}분)");
                    return false;
                }
                else
                {
                    return true;
                }
            }
            else
            {
                return true;
            }
        }
        return false;
    }



    // =========================================================================
    // 전면 광고 (Interstitial)
    // =========================================================================

    // 전면 광고 객체
    private static InterstitialAd interstitialAd;
    // 전면 광고 테스트 ID
    //private static string interstitialAdUnitId = "ca-app-pub-3940256099942544/1033173712";
    private static string interstitialAdUnitId = "ca-app-pub-5627500128444864/2508001347";

    // 전면 광고 타이머 변수
    private static readonly float INTERSTITIAL_INTERVAL = 10 * 60f; // 10분 (초 단위)
    private static float timeSinceLastInterstitial = INTERSTITIAL_INTERVAL - 60f;

    // 타이머 체크 (Update에서 호출 필요)
    public static void HandleInterstitialTimer()
    {
        // 광고 제거 상품 구매자라면 타이머 체크 안 함
        if (BackendGameData.userData != null && BackendGameData.userData.isAdRemove) return;

        timeSinceLastInterstitial += Time.unscaledDeltaTime;

        if (timeSinceLastInterstitial >= INTERSTITIAL_INTERVAL)
        {
            ShowInterstitialAd();
        }
    }

    // 전면 광고 로딩 중 플래그 (중복 요청 방지)
    private static bool _isInterstitialLoading = false;

    // 전면 광고 로드
    public static void LoadInterstitialAd()
    {
        // 광고 제거 상품 구매자라면 로드 안 함
        if (BackendGameData.userData != null && BackendGameData.userData.isAdRemove) return;

        // 이미 로딩 중이거나, 이미 광고가 로드되어 있다면 패스
        if (_isInterstitialLoading || interstitialAd != null) return;

        _isInterstitialLoading = true;
        Debug.Log("전면 광고 로드 시작...");

        var adRequest = new AdRequest();
        InterstitialAd.Load(interstitialAdUnitId, adRequest, (InterstitialAd ad, LoadAdError error) =>
        {
            _isInterstitialLoading = false; // 로딩 끝

            if (error != null || ad == null)
            {
                Debug.LogError("전면 광고 로드 실패: " + error);
                return;
            }

            Debug.Log("전면 광고 로드 성공");
            interstitialAd = ad;
            RegisterInterstitialEvents(interstitialAd);
        });
    }

    // 전면 광고 표시
    public static void ShowInterstitialAd()
    {
        // [Safety] 광고 제거 구매자는 절대 표시하지 않음
        if (BackendGameData.userData != null && BackendGameData.userData.isAdRemove)
        {
            if (interstitialAd != null)
            {
                interstitialAd.Destroy();
                interstitialAd = null;
            }
            return;
        }

        if (interstitialAd != null && interstitialAd.CanShowAd())
        {
            Debug.Log($"전면 광고 표시 (지난 표시로부터 {timeSinceLastInterstitial}초 경과)");
            interstitialAd.Show();
            timeSinceLastInterstitial = 0f; // 타이머 초기화
        }
        else
        {
            Debug.Log("전면 광고가 아직 준비되지 않았습니다.");
            LoadInterstitialAd(); // 혹시 로드가 안 되어있다면 시도 (플래그 덕분에 안전)
        }
    }

    private static void RegisterInterstitialEvents(InterstitialAd ad)
    {
        ad.OnAdFullScreenContentClosed += () =>
        {
            Debug.Log("전면 광고 닫힘");
            interstitialAd.Destroy(); // 사용한 광고 객체 정리
            interstitialAd = null;
            LoadInterstitialAd(); // 닫히면 다음 광고 미리 로드
        };
        ad.OnAdFullScreenContentFailed += (AdError error) =>
        {
            Debug.LogError("전면 광고 표시 실패: " + error);
            LoadInterstitialAd(); // 실패 시 재로드
        };
    }
}
