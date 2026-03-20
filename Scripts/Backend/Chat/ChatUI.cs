using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BackndChat;

public class ChatUI : MonoBehaviour
{
    public TMP_InputField inputField;
    public Button sendButton;
    public Transform content;
    public ChatMessageItem slotPrefab;

    private BackndChatManager _manager;
    private ChatType _myType; // 내 UI 타입 (World 또는 Guild)

    // 초기화 시 타입을 받음
    public void Init(BackndChatManager manager, ChatType type)
    {
        _manager = manager;
        _myType = type;

        sendButton.onClick.RemoveAllListeners();
        sendButton.onClick.AddListener(OnSend);
        inputField.onSubmit.AddListener(t => OnSend());
    }

    private void OnSend()
    {
        string text = inputField.text.Trim();
        if (string.IsNullOrEmpty(text)) return;

        // 공지 명령어 처리 (월드챗에서만 가능하게 할지 선택, 여기선 둘 다 허용)
        if (text.StartsWith("/공지 "))
        {
            string noticeContent = text.Substring(4).Trim();
            _manager.SendAdminNotice(noticeContent);
        }
        else
        {
            // 내 타입(World/Guild)에 맞춰 전송 요청
            _manager.SendMessage(_myType, text);
        }

        inputField.text = "";
        inputField.ActivateInputField();
    }

    public void AddMessageSlot(MessageInfo info, bool isMine, bool isNotice, bool isGuildMsg)
    {
        var slot = Instantiate(slotPrefab, content);
        slot.SetData(info, isMine, isNotice);

        // 프로필 보기 연결
        if (slot.nameTextBtn != null)
        {
            slot.nameTextBtn.onClick.AddListener(() => 
            {
                if(BackndFriendManager.Instance != null)
                    BackndFriendManager.Instance.OpenProfile(info.GamerName, info);
            });
        }
    }
}