using UnityEngine;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;
using Managers;
using Utils;

public class TitleUIManager : MonoBehaviour
{
    private static TitleUIManager _instance;
    public static TitleUIManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<TitleUIManager>();
            }
            return _instance;
        }
    }

    [Header("Login Panel")]
    public GameObject loginPanel;
    public Button guestLoginBtn;
    public Button googleLoginBtn;

    [Header("Nickname Panel")]
    public GameObject nicknamePanel;
    public TMP_InputField nicknameInputField;
    public Button nicknameConfirmBtn;

    [Header("Main")]
    public GameObject mainPanel;
    public Button logoutBtn;
    public Button gameStartBtn;
    public Button googleBindingBtn;

    [Header("Popup")]
    public GameObject popupPanel;
    public TextMeshProUGUI popupMessageText;
    public Button popupConfirmBtn;

    private void Awake()
    {
        _instance = this;
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        SoundManager.Instance.PlayBGM("Title");

        // 초기 UI 상태 설정
        if (loginPanel != null) loginPanel.SetActive(true);
        if (nicknamePanel != null) nicknamePanel.SetActive(false);
        if (popupPanel != null) popupPanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(false);

        if (loginCanvasGroup == null && loginPanel != null)
        {
            loginCanvasGroup = loginPanel.GetComponent<CanvasGroup>();
        }

        // 버튼 이벤트 연결
        if (guestLoginBtn != null) guestLoginBtn.onClick.AddListener(OnGuestLoginClick);
        if (googleLoginBtn != null) googleLoginBtn.onClick.AddListener(OnGoogleLoginClick);
        if (nicknameConfirmBtn != null) nicknameConfirmBtn.onClick.AddListener(OnNicknameConfirmClick);
        if (popupConfirmBtn != null) popupConfirmBtn.onClick.AddListener(ClosePopup);
        if (logoutBtn != null) logoutBtn.onClick.AddListener(OnLogoutClick);
        if (gameStartBtn != null) gameStartBtn.onClick.AddListener(OnGameStartClick);
        if (googleBindingBtn != null) googleBindingBtn.onClick.AddListener(() => BackendManager.Instance.StartGoogleBinding());
    }

    private void OnGuestLoginClick()
    {
        BackendManager.Instance.GuestLogin();
    }

    private void OnUnityLoginClick()
    {
        // 유니티 계정 로그인
        BackendManager.Instance.StartPlayerAccountsLogInAsync();
    }

    private void OnGoogleLoginClick()
    {
        BackendManager.Instance.StartGoogleLogin();
    }

    private void OnNicknameConfirmClick()
    {
        string nickname = nicknameInputField.text;
        if (string.IsNullOrEmpty(nickname))
        {
            ShowMessagePopup(LocalizationUtils.Get("MSG_INPUT_NICKNAME"));
            return;
        }
        BackendManager.Instance.UpdateNickname(nickname);
    }

    private void OnLogoutClick()
    {
        Debug.Log("로그아웃");
        BackendManager.Instance.LogoutCall((sucess, str) =>
        {
            if (sucess)
            {
                loginPanel.SetActive(true);
                SetLoginCanvasInteractable(true);
                FadeLoginCanvas(1, .5f);
                nicknamePanel.SetActive(false);
                popupPanel.SetActive(false);
                mainPanel.SetActive(false);
            }
            else
            {
                OnLogoutClick();
            }
        });
    }

    private void OnGameStartClick()
    {
        Debug.Log("게임 스타트");
        SceneTransitionManager.LoadScene(1);
    }

    public void ShowNicknamePanel()
    {
        if (loginPanel != null) loginPanel.SetActive(false);
        if (nicknamePanel != null) nicknamePanel.SetActive(true);
    }

    private System.Action _onPopupClose = null;

    public void ShowMainPanel()
    {
        if (loginPanel != null) loginPanel.SetActive(false);
        if (nicknamePanel != null) nicknamePanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);

        if (googleBindingBtn != null)
        {
            googleBindingBtn.gameObject.SetActive(BackendManager.Instance.IsGuest);
        }
    }

    public void ShowMessagePopup(string message, System.Action onClose = null)
    {
        _onPopupClose = onClose;

        if (popupPanel != null)
        {
            popupMessageText.text = message;
            popupPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning("Popup Panel is missing but message was: " + message);
        }
    }

    public void ClosePopup()
    {
        if (popupPanel != null) popupPanel.SetActive(false);

        _onPopupClose?.Invoke();
        _onPopupClose = null;
    }

    // =================================================================================
    // Login Canvas Control
    // =================================================================================

    public CanvasGroup loginCanvasGroup;

    public void SetLoginCanvasInteractable(bool interactable)
    {
        if (loginCanvasGroup != null) loginCanvasGroup.blocksRaycasts = interactable;
    }

    public void FadeLoginCanvas(float endValue, float duration)
    {
        if (loginCanvasGroup != null) loginCanvasGroup.DOFade(endValue, duration);
    }
}
