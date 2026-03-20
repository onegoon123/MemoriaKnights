using UnityEngine;
using BackEnd;
using System;

public class IdleRewardManager : MonoBehaviour
{
    public static IdleRewardManager Instance;
    public IdleRewardUI ui;

    public double maxOfflineHours = 24.0;

    private void Awake()
    {
        Instance = this;
    }

    public void CheckOfflineReward(Action onComplete = null)
    {
        if (BackendGameData.userData == null)
        {
             onComplete?.Invoke();
             return;
        }

        string disconnectTimeStr = BackendGameData.Instance.lastLogoutTime;
        if (string.IsNullOrEmpty(disconnectTimeStr))
        {
            Debug.Log("첫 실행이거나 오프라인 기록이 없습니다.");
            onComplete?.Invoke();
            return;
        }

        // Get Server Time
        Backend.Utils.GetServerTime(callback =>
        {
            if (callback.IsSuccess())
            {
                string serverTimeStr = callback.GetReturnValuetoJSON()["utcTime"].ToString();
                DateTime serverTime = DateTime.Parse(serverTimeStr);
                DateTime disconnectTime = DateTime.Parse(disconnectTimeStr);

                TimeSpan duration = serverTime - disconnectTime;

                Debug.Log($"현재시간 : {serverTime}, 마지막 접속시간 : {disconnectTime}");

                // Clamp to max duration
                double totalMinutes = duration.TotalMinutes;
                if (totalMinutes > maxOfflineHours * 60)
                {
                    totalMinutes = maxOfflineHours * 60;
                    duration = TimeSpan.FromMinutes(totalMinutes);
                }

                if (totalMinutes < 1)
                {
                    Debug.Log("오프라인 시간이 너무 짧아 보상이 없습니다.");
                    onComplete?.Invoke();
                    return;
                }

                CalculateAndShowReward(duration, onComplete);
            }
            else
            {
                Debug.LogError("서버 시간 조회 실패: " + callback);
                onComplete?.Invoke();
            }
        });
    }

    private void CalculateAndShowReward(TimeSpan duration, Action onComplete)
    {
        int currentStage = BackendGameData.userData.stage;

        double goldPerMin = BalanceManager.Instance.GetIdleGoldPerMin(currentStage);
        double expPerMin = BalanceManager.Instance.GetIdleExpPerMin(currentStage);
        
        // 총 보상 계산 (분당 보상 * 오프라인 시간)
        double totalMinutes = Math.Floor(duration.TotalMinutes); // 소수점 버림
        double goldReward = totalMinutes * goldPerMin;
        double expReward = totalMinutes * expPerMin;

        Debug.Log($"오프라인 보상 계산: {duration.TotalMinutes:#.0}분 경과 -> 골드: {goldReward}, 경험치: {expReward}");

        if (goldReward > 0 || expReward > 0)
        {
            ui.Show(duration, goldReward, expReward, onComplete);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

}
