using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BackEnd;
using System.Collections.Generic;
using Utils;

public class ProfileEditUI : MonoBehaviour
{
    [Header("UI Refs")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_InputField inputInfo;
    [SerializeField] private Button btnChangeNickname;
    [SerializeField] private Button btnClose;

    [Header("Profile Icon List")]
    [SerializeField] private Transform contentTransform;
    [SerializeField] private GameObject iconSlotPrefab;
    [SerializeField] private Button btnConfirmChange;

    private string _orgInfo, _orgIconId, _selectedIconId;
    private List<ProfileIconSlot> _iconSlots = new();
    private const int NICKNAME_CHANGE_COST = 5000;

    public static System.Action OnProfileUpdated;

    private void Awake()
    {
        btnClose.onClick.AddListener(OnClickClose);
        btnChangeNickname.onClick.AddListener(OnClickChangeNickname);
        btnConfirmChange.onClick.AddListener(OnClickConfirmProfileChange);
    }

    public void Open()
    {
        popupRoot.SetActive(true);
        InitData();
        GenerateIconList();
    }

    private void Close() => popupRoot.SetActive(false);

    private void InitData()
    {
        if (BackendGameData.userData == null) return;

        inputInfo.text = BackendGameData.userData.info;
        _selectedIconId = string.IsNullOrEmpty(BackendGameData.userData.profileIcon) ? "Default" : BackendGameData.userData.profileIcon;

        _orgInfo = inputInfo.text;
        _orgIconId = _selectedIconId;
    }

    private bool IsChanged() => inputInfo.text != _orgInfo || _selectedIconId != _orgIconId;

    private void OnClickClose()
    {
        if (IsChanged())
        {
            CommonPopupUI.Instance.ShowNotice(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_SAVE_CONFIRM"),
                SaveProfileDataAndClose, Close);
        }
        else Close();
    }

    private void GenerateIconList()
    {
        foreach (Transform child in contentTransform) Destroy(child.gameObject);
        _iconSlots.Clear();

        if (DataTable.Characters != null)
        {
            foreach (var kvp in DataTable.Characters)
            {
                bool isOwned = BackendGameData.userData.characters.ContainsKey(kvp.Key);
                CreateSlot(kvp.Key, isOwned);
            }
        }
    }

    private void CreateSlot(string iconId, bool isUnlocked)
    {
        var slot = Instantiate(iconSlotPrefab, contentTransform).GetComponent<ProfileIconSlot>();
        slot.Setup(iconId, isUnlocked, _selectedIconId == iconId, OnSlotClick);
        _iconSlots.Add(slot);
    }

    private void OnSlotClick(string iconId)
    {
        _selectedIconId = iconId;
        foreach (var slot in _iconSlots) slot.SetSelected(slot.IconId == _selectedIconId);
    }

    private void OnClickConfirmProfileChange()
    {
        if (IsChanged()) SaveProfileDataAndClose();
        else Close();
    }

    private void SaveProfileDataAndClose()
    {
        BackendGameData.userData.info = inputInfo.text;
        BackendGameData.userData.profileIcon = _selectedIconId;

        // USER_DATA (Private) 저장
        BackendGameData.Instance.UpdateUserData((success, msg) =>
        {
            if (success)
            {
                OnProfileUpdated?.Invoke();
                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_PROFILE_SAVED"), Close);
            }
            else
            {
                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_ERROR"), $"{LocalizationUtils.Get("MSG_SAVE_FAIL")}: {msg}", null);
            }
        });
    }

    private void OnClickChangeNickname()
    {
        double currentDiamond = BackendGameData.userData.diamond;
        string content = string.Format(LocalizationUtils.Get("MSG_NICKNAME_CHANGE_COST"), Backend.UserNickName, NICKNAME_CHANGE_COST, currentDiamond);

        CommonPopupUI.Instance.ShowNotice(LocalizationUtils.Get("TITLE_NICKNAME_CHANGE"), content, () =>
        {
            if (currentDiamond < NICKNAME_CHANGE_COST)
            {
                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_NOT_ENOUGH_DIAMOND"), null);
                return;
            }
            CommonPopupUI.Instance.ShowInput(LocalizationUtils.Get("TITLE_NICKNAME_CHANGE"), LocalizationUtils.Get("MSG_INPUT_NEW_NICKNAME"), "", RequestNicknameChange);
        }, null);
    }

    private void RequestNicknameChange(string newNickname)
    {
        Backend.BMember.UpdateNickname(newNickname, callback =>
        {
            if (callback.IsSuccess())
            {
                BackendGameData.userData.diamond -= NICKNAME_CHANGE_COST;
                BackendGameData.Instance.UpdateUserData();
                OnProfileUpdated?.Invoke();

                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_SUCCESS"), LocalizationUtils.Get("MSG_NICKNAME_CHANGED"), Close);
            }
            else
            {
                string error = callback.GetStatusCode() == "409" ? LocalizationUtils.Get("MSG_NICKNAME_DUPLICATE") : callback.GetMessage();
                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_FAIL"), error, null);
            }
        });
    }
}