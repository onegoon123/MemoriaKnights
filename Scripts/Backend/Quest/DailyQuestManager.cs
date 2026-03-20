using UnityEngine;
using System;
using System.Collections.Generic;
using BackEnd;

public class DailyQuestManager : MonoBehaviour
{
    public static DailyQuestManager Instance;

    public event Action OnQuestUpdated;

    [HideInInspector]
    public List<QuestData> questList = new List<QuestData>();
    private Dictionary<QuestType, QuestData> _questDict = new Dictionary<QuestType, QuestData>();

    private void Awake()
    {
        Instance = this;
        foreach (var q in questList) _questDict.TryAdd(q.type, q);

        // 이벤트 구독
        GameEvents.OnStatUpgraded += () => UpdateProgress(QuestType.UpgradeStat, 1);
        GameEvents.OnCharacterLevelUp += () => UpdateProgress(QuestType.LevelUpChar, 1);
        GameEvents.OnAdWatched += () => UpdateProgress(QuestType.WatchAd, 1);
        GameEvents.OnStageClear += (stage) => UpdateProgress(QuestType.ClearStage, 1);
        GameEvents.OnGemUsed += (amount) => UpdateProgress(QuestType.SpendGem, amount);
    }

    private void Start()
    {
        BackendGameData.AddUserDataInitializedEvent(() =>
        {
            InitializeQuestListFromChart();
            SyncQuestData();        // 1. 저장된 진행도 불러오기
            CheckDailyQuestStatus(); // 2. 날짜 체크 및 초기화
            OnQuestUpdated?.Invoke();
        });
    }

    public QuestChartData GetQuestChartData(QuestType type)
    {
        // DataTable에서 Key(String)로 조회
        if (DataTable.Quests.TryGetValue(type.ToString(), out var data))
        {
            return data;
        }

        Debug.LogWarning($"[{type}]에 해당하는 퀘스트 차트 데이터가 없습니다.");
        return null;
    }

    // 차트 기반으로 리스트 초기화
    private void InitializeQuestListFromChart()
    {
        questList.Clear();
        _questDict.Clear();

        foreach (var chartData in DataTable.Quests.Values)
        {
            if (Enum.TryParse(chartData.questType, out QuestType parsedType))
            {
                QuestData newQuest = new QuestData();
                newQuest.type = parsedType;
                newQuest.currentCount = 0;
                newQuest.isClaimed = false;

                questList.Add(newQuest);
                _questDict.TryAdd(parsedType, newQuest);
            }
        }
    }

    private void SyncQuestData()
    {
        var savedList = BackendGameData.userData.questList;

        if (savedList != null && savedList.Count > 0)
        {
            foreach (var savedQuest in savedList)
            {
                // 인스펙터에 설정된 퀘스트 중 같은 타입이 있다면 진행도 복구
                if (_questDict.TryGetValue(savedQuest.type, out var localQuest))
                {
                    localQuest.currentCount = savedQuest.currentCount;
                    localQuest.isClaimed = savedQuest.isClaimed;
                    // targetCount나 Reward 정보는 인스펙터(로컬) 값을 우선시함 (패치로 바뀔 수 있으니)
                }
            }
        }

        // 동기화 후 UserData에 현재 리스트 상태를 다시 연결 (참조 유지)
        BackendGameData.userData.questList = this.questList;
    }

    // --- 일일 초기화 로직 (AttendanceManager 참조) ---
    private void CheckDailyQuestStatus()
    {
        var bro = Backend.Utils.GetServerTime();

        if (bro.IsSuccess())
        {
            string serverTimeStr = bro.GetReturnValuetoJSON()["utcTime"].ToString();
            DateTime serverTime = DateTime.Parse(serverTimeStr);

            ProcessDailyReset(serverTime);
        }
        else
        {
            Debug.LogError("서버 시간을 가져오는데 실패했습니다. 퀘스트 초기화 건너뜀");
        }
    }

    private void ProcessDailyReset(DateTime today)
    {
        UserData user = BackendGameData.userData;
        if (user == null) return;

        bool needReset = false;
        DateTime lastDate;

        // 1. 날짜 비교 (AttendanceManager 로직 응용)
        if (string.IsNullOrEmpty(user.lastQuestDate))
        {
            needReset = true; // 기록 없으면 초기화
        }
        else
        {
            if (DateTime.TryParse(user.lastQuestDate, out lastDate))
            {
                // 저장된 날짜가 오늘보다 과거라면 초기화 (오늘 <-> 어제)
                if (lastDate.Date < today.Date)
                {
                    needReset = true;
                }
            }
            else
            {
                needReset = true; // 파싱 실패 시 안전하게 초기화
            }
        }

        // 2. 초기화 실행
        if (needReset)
        {
            Debug.Log($"[{today.Date}] 새로운 하루가 시작되어 퀘스트를 초기화합니다.");

            foreach (var quest in questList)
            {
                quest.currentCount = 0;
                quest.isClaimed = false;
            }

            user.lastQuestDate = today.ToString("yyyy-MM-dd");
            SaveQuestData();
        }

        // 3. 로그인 퀘스트는 무조건 1회 진행
        UpdateProgress(QuestType.Login, 1);
    }

    // --- 진행도 업데이트 ---
    private void UpdateProgress(QuestType type, int amount)
    {
        if (!_questDict.TryGetValue(type, out var quest)) return;
        var chartData = GetQuestChartData(type);
        if (chartData == null) return;
        if (quest.currentCount >= chartData.targetCount) return;

        quest.currentCount = Mathf.Min(quest.currentCount + amount, chartData.targetCount);

        // 진행도 상승 시에는 저장하지 않음 (AutoSave에 의존)
        // SaveQuestData(); 
        OnQuestUpdated?.Invoke();
    }

    // 특정 타입의 퀘스트 데이터 반환
    public QuestData GetQuestData(QuestType type)
    {
        if (_questDict.TryGetValue(type, out var data)) return data;
        return null;
    }

    public void ClaimAllRewards()
    {
        bool anyClaimed = false;
        foreach (var quest in questList)
        {
            var chartData = GetQuestChartData(quest.type);
            if (chartData == null) continue;

            if (quest.currentCount >= chartData.targetCount && !quest.isClaimed)
            {
                quest.isClaimed = true;
                GiveReward(chartData.rewardItem, chartData.rewardAmount); // 차트의 보상 정보 사용
                anyClaimed = true;
            }
        }

        if (anyClaimed)
        {
            Debug.Log("완료된 모든 퀘스트 보상을 수령했습니다.");
            OnQuestUpdated?.Invoke();
            //SaveQuestData(); // [Optimizing] AutoSave에 위임
        }
    }

    private void SaveQuestData()
    {
        // 현재 매니저의 리스트를 UserData에 갱신
        BackendGameData.userData.questList = new List<QuestData>(this.questList);

        // 퀘스트 통합 저장
        BackendGameData.Instance.GameDataUpdate((success, msg) =>
        {
            if (!success) Debug.LogError("퀘스트 데이터 저장 실패: " + msg);
        });
    }

    // 임시로 작성한 보상 지급 함수
    private void GiveReward(string itemName, int amount)
    {
        switch (itemName)
        {
            case "Diamond": BackendGameData.userData.diamond += amount; break;
            case "Gold": BackendGameData.userData.gold += amount; break;
            case "ChatEnergy":
                ChatEnergyManager.AddEnergy(amount, (s, b) => { if (s) BackendGameData.userData.chatEnergy = b; });
                break;
        }
    }

    // 수령 가능한 보상이 하나라도 있는지 체크하는 함수
    public bool HasPendingReward()
    {
        foreach (var quest in questList)
        {
            var chartData = GetQuestChartData(quest.type);
            if (chartData == null) continue;

            if (quest.currentCount >= chartData.targetCount && !quest.isClaimed) return true;
        }
        return false;
    }
}