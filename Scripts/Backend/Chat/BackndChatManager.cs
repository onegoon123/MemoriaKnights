using UnityEngine;
using UnityEngine.UI;
using BackndChat;
using BackEnd;
using System;
using System.Collections.Generic;

// 채팅 타입을 구분하기 위한 열거형
public enum ChatType { World, Guild }

public class BackndChatManager : MonoBehaviour, IChatClientListener
{
    public static BackndChatManager Instance { get; private set; }

    // --- 설정 ---
    public const string NOTICE_TAG = "[NOTICE]";
    public List<string> adminNicknames = new List<string>() { "Admin", "GM", "Developer" };

    [Header("Network")]
    public string group = "global";
    public string channel = "server-1";

    [Header("Toggles & API")]
    [Tooltip("체크 시: 로컬 ToxicFilterAI 사용")]
    public bool useLocalProfanityFilter = true;
    [Tooltip("체크 시: Google Apps Script 사용")]
    public bool useLocalTranslation = true;
    public string googleScriptUrl = "";

    [Header("UI References")]
    public ChatUI worldChatUI; // 월드 채팅용 UI
    public ChatUI guildChatUI; // 길드 채팅용 UI
    public Button btnWorldChat;
    public GameObject worldChatRoot;

    // --- 내부 변수 ---
    private ChatClient _chatClient;
    private ChannelInfo _globalChannel;
    private ChannelInfo _guildChannel;
    private GoogleAppsScriptTranslateAPI _googleTranslator;

    // 번역 콜백 저장소
    private Dictionary<ulong, Action<string>> _translateCbs = new Dictionary<ulong, Action<string>>();

    private void Awake()
    {
        Instance = this;
        _googleTranslator = new GoogleAppsScriptTranslateAPI(this, googleScriptUrl);

        // 각 UI에 자신의 타입(World/Guild)을 알려주며 초기화
        if (worldChatUI) worldChatUI.Init(this, ChatType.World);
        if (guildChatUI) guildChatUI.Init(this, ChatType.Guild);
        btnWorldChat?.onClick.AddListener(OnOpen);

        ChatClientArguments args = new ChatClientArguments { Avatar = "Default" };
        _chatClient = new ChatClient(this, args);

        JoinGlobalChannel();
    }

    private void Update() => _chatClient?.Update();
    private void OnApplicationQuit() => _chatClient?.Dispose();
    
    private void OnOpen() => worldChatRoot.SetActive(!worldChatRoot.activeSelf);

    // --- 1. 채널 접속 ---
    public void JoinGlobalChannel() => _chatClient.SendJoinOpenChannel(group, channel);
    
    // [중요] BackndGuildManager에서 호출하는 함수 이름과 일치시킴
    public void JoinGuildChannel() => _chatClient.SendJoinGuildChannel();

    // --- 2. 메시지 전송 (통합 로직) ---

    public void SendMessage(ChatType type, string msg)
    {
        ChannelInfo target = (type == ChatType.Guild) ? _guildChannel : _globalChannel;

        if (target == null)
        {
            Debug.LogWarning($"{type} 채널에 접속되지 않았습니다.");
            return;
        }

        if (string.IsNullOrEmpty(msg)) return;

        // 공지 태그 보안
        if (msg.StartsWith(NOTICE_TAG)) msg = msg.Replace(NOTICE_TAG, "");

        // 로컬 비속어 필터
        if (useLocalProfanityFilter && ToxicFilterAI.Instance != null)
        {
            var analysis = ToxicFilterAI.Instance.AnalyzeDetailed(msg);
            if (analysis.IsToxic)
            {
                Debug.LogWarning($"[Filter] 비속어 감지 (Score: {analysis.Score:F3})");
                msg = "(심한욕설)"; 
            }
        }

        _chatClient.SendChatMessage(target.ChannelGroup, target.ChannelName, target.ChannelNumber, msg);
    }

    // 관리자 공지
    public void SendAdminNotice(string content)
    {
        if (!adminNicknames.Contains(Backend.UserNickName) || _globalChannel == null) return;
        _chatClient.SendChatMessage(_globalChannel.ChannelGroup, _globalChannel.ChannelName, _globalChannel.ChannelNumber, $"{NOTICE_TAG}{content}");
    }

    // 시스템 메시지
    public void SendSystemMessage(string itemName)
    {
        if (_globalChannel == null) return;
        string msg = $"{NOTICE_TAG}{Backend.UserNickName}님이 S급 [{itemName}] 획득!";
        _chatClient.SendChatMessage(_globalChannel.ChannelGroup, _globalChannel.ChannelName, _globalChannel.ChannelNumber, msg);
    }

    // 신고
    public void ReportUser(ulong idx, string tag, string keyword, string reason) => _chatClient.SendReportChatMessage(idx, tag, keyword, reason);

    // [기능 복구] 번역 요청
    public void RequestTranslate(MessageInfo info, string lang, Action<string> onSucc, Action<string> onErr)
    {
        if (useLocalTranslation)
        {
            if (string.IsNullOrEmpty(googleScriptUrl)) { onErr?.Invoke("URL Error"); return; }
            _googleTranslator.Translate(info.Message, lang, onSucc, onErr);
        }
        else
        {
            _translateCbs[info.Index] = onSucc;
            _chatClient.SendTranslateChatMessage(info, new List<string> { lang });
        }
    }

    // --- 3. 리스너 (수신 및 분배) ---

    public void OnJoinChannel(ChannelInfo info)
    {
        if (info.ChannelGroup.Equals("Guild", StringComparison.OrdinalIgnoreCase))
        {
            _guildChannel = info;
            Debug.Log($"길드 채널 입장: {info.ChannelName}");
        }
        else
        {
            _globalChannel = info;
            Debug.Log($"글로벌 채널 입장: {info.ChannelName}");
        }
    }

    public void OnChatMessage(MessageInfo info)
    {
        bool isMine = info.GamerName == Backend.UserNickName;
        bool isNotice = info.Message.StartsWith(NOTICE_TAG);
        bool isGuildMsg = info.ChannelGroup.Equals("Guild", StringComparison.OrdinalIgnoreCase);

        // [핵심] 메시지 타입에 따라 다른 UI로 보냄
        if (isGuildMsg)
        {
            if (guildChatUI != null) guildChatUI.AddMessageSlot(info, isMine, isNotice, true);
        }
        else
        {
            if (worldChatUI != null) worldChatUI.AddMessageSlot(info, isMine, isNotice, false);
        }
    }

    public void OnTranslateMessage(List<MessageInfo> msgs)
    {
        foreach (var msg in msgs)
        {
            if (_translateCbs.TryGetValue(msg.Index, out var cb))
            {
                cb?.Invoke(msg.Message);
                _translateCbs.Remove(msg.Index);
            }
        }
    }

    public void OnSuccess(SUCCESS_MESSAGE success, object param)
    {
        if (success == SUCCESS_MESSAGE.REPORT)
            CommonPopupUI.Instance.ShowConfirm("알림", "신고가 접수되었습니다.");
    }

    public void OnError(ERROR_MESSAGE error, object param)
    {
        if (error == ERROR_MESSAGE.TOO_MANY_REPORT)
            CommonPopupUI.Instance.ShowConfirm("알림", "이미 신고한 사용자입니다.");
        else if (error == ERROR_MESSAGE.LIMIT_REPORT_MESSAGE_DAYS)
            CommonPopupUI.Instance.ShowConfirm("알림", "오래된 채팅 메시지이므로 신고가 불가능합니다.");
    }

    // 미사용 인터페이스
    public void OnLeaveChannel(ChannelInfo c) { }
    public void OnJoinChannelPlayer(string g, string n, ulong num, PlayerInfo p) { }
    public void OnLeaveChannelPlayer(string g, string n, ulong num, PlayerInfo p) { }
    public void OnUpdatePlayerInfo(string g, string n, ulong num, PlayerInfo p) { }
    public void OnChangeGamerName(string o, string n) { }
    public void OnWhisperMessage(WhisperMessageInfo m) { }
    public void OnHideMessage(MessageInfo m) { }
    public void OnDeleteMessage(MessageInfo m) { }
}