using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Utils;

public class UI_WeaponDetail : MonoBehaviour
{
    [Header("Anim")] // 애니메이션
    public Transform mainPanel;
    private Image _bgImage;

    [Header("Info")] // 정보
    public Image weaponIcon;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI statText; // "공격력 +30% ..."

    [Header("Buttons")] // 버튼
    public Button btnEquip;
    public TextMeshProUGUI btnEquipText; // "장착" 또는 "장착 해제"
    public Button btnLevelUp;
    public Button btnClose;
    public TextMeshProUGUI lvlUpResText; // 조각 개수

    private CharacterSceneController _controller;

    public void Init(CharacterSceneController controller)
    {
        _controller = controller;
        _bgImage = GetComponent<Image>();
        btnClose.onClick.AddListener(Close);
    }

    public void Open(string weaponId)
    {
        // 1. 백엔드 데이터 가져오기
        WeaponData save = null;
        if (BackendGameData.userData.weapons.ContainsKey(weaponId))
            save = BackendGameData.userData.weapons[weaponId];

        if (save == null) return;

        gameObject.SetActive(true);

        UpdateUI(weaponId);

        // 애니메이션
        mainPanel.localScale = Vector3.zero;
        Color c = _bgImage.color; c.a = 0f; _bgImage.color = c;
        _bgImage.DOFade(220f / 255f, 0.3f).SetUpdate(true);
        mainPanel.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    private void UpdateUI(string weaponId)
    {
        // 1. 백엔드 데이터 확인/가져오기 (Open에서 이미 검증했으나 갱신을 위해 다시 조회)
        WeaponData save = null;
        if (BackendGameData.userData.weapons.ContainsKey(weaponId))
            save = BackendGameData.userData.weapons[weaponId];

        if (save == null) return;

        // UI 업데이트
        Sprite iconSprite = Resources.Load<Sprite>($"Weapons/{weaponId}");
        if (iconSprite != null) weaponIcon.sprite = iconSprite;

        // 데이터 테이블에서 이름 가져오기?
        if (DataTable.Weapons.ContainsKey(weaponId))
            nameText.text = LocalizationUtils.Get(DataTable.Weapons[weaponId].name);
        else
            nameText.text = weaponId;

        var stats = WeaponUIManager.Instance.GetStats(weaponId, save.level);
        statText.text = $"{LocalizationUtils.Get("STAT_ATK")} <color=white>+{stats.atk * 100:F2}%</color>     {LocalizationUtils.Get("STAT_ASPD")} <color=white>+{stats.aspd * 100:F2}%</color>";

        // 소유자 확인
        CharacterData owner = WeaponUIManager.Instance.GetOwner(weaponId);
        bool isEquipped = (owner != null);

        btnEquipText.text = isEquipped ? LocalizationUtils.Get("BTN_UNEQUIP") : LocalizationUtils.Get("BTN_EQUIP");
        btnEquip.onClick.RemoveAllListeners();
        btnEquip.onClick.AddListener(() =>
        {
            if (isEquipped)
            {
                // 장착 해제
                owner.weapon = "None";
                Close();
                _controller.RefreshAll();
            }
            else
            {
                // 장착 모드
                Close();
                _controller.EnterWeaponEquipMode(weaponId);
                GameEvents.OnWeaponEquipped?.Invoke(weaponId);
            }
        });

        // 레벨업 버튼 (재연결 - 콜백 유지)
        btnLevelUp.onClick.RemoveAllListeners();
        btnLevelUp.onClick.AddListener(() => _controller.OpenLevelUpPopup(weaponId, () => UpdateUI(weaponId)));

        // 재화
        int req = HeroGrowthLogic.PromotionCost(save.level); // 임시 값
        string color = save.pieceAmount >= req ? "white" : "red";
        lvlUpResText.text = $"<color={color}>{save.pieceAmount}/{req}</color>"; // 조각 개수는 단순 숫자라 포맷 불필요? 아마도.

        // 애니메이션
        mainPanel.localScale = Vector3.zero;
        Color c = _bgImage.color; c.a = 0f; _bgImage.color = c;
        _bgImage.DOFade(220f / 255f, 0.3f).SetUpdate(true);
        mainPanel.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    private void Close()
    {
        _bgImage.DOFade(0f, 0.2f).SetUpdate(true);
        mainPanel.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetUpdate(true)
            .OnComplete(() => gameObject.SetActive(false));
    }
}