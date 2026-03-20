using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using Extension.Number;
using GoogleMobileAds.Api;
using Utils;

public class IdleRewardUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject windowRoot;
    public TextMeshProUGUI offlineTimeText;
    public TextMeshProUGUI goldText;
    public Button claimButton;
    public Button btnDoubleClaim;
    public Button backButton;

    private double _rewardGold;
    private double _rewardExp;

    private Action _onCloseCallback;

    private void Awake()
    {
        claimButton.onClick.AddListener(OnClaimClick);
        if (btnDoubleClaim != null) btnDoubleClaim.onClick.AddListener(OnClickDoubleClaim);
        backButton.onClick.AddListener(OnClaimClick);
    }

    public void Show(TimeSpan offlineTime, double gold, double exp, Action onClose = null)
    {
        _onCloseCallback = onClose;
        _rewardGold = gold;
        _rewardExp = exp;

        windowRoot.SetActive(true);

        // Format offline time nicely (e.g., "1시간 30분")
        string timeStr = "";
        if (offlineTime.Days > 0) timeStr += string.Format(LocalizationUtils.Get("LABEL_TIME_DAY_FMT"), offlineTime.Days);
        if (offlineTime.Hours > 0) timeStr += string.Format(LocalizationUtils.Get("LABEL_TIME_HOUR_FMT"), offlineTime.Hours);
        if (offlineTime.Minutes > 0) timeStr += string.Format(LocalizationUtils.Get("LABEL_TIME_MIN_FMT"), offlineTime.Minutes);
        if (string.IsNullOrEmpty(timeStr)) timeStr = LocalizationUtils.Get("MSG_TIME_UNDER_1MIN");

        offlineTimeText.text = string.Format(LocalizationUtils.Get("LABEL_OFFLINE_TIME_FMT"), timeStr);

        goldText.text = ((Number)gold).ToString();
    }

    private void OnClickDoubleClaim()
    {
        // 광고 시청
        AdMobManager.ShowRewardedAd((reward) =>
        {
            if (reward != null)
            {
                // 성공 시 2배 적용
                _rewardGold *= 2;
                _rewardExp *= 2;
                Debug.Log("광고 시청 성공! 방치 보상 2배 적용됨");
                OnClaimClick();
            }
            else
            {
                // 실패/취소 시 그냥 1배 수령? 아니면 팝업?
                // 여기서는 "광고 시청 실패"만 알리고 닫지 않음 (유저가 다시 시도하거나 그냥 받게)
                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_FAIL"), LocalizationUtils.Get("MSG_AD_FAIL"), null);
            }
        });
    }

    private void OnClaimClick()
    {
        // Add rewards to UserData
        if (BackendGameData.userData != null)
        {
            BackendGameData.userData.gold += _rewardGold;
            BackendGameData.userData.exp += _rewardExp;
        }

        windowRoot.SetActive(false);
        _onCloseCallback?.Invoke();
        _onCloseCallback = null;
    }
}
