using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BackEnd;
using LitJson;
using System;

public class LeaderboardData
{
    public int rank;
    public string nickname;
    public string score;
    public string inDate;

    public override string ToString()
    {
        return $"{rank}위 : {nickname} (Score {score})";
    }
}

public class BackendLeaderboard
{
    private static BackendLeaderboard _instance = null;

    public static BackendLeaderboard Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new BackendLeaderboard();
            }
            return _instance;
        }
    }

    // 뒤끝 콘솔에서 생성한 리더보드 UUID를 여기에 입력해주세요.
    private string leaderboardUUID = "019b923c-b93e-76b0-be08-22b1ef13c7d6";

    public void UpdateMyScore(Action<bool, string> callback = null)
    {
        string tableName = "Leaderboards";
        string rowInDate = BackendGameData.Instance.leaderboardRowInDate;

        if (string.IsNullOrEmpty(rowInDate))
        {
            // 데이터가 없으면 먼저 생성(저장) 시도
            BackendGameData.Instance.UpdateStageOnly((success, msg) =>
            {
                if (success)
                {
                    // 저장 후 재시도
                    UpdateMyScore(callback);
                }
                else
                {
                    callback?.Invoke(false, msg);
                }
            });
            return;
        }

        Param param = new Param();
        param.Add("stage", BackendGameData.userData.stage);

        Debug.Log($"리더보드 수동 갱신 요청: {BackendGameData.userData.stage} (UUID: {leaderboardUUID})");

        // Docs: https://docs.backnd.com/sdk-docs/backend/base/leaderboard/user/update/
        Backend.Leaderboard.User.UpdateMyDataAndRefreshLeaderboard(leaderboardUUID, tableName, rowInDate, param, bro =>
        {
            if (bro.IsSuccess())
            {
                Debug.Log("리더보드 갱신(등록) 성공");
                callback?.Invoke(true, "성공");
            }
            else
            {
                Debug.LogError($"리더보드 갱신 실패: {bro}");
                callback?.Invoke(false, bro.GetMessage());
            }
        });
    }

    // [New] 동기식 리더보드 갱신 (종료 시 사용)
    public void UpdateMyScoreSync()
    {
        string tableName = "Leaderboards";
        string rowInDate = BackendGameData.Instance.leaderboardRowInDate;

        if (string.IsNullOrEmpty(rowInDate) || string.IsNullOrEmpty(leaderboardUUID)) return;

        Param param = new Param();
        param.Add("stage", BackendGameData.userData.stage);

        Debug.Log($"리더보드 동기 갱신 시도: {BackendGameData.userData.stage}");
        var bro = Backend.Leaderboard.User.UpdateMyDataAndRefreshLeaderboard(leaderboardUUID, tableName, rowInDate, param);

        if (bro.IsSuccess()) Debug.Log("리더보드 동기 갱신 성공");
        else Debug.LogError($"리더보드 동기 갱신 실패: {bro}");
    }

    private List<LeaderboardData> _cachedList = null;
    private float _lastFetchTime = -999f;
    private const float CACHE_DURATION = 300f; // 5분

    public void GetLeaderboardList(Action<List<LeaderboardData>> onComplete)
    {
        if (string.IsNullOrEmpty(leaderboardUUID))
        {
            Debug.LogError("리더보드 UUID가 설정되지 않았습니다. BackendLeaderboard.cs에서 UUID를 설정해주세요.");
            onComplete?.Invoke(null);
            return;
        }

        // [Optimizing] 캐싱된 데이터 확인
        if (_cachedList != null && Time.time - _lastFetchTime < CACHE_DURATION)
        {
            Debug.Log($"리더보드 캐시 사용 (Next fetch in {CACHE_DURATION - (Time.time - _lastFetchTime):F1}s)");
            onComplete?.Invoke(_cachedList);
            return;
        }

        Debug.Log("리더보드 조회 중...");
        // uuid, limit(최대 100), offset
        Backend.Leaderboard.User.GetLeaderboard(leaderboardUUID, 50, 0, bro =>
        {
            if (bro.IsSuccess())
            {
                Debug.Log($"리더보드 조회 성공: {bro}");
                List<LeaderboardData> list = new List<LeaderboardData>();

                JsonData json = bro.GetFlattenJSON();

                if (json.ContainsKey("rows"))
                {
                    foreach (JsonData row in json["rows"])
                    {
                        LeaderboardData data = new LeaderboardData();
                        data.rank = int.Parse(row["rank"].ToString());
                        data.nickname = row["nickname"].ToString();
                        data.score = row["score"].ToString();
                        data.inDate = row["gamerInDate"].ToString();
                        list.Add(data);
                    }
                }

                _cachedList = list;
                _lastFetchTime = Time.time;
                onComplete?.Invoke(list);
            }
            else
            {
                Debug.LogError($"리더보드 조회 실패: {bro}");
                onComplete?.Invoke(null);
            }
        });
    }
}
