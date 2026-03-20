using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class FriendSlotItem : MonoBehaviour
{
    [Header("Shared")]
    public TextMeshProUGUI nickText;
    public Button profileBtn;

    [Header("Friend Mode")]
    public GameObject friendGroup;
    public TextMeshProUGUI statusText;

    [Header("Request Mode")]
    public GameObject requestGroup;
    public Button acceptBtn;
    public Button rejectBtn;

    // [추가] 길드 관리 모드용 버튼
    [Header("Guild Manage Mode")]
    public Button manageBtn;

    // [수정] onManage 액션 추가
    public void SetGuildMember(string nick, string position, string lastLogin, Action<string> onProfile, Action onManage)
    {
        ResetUI();
        friendGroup.SetActive(true); // 기본 디자인(닉네임, 상태 등)은 친구 모드 공유

        // 직책 표시
        string posStr = position == "master" ? "<color=red>[M]</color> " :
                        position == "viceMaster" ? "<color=blue>[VM]</color> " : "";
        nickText.text = $"{posStr}{nick}";

        // 온라인 상태
        bool isOnline = CheckOnline(lastLogin);
        statusText.text = isOnline ? "<color=green>Online</color>" : "<color=gray>Offline</color>";

        // 프로필 보기
        profileBtn.onClick.AddListener(() => onProfile?.Invoke(nick));

        // [핵심] 관리 버튼 활성화 로직
        if (manageBtn != null)
        {
            if (onManage != null)
            {
                manageBtn.gameObject.SetActive(true);
                manageBtn.onClick.AddListener(() => onManage.Invoke());
            }
            else
            {
                manageBtn.gameObject.SetActive(false);
            }
        }
    }

    public void SetFriend(string nick, string lastLogin, Action<string> onProfile)
    {
        ResetUI();
        friendGroup.SetActive(true);
        nickText.text = nick;

        bool isOnline = CheckOnline(lastLogin);
        statusText.text = isOnline ? "<color=green>Online</color>" : "<color=gray>Offline</color>";

        profileBtn.onClick.AddListener(() => onProfile?.Invoke(nick));
    }

    public void SetRequest(string nick, string inDate, Action<string> onAccept, Action<string> onReject, Action<string> onProfile)
    {
        ResetUI();
        requestGroup.SetActive(true);
        nickText.text = nick;

        acceptBtn.onClick.AddListener(() => onAccept?.Invoke(inDate));
        rejectBtn.onClick.AddListener(() => onReject?.Invoke(inDate));
        profileBtn.onClick.AddListener(() => onProfile?.Invoke(nick));
    }

    private void ResetUI()
    {
        if (friendGroup) friendGroup.SetActive(false);
        if (requestGroup) requestGroup.SetActive(false);
        profileBtn.onClick.RemoveAllListeners();
        if (acceptBtn) acceptBtn.onClick.RemoveAllListeners();
        if (rejectBtn) rejectBtn.onClick.RemoveAllListeners();
    }

    private bool CheckOnline(string lastLoginStr)
    {
        if (string.IsNullOrEmpty(lastLoginStr)) return false;
        var diff = DateTime.UtcNow - DateTime.Parse(lastLoginStr).ToUniversalTime();
        return diff.TotalMinutes <= 5;
    }

    public void SetApplicant(string nick, string inDate, Action<string> onAccept, Action<string> onReject)
    {
        ResetUI();
        requestGroup.SetActive(true); // 요청 UI 그룹 재사용 (수락/거절 버튼 있음)

        // 수락/거절 버튼 텍스트나 아이콘이 다르다면 여기서 수정 가능
        if (nickText) nickText.text = nick;

        // 수락 버튼
        acceptBtn.onClick.RemoveAllListeners();
        acceptBtn.onClick.AddListener(() => onAccept?.Invoke(inDate));

        // 거절 버튼
        rejectBtn.onClick.RemoveAllListeners();
        rejectBtn.onClick.AddListener(() => onReject?.Invoke(inDate));

        // 프로필 버튼은 필요하면 연결 (가입 신청자 정보 보기)
        // profileBtn.onClick.AddListener(...) 
    }
}