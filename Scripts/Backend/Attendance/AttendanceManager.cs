using System;
using System.Collections.Generic;
using UnityEngine;
using BackEnd;

namespace Managers
{
    [Serializable]
    public class AttendanceReward
    {
        public string itemId;
        public int amount;
    }

    public class AttendanceManager : MonoBehaviour
    {
        // 차트 ID (Backend Console)
        private string attendanceChartId = "221969";

        // 출석 보상 리스트
        public List<AttendanceReward> monthlyRewards = new List<AttendanceReward>();

        // UI 참조
        public Managers.UI.AttendanceUI attendanceUI;

        // 오늘 보상을 받을 수 있는지 여부
        public bool hasPendingReward = false;
        private DateTime _verifiedServerDate;
        private Action _onCompleteCallback;

        // 뒤끝 서버에서 출석 보상 차트 불러오기
        private void LoadChartData()
        {
            Debug.Log($"[{attendanceChartId}] 차트 불러오기를 요청합니다.");

            var bro = Backend.Chart.GetChartContents(attendanceChartId);

            if (bro.IsSuccess())
            {
                Debug.Log("차트 불러오기에 성공했습니다. : " + bro);

                monthlyRewards.Clear();
                LitJson.JsonData rows = bro.FlattenRows();

                for (int i = 0; i < rows.Count; i++)
                {
                    try
                    {
                        LitJson.JsonData data = rows[i];

                        // 차트 컬럼명 가정: "itemsId" or "type", "num" or "amount"
                        // 기존 코드를 유지하되 차트 키에 맞춰 수정
                        string itemId = data.ContainsKey("itemId") ? data["itemId"].ToString() : "Gold";
                        int amount = data.ContainsKey("num") ? int.Parse(data["num"].ToString()) : 0;

                        monthlyRewards.Add(new AttendanceReward { itemId = itemId, amount = amount });
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"차트 데이터 파싱 중 오류 발생 (Row {i}): {e.Message}");
                    }
                }

                Debug.Log($"차트 데이터 로드 완료: {monthlyRewards.Count}개의 보상 정보");
            }
            else
            {
                Debug.LogError($"차트 불러오기 실패: {bro}");
            }
        }

        // 출석 체크 (LoginSequenceManager에서 호출)
        public void CheckAttendance(Action onComplete = null)
        {
            _onCompleteCallback = onComplete; // 멤버 변수로 저장하거나 CheckDailyStatus로 전달

            // 출석 보상 불러오기
            if (monthlyRewards.Count <= 0)
            {
                LoadChartData();
            }

            // 서버 시간 가져오기
            var bro = Backend.Utils.GetServerTime();

            if (bro.IsSuccess())
            {
                string serverTimeStr = bro.GetReturnValuetoJSON()["utcTime"].ToString();
                DateTime serverTime = DateTime.Parse(serverTimeStr);
                _verifiedServerDate = serverTime;

                CheckDailyStatus(serverTime);
            }
            else
            {
                Debug.LogError("서버 시간을 가져오는데 실패했습니다.");
                _onCompleteCallback?.Invoke(); // 실패 시에도 다음 단계로 진행
            }
        }

        private void CheckDailyStatus(DateTime today)
        {
            UserData user = BackendGameData.userData;
            if (user == null) return;

            DateTime lastLogin;
            hasPendingReward = false;

            // 1. 월 변경 (isNewMonth) 체크
            bool isNewMonth = false;
            if (string.IsNullOrEmpty(user.lastLoginDate))
            {
                isNewMonth = true;
            }
            else
            {
                if (DateTime.TryParse(user.lastLoginDate, out lastLogin))
                {
                    if (lastLogin.Month != today.Month || lastLogin.Year != today.Year)
                    {
                        isNewMonth = true;
                    }
                }
                else
                {
                    isNewMonth = true; // 날짜 파싱 실패 시 안전하게 초기화
                }
            }

            if (isNewMonth)
            {
                Debug.Log($"새로운 달({today.Month}월)이 시작되었습니다. 출석 횟수를 초기화합니다.");
                user.attendanceCount = 0;
            }

            // 2. 오늘 보상 수령 여부 및 보상 잔여 여부 체크
            bool isAlreadyClaimedToday = false;

            if (!isNewMonth)
            {
                if (DateTime.TryParse(user.lastLoginDate, out lastLogin))
                {
                    if (lastLogin.Date >= today.Date)
                    {
                        // 오늘 이미 보상을 수령함.
                        isAlreadyClaimedToday = true;
                    }
                }
            }

            bool hasMoreRewards = (user.attendanceCount < monthlyRewards.Count);

            if (!isAlreadyClaimedToday && hasMoreRewards)
            {
                hasPendingReward = true;
            }
            else
            {
                hasPendingReward = false;
                if (!hasMoreRewards) Debug.Log("이번 달 모든 보상을 수령했습니다.");
                else if (isAlreadyClaimedToday) Debug.Log("오늘은 이미 보상을 수령했습니다.");
            }

            Debug.Log($"[CheckDailyStatus] pending:{hasPendingReward}, count:{user.attendanceCount}, isNewMonth:{isNewMonth}");

            // UI가 있다면 초기화
            if (attendanceUI != null)
            {
                if (hasPendingReward || !isAlreadyClaimedToday)
                {
                    attendanceUI.Initialize(this, _onCompleteCallback);
                    attendanceUI.Open();
                }
                else
                {
                    attendanceUI.Initialize(this);
                    _onCompleteCallback?.Invoke();
                }
            }
            else
            {
                _onCompleteCallback?.Invoke();
            }
        }

        // UI에서 호출 (화면 터치 시 보상 수령)
        public void ClaimReward()
        {
            if (!hasPendingReward)
            {
                Debug.Log("보상을 수령할 수 없는 상태입니다.");
                return;
            }

            ProcessAttendance(_verifiedServerDate);
        }

        private void ProcessAttendance(DateTime today)
        {
            UserData user = BackendGameData.userData;
            if (user == null)
            {
                Debug.LogError("UserData가 null입니다.");
                return;
            }

            // 현재까지 받은 보상 개수
            int nextRewardIndex = user.attendanceCount;

            if (nextRewardIndex >= monthlyRewards.Count)
            {
                Debug.LogError("보상 인덱스 범위를 초과했습니다.");
                return;
            }

            user.attendanceCount++;
            user.lastLoginDate = today.ToString("yyyy-MM-dd");
            hasPendingReward = false;

            GiveReward(nextRewardIndex);

            // UI 갱신
            if (attendanceUI != null) attendanceUI.RefreshUI();
        }

        private void GiveReward(int dayIndex)
        {
            // 리스트 체크
            if (dayIndex < 0) return;

            int rewardIndex = dayIndex % monthlyRewards.Count;
            if (dayIndex >= monthlyRewards.Count) rewardIndex = monthlyRewards.Count - 1;

            if (monthlyRewards.Count == 0) return;

            var reward = monthlyRewards[rewardIndex];

            Debug.Log($"보상 지급: {dayIndex + 1}일차 - {reward.amount} {reward.itemId}");

            // 보상 적용
            switch (reward.itemId)
            {
                case "Gold":
                    BackendGameData.userData.gold += reward.amount;
                    break;
                case "Diamond":
                    BackendGameData.userData.diamond += reward.amount;
                    break;
                case "ChatEnergy":
                    ChatEnergyManager.AddEnergy(reward.amount, (s, b) => { if (s) BackendGameData.userData.chatEnergy = b; });
                    break;
            }

            // UI 알림 표시
            // TitleUIManager.Instance.ShowRewardPopup(reward);
        }
    }
}
