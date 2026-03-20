using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class DailyQuestUI : MonoBehaviour, IMenu
{
    [Header("Panel Control")]
    public GameObject questPanel;   // 퀘스트 UI 전체 패널 (팝업)
    public Button closeButton;      // 패널 닫기 버튼
    public GameObject badgeOpen; // 버튼 위에 있는 빨간 점 (Badge)

    [Header("Slot Components")]
    public Transform slotContent;
    public GameObject slotPrefab;   // DailyQuestSlot 프리팹

    private List<DailyQuestSlot> _slots = new List<DailyQuestSlot>();

    private void Start()
    {
        // 버튼 이벤트 연결
        if (closeButton != null) closeButton.onClick.AddListener(OnMenuClose);
        
        // 매니저의 데이터 변경 이벤트 구독
        DailyQuestManager.Instance.OnQuestUpdated += OnQuestUpdated;

        UpdateBadgeState();

        questPanel?.SetActive(false);
    }

    private void OnEnable()
    {
        if (_slots.Count == 0)
        {
            CreateSlots();
        }

        RefreshAllSlots();
    }

    private void CreateSlots()
    {
        foreach (Transform child in slotContent) Destroy(child.gameObject);
        _slots.Clear();

        if (DailyQuestManager.Instance == null) return;

        foreach (var quest in DailyQuestManager.Instance.questList)
        {
            GameObject go = Instantiate(slotPrefab, slotContent);
            DailyQuestSlot slot = go.GetComponent<DailyQuestSlot>();
            
            // 프리팹과 UI 참조 전달
            slot.Initialize(quest.type, this);
            _slots.Add(slot);
        }
    }

    // 이벤트 핸들러
    private void OnQuestUpdated()
    {
        UpdateBadgeState();
        
        // UI 패널이 켜져 있을 때만 갱신 (꺼져있는데 굳이 갱신할 필요 없음 -> 최적화)
        if (questPanel != null && questPanel.activeSelf)
        {
            RefreshAllSlots();
        }
    }
    
    public void RefreshAllSlots()
    {
        foreach (var slot in _slots) slot.RefreshUI();
    }

    private void UpdateBadgeState()
    {
        if (badgeOpen == null) return;

        bool hasReward = DailyQuestManager.Instance.HasPendingReward();
        badgeOpen.SetActive(hasReward);
    }
    
    // 아이콘 이미지 로드 헬퍼 함수
    public Sprite GetRewardIcon(string path)
    {
        // Resources 폴더 안의 경로 (예: "Icon/Diamond")
        return Resources.Load<Sprite>(path);
    }

    // IMenu 구현
    public void OnMenuOpen()
    {
    }

    public void OnMenuClose()
    {
        if (questPanel != null) questPanel.SetActive(false);
    }
}