using System.Collections.Generic;
using System.Text;
using UnityEngine;
using BackEnd;
using LitJson;
using System;
using Utils;

#region Data Models

[System.Serializable]
public class CharacterData
{
    public int level = 1;
    public int pieceAmount = 0;
    public string weapon = "None";
    public int affinity = 0;
    public int promotionLevel = 0;
    public string summary = "None";
    public string bonusStat = "Atk";

    public static CharacterData FromJson(JsonData json)
    {
        CharacterData data = new CharacterData();
        if (json.ContainsKey("level")) data.level = int.Parse(json["level"].ToString());
        if (json.ContainsKey("pieceAmount")) data.pieceAmount = int.Parse(json["pieceAmount"].ToString());
        if (json.ContainsKey("weapon")) data.weapon = json["weapon"].ToString();
        if (json.ContainsKey("affinity")) data.affinity = int.Parse(json["affinity"].ToString());
        if (json.ContainsKey("promotionLevel")) data.promotionLevel = int.Parse(json["promotionLevel"].ToString());
        if (json.ContainsKey("summary")) data.summary = json["summary"].ToString();
        if (json.ContainsKey("bonusStat")) data.bonusStat = json["bonusStat"].ToString();
        return data;
    }
}

[System.Serializable]
public class WeaponData
{
    public int level = 1;
    public int pieceAmount = 0;

    public static WeaponData FromJson(JsonData json)
    {
        WeaponData data = new WeaponData();
        if (json.ContainsKey("level")) data.level = int.Parse(json["level"].ToString());
        if (json.ContainsKey("pieceAmount")) data.pieceAmount = int.Parse(json["pieceAmount"].ToString());
        return data;
    }
}

[System.Serializable]
public class QuestData
{
    public QuestType type;
    public int currentCount;
    public bool isClaimed;

    public static QuestData FromJson(JsonData json)
    {
        QuestData data = new QuestData();
        if (json.ContainsKey("type")) data.type = (QuestType)Enum.Parse(typeof(QuestType), json["type"].ToString());
        if (json.ContainsKey("currentCount")) data.currentCount = int.Parse(json["currentCount"].ToString());
        if (json.ContainsKey("isClaimed")) data.isClaimed = bool.Parse(json["isClaimed"].ToString());
        return data;
    }
}

public class UserData
{
    [Header("Basic Info")]
    public int level = 1;
    public string info = string.Empty;
    public double exp = 0;

    [Header("Currency")]
    private double _gold = 0;
    private double _diamond = 0;
    private int _chatEnergy = 0;

    // Daily Free Chat
    public int dailyFreeChatCount = 0;
    public string lastChatResetDate = string.Empty;

    [Header("System")]
    public string lastLoginDate = string.Empty;
    public string lastAdWatchDate = string.Empty;
    public string lastQuestDate = string.Empty;
    public int attendanceCount = 0;
    public bool isAdRemove = false;

    [Header("Ranking")]
    // 이 데이터는 Leaderboards 테이블에 저장됩니다.
    public int stage = 1;

    [Header("Inventory")]
    public List<string> formation = new List<string>() { "Edeline", "None", "None", "None" };
    public Dictionary<string, CharacterData> characters = new Dictionary<string, CharacterData>();
    public Dictionary<string, WeaponData> weapons = new Dictionary<string, WeaponData>();

    [Header("Quests")]
    public List<QuestData> questList = new List<QuestData>();
    public int mainQuestIndex = 0;
    public int mainQuestProgress = 0;

    [Header("Profile")]
    public string profileIcon = "Default";

    [Header("Upgrade Stats")]
    public Dictionary<string, int> upgradeStatLevels = new Dictionary<string, int>();


    // Properties for Events
    public double gold
    {
        get => _gold;
        set { _gold = value; OnGoldChange?.Invoke(_gold); }
    }
    public System.Action<double> OnGoldChange;

    public double diamond
    {
        get => _diamond;
        set { _diamond = value; OnDiamondChange?.Invoke(_diamond); }
    }
    public System.Action<double> OnDiamondChange;

    public int chatEnergy
    {
        get => _chatEnergy;
        set { _chatEnergy = value; OnChatEnergyChange?.Invoke(_chatEnergy); }
    }
    public System.Action<int> OnChatEnergyChange;

    public override string ToString()
    {
        StringBuilder result = new StringBuilder();
        result.AppendLine($"[User Data Summary]");
        result.AppendLine($"Lv.{level} {info}");
        result.AppendLine($"Gold: {gold} / Diamond: {diamond}");
        result.AppendLine($"Stage: {stage}");
        result.AppendLine($"Total Characters: {characters.Count}");
        result.AppendLine($"Ad Remove: {isAdRemove}");
        return result.ToString();
    }
}

#endregion

public class BackendGameData : MonoBehaviour
{
    #region Singleton
    private static BackendGameData _instance = null;
    public static BackendGameData Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<BackendGameData>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("BackendGameData");
                    _instance = go.AddComponent<BackendGameData>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }
    #endregion

    public static UserData userData;
    public const string MSG_DATA_NOT_FOUND = "데이터 없음";

    // 테이블별 inDate 관리
    public string gameDataRowInDate = string.Empty;      // USER_DATA
    public string leaderboardRowInDate = string.Empty;   // Leaderboards

    public string lastLogoutTime = string.Empty;

    // 리더보드 최적화: Stage 변경 추적
    private int _lastSavedStage = 0;

    // Events
    private static System.Action onUserDataInitialized;
    public static void AddUserDataInitializedEvent(System.Action action)
    {
        if (userData == null) onUserDataInitialized += action;
        else action.Invoke();
    }

    #region Data Management

    // 게임 데이터 초기 생성 (회원가입 후 최초 1회)
    public void GameDataInsert(System.Action<bool, string> callback = null)
    {
        userData = new UserData();
        InitializeDefaultData();

        Debug.Log("서버에 데이터 생성을 요청합니다...");

        List<TransactionValue> transactions = new List<TransactionValue>();

        // [Opt] 모든 데이터를 USER_DATA 하나에 통합 생성
        transactions.Add(TransactionValue.SetInsert("USER_DATA", BuildUserDataParam()));

        // 기존 분리 테이블 생성 제거

        Backend.GameData.TransactionWriteV2(transactions, bro =>
        {
            if (bro.IsSuccess())
            {
                JsonData json = bro.GetReturnValuetoJSON()["putItem"];
                try
                {
                    if (json.Count >= 1)
                    {
                        gameDataRowInDate = json[0]["inDate"].ToString();
                        // 다른 테이블 inDate는 이제 필요 없음
                    }
                }
                catch (Exception e) { Debug.LogError($"InDate Parsing Error: {e}"); }

                Debug.Log("기본 테이블 데이터 생성 완료");

                InsertLeaderboardData(callback);
            }
            else
            {
                Debug.LogError($"데이터 생성 실패: {bro}");
                callback?.Invoke(false, bro.GetMessage());
            }
        });
    }

    // 게임 데이터 불러오기 (로그인 시)
    public void GameDataGet(System.Action<bool, string> callback = null)
    {
        Debug.Log("내 게임 데이터 조회 시작 (단일 테이블 통합)...");

        userData = new UserData();
        int completeCount = 0;
        int targetCount = 2; // USER_DATA, Leaderboards
        bool isAnyError = false;
        string errorMsg = "";

        void CheckComplete()
        {
            completeCount++;
            if (completeCount >= targetCount)
            {
                if (isAnyError)
                {
                    callback?.Invoke(false, "데이터 로드 중 오류 발생: " + errorMsg);
                }
                else
                {
                    // 마이그레이션 체크 등이 필요 없으므로 바로 완료
                    FinalizeLoad(callback);
                }
            }
        }

        // 1. USER_DATA (여기에 Characters, Weapons, Quests 등 모두 포함됨)
        Backend.GameData.GetMyData("USER_DATA", new Where(), bro =>
        {
            if (bro.IsSuccess())
            {
                if (bro.FlattenRows().Count > 0)
                {
                    JsonData json = bro.FlattenRows()[0];
                    gameDataRowInDate = json["inDate"].ToString();
                    if (json.Keys.Contains("updatedAt")) lastLogoutTime = json["updatedAt"].ToString();
                    ParseUserData(json);
                }
                else
                {
                    // 데이터 없음 (신규)
                    callback?.Invoke(true, MSG_DATA_NOT_FOUND);
                    return;
                }
            }
            else { isAnyError = true; errorMsg = bro.GetMessage(); }
            CheckComplete();
        });

        // 2. Leaderboards (별도 테이블 구조 유지)
        GetLeaderboardData(() => CheckComplete());
    }

    private void FinalizeLoad(System.Action<bool, string> callback)
    {
        _lastSavedStage = userData.stage;

        // [Security] 데이터 로드 후 IAP 영수증 검증 실행 (저장된 값 덮어쓰기)
        IAPManager.CheckAdRemoveOwnership();

        // [Security] ChatEnergy 서버 동기화 및 마이그레이션
        int legacyChatEnergy = userData.chatEnergy; // USER_DATA에서 읽은 값
        ChatEnergyManager.LoadBalance((success, serverBalance) =>
        {
            if (success)
            {
                // 서버에 0이고 로컬에 값이 있으면 마이그레이션
                if (serverBalance == 0 && legacyChatEnergy > 0)
                {
                    ChatEnergyManager.SetBalance(legacyChatEnergy, (setSuccess, newBalance) =>
                    {
                        userData.chatEnergy = newBalance; // UI 동기화용
                        Debug.Log($"[ChatEnergy] 마이그레이션 완료: {legacyChatEnergy}");
                    });
                }
                else
                {
                    userData.chatEnergy = serverBalance; // 서버 값 우선
                }
            }
            else
            {
                // 로드 실패 시 로컬 값 유지 (오프라인 대비)
                Debug.LogWarning("[ChatEnergy] 서버 로드 실패, 로컬 값 사용");
            }
        });

        onUserDataInitialized?.Invoke();
        Debug.Log("모든 데이터 로드 및 초기화 완료");
        callback?.Invoke(true, "데이터 로드 성공");
    }

    private void MigrationProcess(System.Action onComplete)
    {
        // [Opt] 테이블 통합으로 인해 마이그레이션 로직 불필요. 
        // 기존 유저가 있다면 USER_DATA만 있으면 충분함.
        onComplete?.Invoke();
    }

    #endregion

    #region Update Methods

    // 트랜잭션 리스트 생성 (단일 테이블 통합)
    private List<TransactionValue> GetTransactionList()
    {
        List<TransactionValue> transactions = new List<TransactionValue>();

        // [Revert] 모든 데이터를 USER_DATA 하나에 통합 저장 (비용 절감)
        // AutoSave 도입으로 저장 빈도가 낮아졌으므로, 한 번에 다 덮어쓰는 것이 Write 비용(1회) 면에서 유리함.
        if (!string.IsNullOrEmpty(gameDataRowInDate))
            transactions.Add(TransactionValue.SetUpdateV2("USER_DATA", gameDataRowInDate, Backend.UserInDate, BuildUserDataParam()));

        // 기존 분리 테이블은 더 이상 갱신하지 않음 (필요 시 마이그레이션 로직에서 데이터 흡수 후 방치)

        return transactions;
    }

    public void GameDataUpdate(System.Action<bool, string> callback = null)
    {
        // ... (기존 로직 유지, GetTransactionList가 변경되었으므로 작동)
        if (userData == null) return;

        var transactions = GetTransactionList();

        Backend.GameData.TransactionWriteV2(transactions, bro =>
        {
            if (bro.IsSuccess())
            {
                if (userData.stage != _lastSavedStage)
                {
                    UpdateStageOnly();
                    _lastSavedStage = userData.stage;
                }
                callback?.Invoke(true, "전체 저장 성공");
            }
            else
            {
                Debug.LogError($"전체 저장 실패: {bro}");
                callback?.Invoke(false, bro.GetMessage());
            }
        });
    }

    // [New] 동기식 저장
    public void GameDataUpdateSync()
    {
        if (userData == null) return;

        Debug.Log("[BackendGameData] Synchronous Save Start (Single Table)...");
        var transactions = GetTransactionList();

        var bro = Backend.GameData.TransactionWriteV2(transactions);

        if (bro.IsSuccess())
        {
            Debug.Log("[BackendGameData] Synchronous Save Success");
            if (userData.stage != _lastSavedStage)
            {
                BackendLeaderboard.Instance.UpdateMyScoreSync();
                _lastSavedStage = userData.stage;
            }
        }
        else
        {
            Debug.LogError($"[BackendGameData] Synchronous Save Failed: {bro}");
        }
    }

    // 개별 업데이트 메서드들도 모두 통합 저장으로 변경
    public void UpdateUserData(System.Action<bool, string> callback = null) => GameDataUpdate(callback);

    public void UpdateStageOnly(System.Action<bool, string> callback = null)
    {
        if (string.IsNullOrEmpty(leaderboardRowInDate))
        {
            InsertLeaderboardData((success, msg) => callback?.Invoke(success, msg));
            return;
        }

        BackendLeaderboard.Instance.UpdateMyScore(callback);
    }

    #endregion

    #region Private Helpers & Parsers

    private void InitializeDefaultData()
    {
        userData.level = 1;
        userData.info = LocalizationUtils.Get("DEFAULT_USER_INFO");
        userData.gold = 0;
        userData.diamond = 0;
        userData.stage = 1;
        userData.mainQuestIndex = 0;
        userData.mainQuestProgress = 0;

        if (!userData.characters.ContainsKey("Edeline"))
            userData.characters.Add("Edeline", new CharacterData());

        userData.formation = new List<string>() { "Edeline", "None", "None", "None" };

        userData.upgradeStatLevels = new Dictionary<string, int>()
        {
            { "Atk", 1 },
            { "Def", 1 },
            { "Hp", 1 },
            { "Aspd", 1 }
        };
    }

    private Param BuildUserDataParam()
    {
        Param param = new Param();
        param.Add("level", userData.level);
        param.Add("info", userData.info);
        param.Add("exp", userData.exp);
        param.Add("gold", userData.gold);
        param.Add("diamond", userData.diamond);
        param.Add("lastLoginDate", userData.lastLoginDate);
        param.Add("lastAdWatchDate", userData.lastAdWatchDate);
        param.Add("lastQuestDate", userData.lastQuestDate);
        // Rank Logic -> Leaderboards only
        // param.Add("stage", userData.stage); // [Removed] USER_DATA에서는 제외

        param.Add("attendanceCount", userData.attendanceCount);
        // param.Add("isAdRemove", userData.isAdRemove); // [Security] 영수증 검증으로 대체
        param.Add("formation", userData.formation);
        // param.Add("chatEnergy", userData.chatEnergy); // [Security] Backend Function으로 관리
        param.Add("mainQuestIndex", userData.mainQuestIndex);
        param.Add("mainQuestProgress", userData.mainQuestProgress);
        param.Add("profileIcon", userData.profileIcon);
        param.Add("upgradeStatLevels", userData.upgradeStatLevels);
        param.Add("dailyFreeChatCount", userData.dailyFreeChatCount);
        param.Add("lastChatResetDate", userData.lastChatResetDate);

        // [Opt] 테이블 통합: 모든 데이터를 USER_DATA 컬럼으로 포함 (Dictionary 형태)
        param.Add("characters", userData.characters);
        param.Add("weapons", userData.weapons);
        param.Add("questList", userData.questList);

        return param;
    }

    // [Deleted] 개별 빌더 메서드 제거 (사용 안 함)

    private void InsertLeaderboardData(System.Action<bool, string> callback)
    {
        Param rankParam = new Param();
        rankParam.Add("stage", userData.stage);

        Backend.GameData.Insert("Leaderboards", rankParam, bro =>
        {
            if (bro.IsSuccess())
            {
                leaderboardRowInDate = bro.GetInDate();
                Debug.Log("Leaderboards 데이터 생성 완료");
                callback?.Invoke(true, "데이터 생성 완료");
            }
            else
            {
                Debug.LogError($"Leaderboards 생성 실패: {bro}");
                callback?.Invoke(true, "메인 데이터 성공 / 리더보드 실패");
            }
        });
    }

    private void GetLeaderboardData(System.Action onComplete)
    {
        Backend.GameData.GetMyData("Leaderboards", new Where(), bro =>
        {
            if (bro.IsSuccess() && bro.FlattenRows().Count > 0)
            {
                JsonData json = bro.FlattenRows()[0];
                leaderboardRowInDate = json["inDate"].ToString();

                if (json.ContainsKey("stage"))
                    userData.stage = int.Parse(json["stage"].ToString());

                Debug.Log($"리더보드 동기화 완료 (Stage: {userData.stage})");
            }
            else
            {
                Debug.Log("리더보드 데이터 없음 -> 자동 생성");
                InsertLeaderboardData(null);
            }
            onComplete?.Invoke();
        });
    }

    private void ParseUserData(JsonData json)
    {
        try
        {
            if (json.ContainsKey("level")) userData.level = int.Parse(json["level"].ToString());
            if (json.ContainsKey("info")) userData.info = json["info"].ToString();
            if (json.ContainsKey("gold")) userData.gold = double.Parse(json["gold"].ToString());
            if (json.ContainsKey("diamond")) userData.diamond = double.Parse(json["diamond"].ToString());
            // if (json.ContainsKey("stage")) userData.stage = int.Parse(json["stage"].ToString()); // [Removed] Leaderboards에서 로드
            if (json.ContainsKey("lastLoginDate")) userData.lastLoginDate = json["lastLoginDate"].ToString();
            if (json.ContainsKey("lastAdWatchDate")) userData.lastAdWatchDate = json["lastAdWatchDate"].ToString();
            if (json.ContainsKey("lastQuestDate")) userData.lastQuestDate = json["lastQuestDate"].ToString();
            if (json.ContainsKey("mainQuestIndex")) userData.mainQuestIndex = int.Parse(json["mainQuestIndex"].ToString());
            if (json.ContainsKey("mainQuestProgress")) userData.mainQuestProgress = int.Parse(json["mainQuestProgress"].ToString());
            if (json.ContainsKey("attendanceCount")) userData.attendanceCount = int.Parse(json["attendanceCount"].ToString());
            // if (json.ContainsKey("isAdRemove")) userData.isAdRemove = bool.Parse(json["isAdRemove"].ToString()); // [Security] 영수증 검증 실행

            if (json.ContainsKey("profileIcon")) userData.profileIcon = json["profileIcon"].ToString();

            if (json.ContainsKey("upgradeStatLevels"))
            {
                userData.upgradeStatLevels.Clear();
                foreach (string key in json["upgradeStatLevels"].Keys)
                {
                    userData.upgradeStatLevels.Add(key, int.Parse(json["upgradeStatLevels"][key].ToString()));
                }
            }

            if (json.ContainsKey("formation"))
            {
                userData.formation.Clear();
                if (json["formation"].IsArray)
                {
                    foreach (JsonData item in json["formation"]) userData.formation.Add(item.ToString());
                }
            }

            if (json.ContainsKey("chatEnergy")) userData.chatEnergy = int.Parse(json["chatEnergy"].ToString());
            if (json.ContainsKey("dailyFreeChatCount")) userData.dailyFreeChatCount = int.Parse(json["dailyFreeChatCount"].ToString());
            if (json.ContainsKey("lastChatResetDate")) userData.lastChatResetDate = json["lastChatResetDate"].ToString();

            // Legacy Logic
            if (json.ContainsKey("characters"))
            {
                userData.characters.Clear();
                foreach (string key in json["characters"].Keys)
                    userData.characters.Add(key, CharacterData.FromJson(json["characters"][key]));
            }

            if (json.ContainsKey("weapons"))
            {
                userData.weapons.Clear();
                foreach (string key in json["weapons"].Keys)
                    userData.weapons.Add(key, WeaponData.FromJson(json["weapons"][key]));
            }

            if (json.ContainsKey("questList"))
            {
                userData.questList.Clear();
                if (json["questList"].IsArray)
                {
                    foreach (JsonData item in json["questList"]) userData.questList.Add(QuestData.FromJson(item));
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"데이터 파싱 에러(USER_DATA): {e.Message}");
        }
    }

    // [Deleted] 개별 파싱 메서드 제거 (ParseUserData로 통합)

    #endregion

    public void SendReportLog(string characterId, string content, string reason, System.Action<bool> onComplete = null)
    {
        Param param = new Param();
        param.Add("CharacterID", characterId);
        param.Add("Content", content);
        param.Add("Reason", reason);
        param.Add("Time", System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        Backend.GameLog.InsertLogV2("Report", param, bro =>
        {
            if (bro.IsSuccess())
            {
                Debug.Log("신고 로그 전송 성공");
                onComplete?.Invoke(true);
            }
            else
            {
                Debug.LogError($"신고 로그 전송 실패: {bro}");
                onComplete?.Invoke(false);
            }
        });
    }

    #region 타 유저 정보 조회
    public void GetUserDataByInDate(string targetInDate, System.Action<UserData> onComplete)
    {
        // [Change] 테이블 통합으로 인해 USER_DATA를 직접 조회합니다.
        // 주의: 뒤끝 콘솔에서 USER_DATA 테이블을 'Public(타인 조회 가능)'으로 설정하거나, 공개하고 싶은 컬럼(info, level 등)을 Public으로 설정해야 합니다.
        Where where = new Where();
        where.Equal("owner_inDate", targetInDate);

        Backend.GameData.Get("USER_DATA", where, 1, callback =>
        {
            if (callback.IsSuccess() && callback.FlattenRows().Count > 0)
            {
                UserData user = new UserData();
                JsonData json = callback.FlattenRows()[0];

                try
                {
                    if (json.ContainsKey("info")) user.info = json["info"].ToString();
                    if (json.ContainsKey("level")) user.level = int.Parse(json["level"].ToString());
                    if (json.ContainsKey("profileIcon")) user.profileIcon = json["profileIcon"].ToString();
                    // 추가 정보 파싱 가능
                }
                catch { }

                onComplete?.Invoke(user);
            }
            else
            {
                // [Fallback] 데이터가 없는 경우
                UserData emptyUser = new UserData();
                emptyUser.level = 0;
                emptyUser.info = "정보를 불러올 수 없습니다.";
                emptyUser.profileIcon = "Default";

                Debug.LogWarning($"[GetUserDataByInDate] 데이터 없음. Target: {targetInDate}");
                onComplete?.Invoke(emptyUser);
            }
        });
    }
    #endregion
}