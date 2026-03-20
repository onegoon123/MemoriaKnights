using UnityEngine;
using System;
using BackEnd;
using System.Linq;
using Utils;

public class MainQuestManager : MonoBehaviour
{
    public static MainQuestManager Instance;
    public MainQuestDataSO questDataSO;

    public event Action OnMainQuestUpdated;

    public int currentQuestIndex = 0;
    public int currentProgress = 0;
    private MainQuestEntry _activeQuest;

    // --- [설정] 해금 기준 인덱스 (상수로 관리) ---
    public const int UNLOCK_IDX_CHAR = 15;   // 3스테이지 클리어 후 (14번 완료)
    public const int UNLOCK_IDX_WEAPON = 58; // 10스테이지 클리어 후 (57번 완료)
    public const int UNLOCK_IDX_SLOT4 = 116; // 20스테이지 클리어 후 (예상치)

    private void Awake()
    {
        Instance = this;
        // ... (이벤트 구독 코드는 기존과 동일) ...
        GameEvents.OnStatUpgraded += () => CheckProgress(QuestType.UpgradeStat, 1);
        GameEvents.OnCharacterLevelUp += () => CheckProgress(QuestType.LevelUpChar, 1);
        GameEvents.OnStageClear += (stage) => CheckProgress(QuestType.ReachStage, stage + 1);
        GameEvents.OnWeaponEquipped += (_) => CheckProgress(QuestType.EquipWeapon, 1);
        GameEvents.OnCharacterAssigned += (_) => CheckProgress(QuestType.AssignCharacter, 1);
        GameEvents.OnEnemyKilled += () => CheckProgress(QuestType.ClearStage, 1);
    }

    private void Start() => BackendGameData.AddUserDataInitializedEvent(Initialize);

    private void Initialize()
    {
        var user = BackendGameData.userData;
        if (user != null)
        {
            currentQuestIndex = user.mainQuestIndex;
            currentProgress = user.mainQuestProgress;
        }

        LoadCurrentQuest();
        OnMainQuestUpdated?.Invoke();
    }

    // -----------------------------------------------------------------------
    // [수정 1] 퀘스트 생성 시 필터링 로직 추가
    // -----------------------------------------------------------------------
    private void LoadCurrentQuest()
    {
        if (questDataSO == null) return;

        // 1. 퀘스트 생성
        _activeQuest = GenerateQuestFromIndex(currentQuestIndex);

        // 2. [중요] 3스테이지 클리어 전(Index < 15)에는 캐릭터 레벨업 퀘스트 금지
        if (currentQuestIndex < UNLOCK_IDX_CHAR && _activeQuest.type == QuestType.LevelUpChar)
        {
            // "스탯 강화"로 대체
            _activeQuest.type = QuestType.UpgradeStat;
            _activeQuest.description = LocalizationUtils.Get("능력치 강화");
            // targetCount는 그대로 1을 쓰거나, 2로 늘려도 됨
            _activeQuest.targetCount = 2;
        }

        // 3. 도달형 체크
        if (_activeQuest != null && _activeQuest.type == QuestType.ReachStage)
        {
            int currentStage = StageController.Instance != null ? StageController.Instance.CurrentStage : 1;
            CheckProgress(QuestType.ReachStage, currentStage);
        }
    }

    private MainQuestEntry GenerateQuestFromIndex(int index)
    {
        // 스페셜 퀘스트 확인
        var special = questDataSO.specialQuests.FirstOrDefault(x => x.questIndex == index);
        if (special != null) return CloneEntry(special.questData);

        // 절차적 생성
        int accCount = 0;
        int targetStage = 1;

        while (true)
        {
            bool isBonusStage = (targetStage % 5 == 0);
            int countInThisStage = isBonusStage ? 9 : 5;

            if (index < accCount + countInThisStage)
            {
                int localIndex = index - accCount;
                return CreateProceduralQuest(targetStage, localIndex, isBonusStage);
            }
            accCount += countInThisStage;
            targetStage++;
        }
    }

    private MainQuestEntry CreateProceduralQuest(int targetStage, int localIndex, bool isBonusStage)
    {
        MainQuestEntry q = new MainQuestEntry();

        // 보너스 패턴 (5배수 스테이지 앞부분)
        if (isBonusStage)
        {
            if (localIndex < 4)
            {
                if (localIndex == 0) { q.type = QuestType.UpgradeStat; q.targetCount = 1; q.description = LocalizationUtils.Get("능력치 강화"); }
                else if (localIndex == 1) { q.type = QuestType.ClearStage; q.targetCount = 3; q.description = LocalizationUtils.Get("적 처치"); }
                else if (localIndex == 2) { q.type = QuestType.UpgradeStat; q.targetCount = 1; q.description = LocalizationUtils.Get("능력치 강화"); }
                else if (localIndex == 3) { q.type = QuestType.ClearStage; q.targetCount = 3; q.description = LocalizationUtils.Get("적 처치"); }

                q.rewardItem = "Diamond"; q.rewardAmount = 500;
                return q;
            }
            localIndex -= 4;
        }

        // 기본 패턴
        switch (localIndex)
        {
            case 0: q.type = QuestType.UpgradeStat; q.targetCount = 2; q.description = LocalizationUtils.Get("능력치 강화"); q.rewardAmount = 500; break;
            case 1: q.type = QuestType.ClearStage; q.targetCount = 3; q.description = LocalizationUtils.Get("적 처치"); q.rewardAmount = 500; break;
            case 2: q.type = QuestType.LevelUpChar; q.targetCount = 1; q.description = LocalizationUtils.Get("캐릭터 레벨업"); q.rewardAmount = 500; break;
            case 3: q.type = QuestType.ClearStage; q.targetCount = 3; q.description = LocalizationUtils.Get("적 처치"); q.rewardAmount = 500; break;
            case 4: q.type = QuestType.ReachStage; q.targetValue = targetStage; q.description = LocalizationUtils.Get("스테이지 도달", targetStage); q.rewardAmount = 1000; break;
        }

        q.rewardItem = "Diamond";
        return q;
    }

    private MainQuestEntry CloneEntry(MainQuestEntry origin)
    {
        return new MainQuestEntry
        {
            type = origin.type,
            targetCount = origin.targetCount,
            targetValue = origin.targetValue,
            description = origin.description,
            rewardItem = origin.rewardItem,
            rewardAmount = origin.rewardAmount
        };
    }

    // -----------------------------------------------------------------------

    private void CheckProgress(QuestType type, int value)
    {
        if (_activeQuest == null || _activeQuest.type != type) return;
        if (IsQuestClear()) return;

        if (type == QuestType.ReachStage)
        {
            if (value >= _activeQuest.targetValue)
            {
                currentProgress = _activeQuest.targetValue;
                SaveProgressLocal();
                OnMainQuestUpdated?.Invoke();
            }
        }
        else
        {
            currentProgress += value;
            if (currentProgress > _activeQuest.targetCount)
                currentProgress = _activeQuest.targetCount;

            SaveProgressLocal();
            OnMainQuestUpdated?.Invoke();
        }
    }

    private void SaveProgressLocal()
    {
        if (BackendGameData.userData != null)
            BackendGameData.userData.mainQuestProgress = currentProgress;
    }

    public bool IsQuestClear()
    {
        if (_activeQuest == null) return false;
        if (_activeQuest.type == QuestType.ReachStage)
            return currentProgress >= _activeQuest.targetValue;
        return currentProgress >= _activeQuest.targetCount;
    }

    public MainQuestEntry GetCurrentQuest() => _activeQuest;

    // -----------------------------------------------------------------------
    // [수정 2] 보상 수령 시 팝업 호출 로직 추가
    // -----------------------------------------------------------------------
    public void ClaimReward()
    {
        if (!IsQuestClear()) return;

        // 보상 지급
        if (_activeQuest.rewardItem == "Diamond") BackendGameData.userData.diamond += _activeQuest.rewardAmount;
        else if (_activeQuest.rewardItem == "Gold") BackendGameData.userData.gold += _activeQuest.rewardAmount;
        else if (_activeQuest.rewardItem == "ChatEnergy")
            ChatEnergyManager.AddEnergy(_activeQuest.rewardAmount, (s, b) => { if (s) BackendGameData.userData.chatEnergy = b; });

        // [팝업 호출] 퀘스트 완료 시점(Index)을 기준으로 판단
        // 현재 완료한 퀘스트가 14번(3스테이지 클리어)이라면 -> 이제 15번이 되면서 해금됨
        if (currentQuestIndex == UNLOCK_IDX_CHAR - 1) // 14
        {
            //CommonPopupUI.Instance.ShowNotice("해금 알림", "캐릭터 관리 메뉴와\n두 번째 슬롯이 개방되었습니다!", null);
        }
        else if (currentQuestIndex == UNLOCK_IDX_WEAPON - 1) // 57
        {
            //CommonPopupUI.Instance.ShowNotice("해금 알림", "무기 관리 메뉴와\n세 번째 슬롯이 개방되었습니다!", null);
        }
        // 20스테이지 클리어 (115번 완료 -> 116번 됨)
        else if (currentQuestIndex == UNLOCK_IDX_SLOT4 - 1)
        {
            //CommonPopupUI.Instance.ShowNotice("해금 알림", "전투 4번 슬롯이 개방되었습니다!", null);
        }

        // 다음 퀘스트로 이동
        currentQuestIndex++;
        currentProgress = 0;

        // [Fix] 메모리 상의 유저 데이터 갱신 (AutoSave가 이 값을 참조함)
        if (BackendGameData.userData != null)
        {
            BackendGameData.userData.mainQuestIndex = currentQuestIndex;
            BackendGameData.userData.mainQuestProgress = currentProgress;
        }

        //SaveMainQuestData(); // [Optimizing] AutoSave에 위임
        LoadCurrentQuest();
        OnMainQuestUpdated?.Invoke();

        // UI 갱신 (해금 상태 즉시 반영)
        CharacterSceneController.Instance?.RefreshFormation();
        BattleUIManager.Instance?.CheckMenuUnlock();
    }

    private void SaveMainQuestData()
    {
        if (BackendGameData.userData == null) return;
        BackendGameData.userData.mainQuestIndex = currentQuestIndex;
        BackendGameData.userData.mainQuestProgress = currentProgress;
        BackendGameData.Instance.UpdateUserData();
    }
}