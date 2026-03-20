using UnityEngine;
using UnityEngine.UI;
using TMPro;
using LitJson;
using Utils;

public class FriendUI : MonoBehaviour
{
    [Header("Tab & Popup")]
    public GameObject popupRoot;
    public Button openBtn, closeBtn, backBtn;
    public Button listTabBtn, reqTabBtn;
    public GameObject badgeExt, badgeTab;
    public TextMeshProUGUI countText;

    [Header("List")]
    public Transform content;
    public FriendSlotItem slotPrefab;

    private BackndFriendManager _manager;
    private bool _isListTab = true;

    [Header("Search")]
    public TMP_InputField searchInput;
    public Button searchBtn;

    public void Init(BackndFriendManager manager)
    {
        _manager = manager;
        popupRoot.SetActive(false);

        openBtn.onClick.AddListener(Open);
        closeBtn.onClick.AddListener(() => popupRoot.SetActive(false));
        backBtn.onClick.AddListener(() => popupRoot.SetActive(false));
        listTabBtn.onClick.AddListener(() => SwitchTab(true));
        reqTabBtn.onClick.AddListener(() => SwitchTab(false));
        searchBtn.onClick.AddListener(OnClickSearch);
        searchInput.onSubmit.AddListener((text) => OnClickSearch());
    }

    public void Open()
    {
        popupRoot.SetActive(true);
        SwitchTab(true); // 항상 목록 탭으로 시작
    }

    public void RefreshCurrentTab() => SwitchTab(_isListTab);

    // 친구 검색 로직
    private void OnClickSearch()
    {
        if (searchInput == null) return;

        string nick = searchInput.text.Trim();
        if (string.IsNullOrEmpty(nick)) return;

        // 매니저를 통해 프로필 열기 (친구 여부 상관없이 조회)
        _manager.OpenProfile(nick);

        // 검색 후 텍스트 비우기 (선택)
        searchInput.text = "";
    }

    private void SwitchTab(bool isList)
    {
        _isListTab = isList;
        foreach (Transform t in content) Destroy(t.gameObject); // 초기화

        if (isList)
        {
            // 친구 목록 조회
            _manager.GetFriendList(rows =>
            {
                countText.text = string.Format(LocalizationUtils.Get("LABEL_FRIEND_COUNT"), rows.Count);
                foreach (JsonData row in rows)
                {
                    var item = Instantiate(slotPrefab, content);
                    item.SetFriend(
                        row["nickname"].ToString(),
                        row["lastLogin"].ToString(),
                        (nick) => _manager.OpenProfile(nick)
                    );
                }
            });
            // 뱃지 상태 체크 (백그라운드)
            _manager.CheckRequestBadge(hasReq => SetBadges(hasReq));

        }
        else
        {
            // 요청 목록 조회
            _manager.GetRequestList(rows =>
            {
                SetBadges(rows.Count > 0);
                foreach (JsonData row in rows)
                {
                    var item = Instantiate(slotPrefab, content);
                    item.SetRequest(
                        row["nickname"].ToString(),
                        row["inDate"].ToString(),
                        (inDate) => _manager.AcceptRequest(inDate),
                        (inDate) => _manager.RejectRequest(inDate),
                        (nick) => _manager.OpenProfile(nick)
                    );
                }
            });
        }
    }

    private void SetBadges(bool active)
    {
        if (badgeExt) badgeExt.SetActive(active);
        if (badgeTab) badgeTab.SetActive(active);
    }
}