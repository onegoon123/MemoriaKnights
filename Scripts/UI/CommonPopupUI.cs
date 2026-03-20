using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using Utils;

public class CommonPopupUI : MonoBehaviour
{
    public static CommonPopupUI Instance { get; private set; }
    public bool IsOpen => panel != null && panel.activeSelf;

    [Header("UI Refs")]
    [SerializeField] private GameObject panel;
    [SerializeField] private GameObject noticeArea, confirmArea, inputArea, reportArea;
    [SerializeField] private TextMeshProUGUI txtTitle, noticeContent, confirmContent, inputContent, reportContent;
    [SerializeField] private TMP_InputField inputField, reportInputField;
    [SerializeField] private TMP_Dropdown reportDropdown;
    [SerializeField] private Button btnConfirm, btnCancel, btnBack;

    [Header("Reward UI Refs")] // [추가] 보상 관련 UI
    [SerializeField] private RectTransform itemParent;
    [SerializeField] private GameObject itemPrefab;

    private Action _onConfirm;
    private Action<string> _onInputConfirm;
    private Action<string, string> _onReportConfirm;
    private Action _onCancel;

    // 신고 사유 목록
    private List<string> _reportReasons;

    // [변경] Reward 모드 추가
    private enum PopupMode { Notice, Confirm, Input, Report, Reward }
    private PopupMode _currentMode;

    private void Awake()
    {
        Instance = this;

        // 신고 사유 초기화는 Start에서 진행 (Localization 로드 대기)
    }

    private void Start()
    {
        _reportReasons = new() {
            LocalizationUtils.Get("REPORT_REASON_ABUSE"),
            LocalizationUtils.Get("REPORT_REASON_SPAM"),
            LocalizationUtils.Get("REPORT_REASON_SEXUAL"),
            LocalizationUtils.Get("REPORT_REASON_HATE"),
            LocalizationUtils.Get("REPORT_REASON_THREAT"),
            LocalizationUtils.Get("REPORT_REASON_HACK"),
            LocalizationUtils.Get("REPORT_REASON_BUG")
        };

        // 드롭다운 초기화
        if (reportDropdown != null)
        {
            reportDropdown.ClearOptions();
            reportDropdown.AddOptions(_reportReasons);
        }

        panel?.SetActive(false);

        btnConfirm?.onClick.AddListener(OnConfirm);
        btnCancel?.onClick.AddListener(OnCancel);
        btnBack?.onClick.AddListener(OnCancel);

        // 입력 모드일 때만 2글자 검사
        inputField?.onValueChanged.AddListener(val =>
        {
            if (_currentMode == PopupMode.Input)
                btnConfirm.interactable = val.Length >= 2;
        });
        reportInputField?.onValueChanged.AddListener(val =>
        {
            if (_currentMode == PopupMode.Report)
                btnConfirm.interactable = val.Length >= 2;
        });

        // 드롭다운 초기화
        if (reportDropdown != null)
        {
            reportDropdown.ClearOptions();
            reportDropdown.AddOptions(_reportReasons);
        }
    }

    // Notice 팝업
    public void ShowNotice(string title, string content, Action onConfirm, Action onCancel = null)
    {
        Setup(title, PopupMode.Notice, onCancel);
        noticeContent.text = content;
        _onConfirm = onConfirm;
        btnConfirm.interactable = true;
    }

    public void ShowConfirm(string title, string content, Action onConfirm = null)
    {
        Setup(title, PopupMode.Confirm, null);
        btnCancel.gameObject.SetActive(false);
        confirmContent.text = content;
        _onConfirm = onConfirm;
        btnConfirm.interactable = true;
    }

    // Input 팝업
    public void ShowInput(string title, string content, string defaultVal, Action<string> onConfirm, Action onCancel = null)
    {
        Setup(title, PopupMode.Input, onCancel);
        inputField.text = defaultVal;
        inputContent.text = content;
        _onInputConfirm = onConfirm;
        btnConfirm.interactable = defaultVal.Length >= 2; // 초기값 검사
    }

    // Report 팝업
    public void ShowReport(string title, string content, string defaultVal, Action<string, string> onConfirm, Action onCancel = null)
    {
        Setup(title, PopupMode.Report, onCancel);
        reportInputField.text = defaultVal;
        reportContent.text = content;
        _onReportConfirm = onConfirm;
        btnConfirm.interactable = defaultVal.Length >= 2;
        reportDropdown.value = 0;
    }

    // Item Reward 팝업 (단일)
    public void ShowItemReward(string title, string itemId, double amount, Action onConfirm = null)
    {
        Setup(title, PopupMode.Reward, null);
        btnCancel.gameObject.SetActive(false); // 보상은 확인 버튼만 존재
        _onConfirm = onConfirm;
        btnConfirm.interactable = true;

        // 아이템 생성
        foreach (RectTransform child in itemParent) Destroy(child.gameObject);

        GameObject obj = Instantiate(itemPrefab, itemParent);
        // RewardItem 컴포넌트가 있다고 가정 (Source B 기반)
        if (obj.TryGetComponent<RewardItem>(out var reward))
        {
            reward.SetItem(itemId, amount);
        }
    }

    // Item Reward 팝업 (다중)
    public void ShowItemReward(string title, string[] itemId, int[] amount, Action onConfirm = null)
    {
        Setup(title, PopupMode.Reward, null);
        btnCancel.gameObject.SetActive(false);
        _onConfirm = onConfirm;
        btnConfirm.interactable = true;

        // 아이템 생성
        foreach (RectTransform child in itemParent) Destroy(child.gameObject);

        for (int i = 0; i < itemId.Length; i++)
        {
            GameObject obj = Instantiate(itemPrefab, itemParent);
            if (obj.TryGetComponent<RewardItem>(out var reward))
            {
                reward.SetItem(itemId[i], amount[i]);
            }
        }
    }


    // 공통 초기화 로직
    private void Setup(string title, PopupMode mode, Action onCancel)
    {
        panel.SetActive(true);
        btnCancel.gameObject.SetActive(true);
        txtTitle.text = title;
        _currentMode = mode;
        _onCancel = onCancel;

        // UI 켜고 끄기
        noticeArea.SetActive(mode == PopupMode.Notice);
        confirmArea.SetActive(mode == PopupMode.Confirm);
        inputArea.SetActive(mode == PopupMode.Input);
        reportArea.SetActive(mode == PopupMode.Report);
        itemParent.gameObject.SetActive(mode == PopupMode.Reward);

        // 이전 콜백 초기화
        _onConfirm = null;
        _onInputConfirm = null;
        _onReportConfirm = null;
    }

    private void OnConfirm()
    {
        Close();

        // 동작 캡처
        switch (_currentMode)
        {
            case PopupMode.Notice: _onConfirm?.Invoke(); break;
            case PopupMode.Confirm: _onConfirm?.Invoke(); break;
            case PopupMode.Input: _onInputConfirm?.Invoke(inputField.text); break;
            case PopupMode.Report: _onReportConfirm?.Invoke(_reportReasons[reportDropdown.value], reportInputField.text); break;
            case PopupMode.Reward: _onConfirm?.Invoke(); break;
        }
    }

    private void OnCancel()
    {
        Close();
        _onCancel?.Invoke();
    }

    public void Close() => panel.SetActive(false);
}