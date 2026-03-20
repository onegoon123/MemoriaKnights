using UnityEngine;
using BackEnd;
using LitJson;
using System;

public class BackndFriendManager : MonoBehaviour
{
    private static BackndFriendManager _instance;
    public static BackndFriendManager Instance => _instance;

    [Header("UI References")]
    public FriendUI friendUI;
    public ProfileUI profileUI;

    private void Awake()
    {
        _instance = this;
        friendUI.Init(this);
        profileUI.Init(this);
    }

    #region Profile & Search
    // 프로필 열기 (닉네임 기반 조회)
    public void OpenProfile(string nickname, BackndChat.MessageInfo messageInfo = null)
    {
        profileUI.OpenPopup(nickname, messageInfo); // UI 먼저 열고 로딩 표시

        Backend.Social.GetUserInfoByNickName(nickname, callback =>
        {
            if (!callback.IsSuccess())
            {
                profileUI.SetInfoText("유저를 찾을 수 없습니다.");
                return;
            }

            JsonData row = callback.GetReturnValuetoJSON()["row"];
            string inDate = row["inDate"].ToString();
            string lastLogin = row.Keys.Contains("lastLogin") ? row["lastLogin"].ToString() : "";

            // 게임 데이터 조회
            BackendGameData.Instance.GetUserDataByInDate(inDate, gameData =>
            {
                // [수정] infoStr 뿐만 아니라 profileIconId도 추출
                string infoStr = (gameData != null) ? $"Lv.{gameData.level}\n{gameData.info}" : "데이터 없음";
                string iconId = (gameData != null) ? gameData.profileIcon : "Default";

                // 친구 여부 확인 및 UI 갱신 호출
                CheckFriendStatus(nickname, inDate, infoStr, iconId);


            });
        });
    }

    // 친구 상태인지 확인
    private void CheckFriendStatus(string nickname, string targetInDate, string infoStr, string iconId)
    {
        bool isMe = (nickname == Backend.UserNickName);
        if (isMe)
        {
            profileUI.UpdateUI(nickname, infoStr, targetInDate, iconId, false, true);
            return;
        }

        Backend.Friend.GetFriendList(100, callback =>
        {
            bool isFriend = false;
            if (callback.IsSuccess())
            {
                foreach (JsonData friend in callback.FlattenRows())
                {
                    if (friend["inDate"].ToString() == targetInDate)
                    {
                        isFriend = true;
                        break;
                    }
                }
            }
            profileUI.UpdateUI(nickname, infoStr, targetInDate, iconId, isFriend, false);
        });
    }
    #endregion

    #region Friend Actions (Add/Delete/Accept/Reject)

    // 친구 요청 or 삭제 (UI 버튼 하나로 처리)
    public void ToggleFriendState(string targetInDate, bool isCurrentlyFriend)
    {
        if (isCurrentlyFriend)
        {
            // 친구 삭제
            Backend.Friend.BreakFriend(targetInDate, callback =>
            {
                if (callback.IsSuccess())
                {
                    profileUI.ClosePopup();
                    friendUI.RefreshCurrentTab(); // 목록 갱신
                }
            });
        }
        else
        {
            // 친구 요청
            Backend.Friend.RequestFriend(targetInDate, callback =>
            {
                if (callback.IsSuccess()) profileUI.SetInfoText("요청을 보냈습니다.");
                else if (callback.GetStatusCode() == "409") profileUI.SetInfoText("이미 친구거나 요청 중입니다.");
                else profileUI.SetInfoText(callback.GetMessage());
            });
        }
    }

    public void AcceptRequest(string inDate)
    {
        Backend.Friend.AcceptFriend(inDate, cb => { if (cb.IsSuccess()) friendUI.RefreshCurrentTab(); });
    }

    public void RejectRequest(string inDate)
    {
        Backend.Friend.RejectFriend(inDate, cb => { if (cb.IsSuccess()) friendUI.RefreshCurrentTab(); });
    }
    #endregion

    #region List Fetching
    public void GetFriendList(Action<JsonData> onSuccess)
    {
        Backend.Friend.GetFriendList(100, callback =>
        {
            if (callback.IsSuccess()) onSuccess?.Invoke(callback.FlattenRows());
        });
    }

    public void GetRequestList(Action<JsonData> onSuccess)
    {
        Backend.Friend.GetReceivedRequestList(100, callback =>
        {
            if (callback.IsSuccess()) onSuccess?.Invoke(callback.FlattenRows());
        });
    }

    // 뱃지 확인용 (1개만 조회)
    public void CheckRequestBadge(Action<bool> onResult)
    {
        Backend.Friend.GetReceivedRequestList(1, cb =>
        {
            bool hasRequest = cb.IsSuccess() && cb.FlattenRows().Count > 0;
            onResult?.Invoke(hasRequest);
        });
    }
    #endregion
}