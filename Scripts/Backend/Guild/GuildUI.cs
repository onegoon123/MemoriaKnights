using UnityEngine;
using UnityEngine.UI;
using TMPro;
using LitJson;
using System;
using Utils;

public class GuildUI : MonoBehaviour
{
    [Header("Open & Badges")]
    public Button openBtn;
    public Button closeBtn;
    public GameObject badgeExt, badgeInfo, badgeManage;

    [Header("Main Panels")]
    public GameObject root;
    public GameObject searchPanel, myGuildPanel;
    public Button tabSearch, tabMyGuild;

    [Header("Search UI")]
    public TMP_InputField searchInput;
    public Button btnSearch, btnOpenCreate;
    public Transform listContent;
    public GuildListItem itemPrefab;

    [Header("My Guild UI")]
    public TextMeshProUGUI txtName;
    public TextMeshProUGUI txtOnline;
    public Button btnOpenInfo;

    [Header("Member Info Popup")]
    public GameObject popupInfo;
    public Transform memberContent;
    public FriendSlotItem memberPrefab;
    public Button btnInfoClose, btnToggleManage, btnWithdraw, btnDelete;
    public TextMeshProUGUI txtToggleManage;

    [Header("Option Popup")]
    public GuildMemberOptionPopup optionPopup;

    private bool _isManageMode;

    private void Start()
    {
        optionPopup.Init();
        InitListeners();
        Invoke(nameof(RefreshBadges), 1f);
    }

    private void InitListeners()
    {
        openBtn.onClick.AddListener(OnOpen);
        closeBtn.onClick.AddListener(() => root.SetActive(false));

        // 탭 전환
        tabSearch.onClick.AddListener(() => SwitchTab(true));
        tabMyGuild.onClick.AddListener(() => { if (BackndGuildManager.Instance.HasGuild) SwitchTab(false); });

        // 검색 및 생성 (CommonPopupUI 활용)
        btnSearch.onClick.AddListener(OnSearch);
        btnOpenCreate.onClick.AddListener(() =>
            CommonPopupUI.Instance.ShowInput(LocalizationUtils.Get("TITLE_GUILD_CREATE"), LocalizationUtils.Get("MSG_GUILD_NAME_INPUT"), "", OnCreateConfirm));

        // 정보 및 관리
        btnOpenInfo.onClick.AddListener(OnOpenInfo);
        btnInfoClose.onClick.AddListener(() => popupInfo.SetActive(false));
        btnToggleManage.onClick.AddListener(OnToggleManage);
        btnWithdraw.onClick.AddListener(() => HandleLeave(false)); // 탈퇴
        btnDelete.onClick.AddListener(() => HandleLeave(true));   // 해체
    }

    // --- Main Logic ---

    private void OnOpen()
    {
        root.SetActive(true);
        popupInfo.SetActive(false);
        BackndGuildManager.Instance.GetMyGuildInfo(() =>
        {
            RefreshBadges();
            SwitchTab(!BackndGuildManager.Instance.HasGuild);
        });
    }

    private void SwitchTab(bool isSearch)
    {
        searchPanel.SetActive(isSearch);
        myGuildPanel.SetActive(!isSearch);
        if (isSearch) OnSearch(); else UpdateMyGuildUI();
    }

    private void UpdateMyGuildUI()
    {
        var info = BackndGuildManager.Instance.MyGuildInfo;
        if (info == null) return;

        txtName.text = info["guildName"].ToString();
        int total = int.Parse(info["memberCount"].ToString());

        txtOnline.text = LocalizationUtils.Get("MSG_LOADING");
        BackndGuildManager.Instance.GetGuildMemberList(info["inDate"].ToString(), rows =>
        {
            int online = 0;
            foreach (JsonData row in rows)
                if (IsOnline(row["lastLogin"].ToString())) online++;
            txtOnline.text = $"({total}/{online})";
        });
        RefreshBadges();
    }

    private void RefreshBadges()
    {
        bool hasGuild = BackndGuildManager.Instance.HasGuild;
        if (hasGuild)
            BackndGuildManager.Instance.CheckJoinRequestCount(cnt => SetBadges(cnt > 0));
        else
            SetBadges(false);
    }

    private void SetBadges(bool active)
    {
        if (badgeExt) badgeExt.SetActive(active);
        if (badgeInfo) badgeInfo.SetActive(active);
        if (badgeManage) badgeManage.SetActive(active);
    }

    // --- Search & Create ---

    private void OnSearch()
    {
        ClearList(listContent);
        BackndGuildManager.Instance.GetGuildList(rows =>
        {
            string filter = searchInput.text.Trim();
            foreach (JsonData row in rows)
            {
                string nm = row["guildName"].ToString();
                if (!string.IsNullOrEmpty(filter) && !nm.Contains(filter)) continue;
                Instantiate(itemPrefab, listContent).SetData(nm, int.Parse(row["memberCount"].ToString()), row["inDate"].ToString(),
                    id => BackndGuildManager.Instance.RequestJoinGuild(id));
            }
        });
    }

    // CommonPopupUI 콜백
    private void OnCreateConfirm(string name)
    {
        BackndGuildManager.Instance.CreateGuild(name, 1, 
            () => SwitchTab(false), 
            err => CommonPopupUI.Instance.ShowConfirm("실패", $"길드 생성에 실패했습니다. {err}"));
    }

    // --- Info & Manage ---

    private void OnOpenInfo()
    {
        popupInfo.SetActive(true);
        _isManageMode = false;
        RefreshInfoUI();
    }

    private void OnToggleManage() { _isManageMode = !_isManageMode; RefreshInfoUI(); }

    private void RefreshInfoUI()
    {
        ClearList(memberContent);
        string myPos = BackndGuildManager.Instance.MyPosition;
        bool isStaff = myPos == "master" || myPos == "viceMaster";

        btnToggleManage.gameObject.SetActive(isStaff);
        txtToggleManage.text = _isManageMode ? LocalizationUtils.Get("BTN_RETURN") : LocalizationUtils.Get("BTN_JOIN_MANAGE");
        btnWithdraw.gameObject.SetActive(!_isManageMode);
        btnDelete.gameObject.SetActive(_isManageMode && myPos == "master");

        if (_isManageMode) LoadApplicants(); else LoadMembers(myPos);
        RefreshBadges();
    }

    private void LoadMembers(string myPos)
    {
        var info = BackndGuildManager.Instance.MyGuildInfo;
        string myId = BackndGuildManager.Instance.MyUserInDate;

        BackndGuildManager.Instance.GetGuildMemberList(info["inDate"].ToString(), rows =>
        {
            foreach (JsonData row in rows)
            {
                string uid = row["gamerInDate"].ToString();
                string nick = row["nickname"].ToString();
                string pos = row["position"].ToString();

                Action onManage = null;
                // 관리 권한: 마스터/부마스터만 가능, 자기 자신 제외, 부마스터는 마스터 관리 불가
                if ((myPos == "master" || myPos == "viceMaster") && uid != myId)
                    if (!(myPos == "viceMaster" && pos == "master"))
                        onManage = () => optionPopup.Open(nick, uid, pos, myPos, RefreshInfoUI);

                Instantiate(memberPrefab, memberContent).SetGuildMember(nick, pos, row["lastLogin"].ToString(),
                    n => BackndFriendManager.Instance?.OpenProfile(n), onManage);
            }
        });
    }

    private void LoadApplicants()
    {
        BackndGuildManager.Instance.GetJoinRequestList(rows =>
        {
            foreach (JsonData row in rows)
                Instantiate(memberPrefab, memberContent).SetApplicant(row["nickname"].ToString(), row["inDate"].ToString(),
                    id => BackndGuildManager.Instance.AcceptJoinRequest(id, RefreshInfoUI),
                    id => BackndGuildManager.Instance.RejectJoinRequest(id, RefreshInfoUI));
        });
    }

    private void HandleLeave(bool isDelete)
    {
        BackndGuildManager.Instance.WithdrawGuild();
        popupInfo.SetActive(false);
        SwitchTab(true);
    }

    private void ClearList(Transform t) { foreach (Transform c in t) Destroy(c.gameObject); }
    private bool IsOnline(string time) => (DateTime.UtcNow - DateTime.Parse(time).ToUniversalTime()).TotalMinutes <= 5;
}