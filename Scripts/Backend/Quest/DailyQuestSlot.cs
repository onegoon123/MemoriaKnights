using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Utils;

public class DailyQuestSlot : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI questInfoText;
    public Button claimButton;
    public TextMeshProUGUI buttonText;

    [Header("Reward")]
    public RewardItem rewardSlot;

    private QuestType _type;

    public void Initialize(QuestType type, DailyQuestUI parentUI)
    {
        _type = type;
        // _parentUI = parentUI; 

        claimButton.onClick.RemoveAllListeners();
        claimButton.onClick.AddListener(() => DailyQuestManager.Instance.ClaimAllRewards());

        // 보상 정보는 정적이므로 초기화 시 한 번만 설정
        SetRewardUI();
    }

    public void RefreshUI()
    {
        var mgr = DailyQuestManager.Instance;
        var runData = mgr.GetQuestData(_type);        // 동적 데이터 (진행도, 수령여부)
        var chartData = mgr.GetQuestChartData(_type); // 정적 데이터 (목표, 설명)

        if (runData == null || chartData == null) return;

        // 진행도 텍스트 갱신 (차트 설명 + 현재/목표)
        questInfoText.text = $"{LocalizationUtils.Get(chartData.description)} ({runData.currentCount}/{chartData.targetCount})";

        // 버튼 상태 갱신
        if (runData.isClaimed)
        {
            buttonText.text = LocalizationUtils.Get("BTN_RECEIVED");
            claimButton.interactable = false;
        }
        else if (runData.currentCount >= chartData.targetCount)
        {
            buttonText.text = LocalizationUtils.Get("BTN_RECEIVE");
            claimButton.interactable = true;
        }
        else
        {
            buttonText.text = LocalizationUtils.Get("BTN_IN_PROGRESS");
            claimButton.interactable = false;
        }
    }

    private void SetRewardUI()
    {
        var chartData = DailyQuestManager.Instance.GetQuestChartData(_type);
        if (chartData == null || rewardSlot == null) return;

        rewardSlot.SetItem(chartData.rewardItem, chartData.rewardAmount);
    }
}