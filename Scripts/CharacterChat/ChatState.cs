using UnityEngine;
using System.Collections.Generic;
using BackEnd;

[System.Serializable]
public class EventLog
{
    public string log;
    public int priority; // 1 ~ 5 (1 is highest)
    public string timestamp;
    public string mergeKey; // 로그 병합용 키 (선택)

    public EventLog(string log, int priority, string mergeKey = null)
    {
        this.log = log;
        this.priority = priority;
        this.mergeKey = mergeKey;
        this.timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}

public static class ChatState
{
    [Header("Player Status")]
    public static string playerName = string.Empty;
    public static int level = 1;
    public static int currentStage;
    public static string partyMember;

    [Header("Recent Logs")]
    // 중요 이벤트 로그 기록 (다중 저장, 우선순위 처리)
    public static List<EventLog> eventLogs = new List<EventLog>();

    public static void StateUpdate()
    {
        if (Backend.IsInitialized)
        {
            playerName = Backend.UserNickName;
        }

        if (BackendGameData.userData != null)
        {
            level = BackendGameData.userData.level;
            currentStage = BackendGameData.userData.stage;

            // 파티 멤버 포맷팅
            if (BackendGameData.userData.formation != null)
            {
                partyMember = string.Join(", ", BackendGameData.userData.formation);
            }
        }

        Debug.Log($"캐릭터 챗 State\nplayerName: {playerName}\nlevel: {level}\ncurrentStage: {currentStage}\npartyMember: {partyMember}");
    }

    // 채팅 모드 활성화 여부 (외부에서 제어)
    public static bool IsChatting = false;

    // 중요 로그 추가 (우선순위 포함, mergeKey가 같으면 갱신)
    public static void AddEventLog(string logText, int priority, string mergeKey = null)
    {
        // 채팅 중이면 새로운 로그 차단 (대화 맥락 유지)
        if (IsChatting) return;

        // 병합 키가 있다면 기존 로그 검색
        if (!string.IsNullOrEmpty(mergeKey))
        {
            var existingLog = eventLogs.Find(x => x.mergeKey == mergeKey);
            if (existingLog != null)
            {
                // 내용 갱신 및 타임스탬프 업데이트
                existingLog.log = logText;
                existingLog.timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                existingLog.priority = priority; // 우선순위도 갱신
                Debug.Log($"[EventLog] 로그 갱신됨(Key:{mergeKey}): {logText}");

                // 갱신 되었으므로 정렬 다시 수행 (시간이 최신이 되었으므로)
                SortLogs();
                return; // 추가하지 않고 종료
            }
        }

        // 1. 새 로그 추가
        eventLogs.Add(new EventLog(logText, priority, mergeKey));
        Debug.Log($"[EventLog] 로그 추가됨: {logText} (P:{priority})");

        // 2. 개수 및 정렬 관리
        if (eventLogs.Count > 20)
        {
            SortLogs();
            // 맨 앞(중요도 낮고 오래된 것) 삭제
            if (eventLogs.Count > 20) eventLogs.RemoveAt(0);
        }
    }

    private static void SortLogs()
    {
        // 삭제를 위한 정렬: 중요도가 낮은(숫자가 큰) 순 -> 오래된(Timestamp 작은) 순
        eventLogs.Sort((a, b) =>
        {
            if (a.priority != b.priority) return b.priority.CompareTo(a.priority); // 중요도 내림차순(5->1)
            return string.Compare(a.timestamp, b.timestamp); // 시간 오름차순(과거->미래)
        });
    }

    // 중요 로그 여러 개 가져오기 (채팅 프롬프트용)
    public static List<EventLog> GetRecentLogs(int count)
    {
        if (eventLogs.Count == 0) return new List<EventLog>();

        // 중요도 높고(1) 최신인(Timestamp 큰) 순으로 정렬하여 반환
        var sortedLogs = new List<EventLog>(eventLogs);
        sortedLogs.Sort((a, b) =>
        {
            if (a.priority != b.priority) return a.priority.CompareTo(b.priority);
            return string.Compare(b.timestamp, a.timestamp); // 시간 내림차순(최신->과거)
        });

        int range = Mathf.Min(count, sortedLogs.Count);
        return sortedLogs.GetRange(0, range);
    }

    public static void RemoveLog(EventLog log)
    {
        var target = eventLogs.Find(x => x.log == log.log && x.timestamp == log.timestamp);
        if (target != null) eventLogs.Remove(target);
    }
}