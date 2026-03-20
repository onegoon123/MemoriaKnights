using BackEnd;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BackndChat;
using Utils;

public class ProfileUI : MonoBehaviour
{
    public GameObject popupRoot;
    public Image profileIcon;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI infoText;
    public Button actionButton; // 친구 추가/삭제 버튼
    public TextMeshProUGUI actionBtnText;
    public Button reportButton;
    public Button closeButton;

    private BackndFriendManager _manager;
    private MessageInfo _targetMessageInfo;
    private string _targetInDate;
    private bool _isFriend;

    public void Init(BackndFriendManager manager)
    {
        _manager = manager;
        closeButton.onClick.AddListener(ClosePopup);
        actionButton.onClick.AddListener(OnClickAction);
        reportButton.onClick.AddListener(OnClickReport);
        popupRoot.SetActive(false);
    }

    public void OpenPopup(string nickname, MessageInfo messageInfo = null)
    {
        if (messageInfo == null)
        {
            // 신고자의 채팅이 없을 경우, 임시 값 저장
            _targetMessageInfo = new MessageInfo();
            _targetMessageInfo.Index = 120;
            _targetMessageInfo.Tag = "1#global#server-1#1#2026-01-08T11:09:22.665Z#120";
        }
        else
        {
            _targetMessageInfo = messageInfo; // 신고를 위해 저장
        }

        popupRoot.SetActive(true);
        nameText.text = nickname;
        infoText.text = LocalizationUtils.Get("MSG_LOADING");
        actionButton.interactable = false;
        reportButton.interactable = nickname != Backend.UserNickName;
        actionBtnText.text = LocalizationUtils.Get("LABEL_DOTS");
    }

    public void SetInfoText(string msg) => infoText.text = msg;
    public void ClosePopup() => popupRoot.SetActive(false);

    // FriendManager에서 데이터 로드 완료 후 호출
    public void UpdateUI(string nick, string info, string inDate, string profileIconId, bool isFriend, bool isMe)
    {
        nameText.text = nick;
        infoText.text = info;
        _targetInDate = inDate;
        _isFriend = isFriend;
        UpdateIcon(profileIconId);

        if (isMe)
        {
            actionButton.interactable = false;
            actionBtnText.text = LocalizationUtils.Get("LABEL_ME");
        }
        else
        {
            actionButton.interactable = true;
            actionBtnText.text = isFriend ? LocalizationUtils.Get("BTN_DELETE_FRIEND") : LocalizationUtils.Get("BTN_REQUEST_FRIEND");
        }
    }

    private void UpdateIcon(string iconId)
    {
        if (string.IsNullOrEmpty(iconId) || iconId == "None" || iconId == "Default")
            iconId = "DefaultProfile";

        Sprite sp = Resources.Load<Sprite>($"Icon/{iconId}");

        // 만약 로드 실패, 파일이 없을 경우 -> 무조건 기본 캐릭터(Edeline) 로드 시도
        if (sp == null) sp = Resources.Load<Sprite>("Icon/Edeline");
        if (sp != null) profileIcon.sprite = sp;
    }

    private void OnClickAction()
    {
        _manager.ToggleFriendState(_targetInDate, _isFriend);
    }

    private void OnClickReport()
    {
        // BackndChatManager의 신고 기능 호출
        CommonPopupUI.Instance.ShowReport(
            "유저 신고",
            "신고 사유를 선택하고 내용을 입력해주세요.",
            "",
            (reason, details) =>
            {
                BackndChatManager.Instance.ReportUser(
                    _targetMessageInfo.Index,
                    _targetMessageInfo.Tag,
                    reason,
                    $"닉네임: {nameText.text} \n 신고 사유: {details}"// 뒤끝챗 신고 사유로 전송
                );

                ClosePopup();
            }
        );

        // 신고 후 팝업 닫기
        ClosePopup();
    }
}