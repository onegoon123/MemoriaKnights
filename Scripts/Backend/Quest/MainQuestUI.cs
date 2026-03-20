using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Utils;

public class MainQuestUI : MonoBehaviour
{
    [Header("UI Components")]
    public Button questButton;      
    public TextMeshProUGUI titleText; // "15."
    public TextMeshProUGUI descText;  // "적 처치 (2/3)"
    public RewardItem rewardSlot;     
    
    [Header("Visuals")]
    public GameObject completeEffect; // 완료 시 반짝임
    public GameObject contentRoot;    // 데이터 로드 전엔 숨김

    private void Start()
    {
        if (questButton != null) 
            questButton.onClick.AddListener(OnQuestClicked);

        // 매니저 초기화 후 이벤트 구독
        if (MainQuestManager.Instance != null)
        {
            MainQuestManager.Instance.OnMainQuestUpdated += RefreshUI;
            RefreshUI();
        }
    }

    private void RefreshUI()
    {
        var mgr = MainQuestManager.Instance;
        if (mgr == null) return;
        
        var quest = mgr.GetCurrentQuest();
        if (quest == null) 
        {
            if(contentRoot) contentRoot.SetActive(false);
            return;
        }
        
        if(contentRoot) contentRoot.SetActive(true);

        // 1. 타이틀
        titleText.text = $"{LocalizationUtils.Get("퀘스트")} {mgr.currentQuestIndex + 1}.";

        // 2. 설명
        if (quest.type == QuestType.ReachStage)
            descText.text = quest.description; // "스테이지 10 도달"
        else
            descText.text = $"{quest.description} ({mgr.currentProgress}/{quest.targetCount})";

        // 3. 보상
        if (rewardSlot != null)
            rewardSlot.SetItem(quest.rewardItem, quest.rewardAmount);

        // 4. 완료 상태
        bool isClear = mgr.IsQuestClear();
        if (completeEffect) completeEffect.SetActive(isClear);
        descText.color = isClear ? Color.green : Color.white;
    }

    private void OnQuestClicked()
    {
        var mgr = MainQuestManager.Instance;
        if (mgr.IsQuestClear())
        {
            mgr.ClaimReward();
            // 간단한 연출
            transform.DOPunchScale(Vector3.one * 0.05f, 0.1f);
        }
        else
        {
            // 미완료 시 안내 메시지 or 해당 창으로 이동
            // Debug.Log("퀘스트 진행 중입니다.");
        }
    }
}