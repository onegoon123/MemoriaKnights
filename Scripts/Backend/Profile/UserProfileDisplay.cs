using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BackEnd;

public class UserProfileDisplay : MonoBehaviour
{
    [Header("UI Refs")]
    [SerializeField] private Image profileIcon;
    [SerializeField] private TextMeshProUGUI nicknameText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private Image expFillImage;
    [SerializeField] private Button profileButton;

    [Header("Settings")]
    [SerializeField] private ProfileEditUI profileEditPopup;

    private void Start()
    {
        if (BackendGameData.userData != null) RefreshUI();

        BackendGameData.AddUserDataInitializedEvent(RefreshUI);
        ProfileEditUI.OnProfileUpdated += RefreshUI;

        profileButton.onClick.AddListener(() => profileEditPopup?.Open());
    }

    public void RefreshUI()
    {
        var data = BackendGameData.userData;
        if (data == null) return;

        nicknameText.text = Backend.UserNickName;
        levelText.text = $"Lv.{data.level}";

        double maxExp = data.level * 1000; // TODO: 임시 레벨업 공식
        double currentExp = data.exp;

        if (expFillImage != null)
            expFillImage.fillAmount = (maxExp > 0) ? (float)(currentExp / maxExp) : 0f;

        UpdateProfileIcon(data.profileIcon);
    }

    private void UpdateProfileIcon(string iconId)
    {
        string path = (string.IsNullOrEmpty(iconId) || iconId == "None" || iconId == "Default")
            ? "Icon/DefaultProfile" : $"Icon/{iconId}";

        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite != null) profileIcon.sprite = sprite;
    }
}