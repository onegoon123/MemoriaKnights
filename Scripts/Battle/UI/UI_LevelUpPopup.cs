using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Extension.Number;
using Utils;

public class UI_LevelUpPopup : MonoBehaviour
{
    [Header("Animation Targets")]
    public Transform mainPanel;
    private Image _bgImage;

    [Header("UI Refs")]
    public TextMeshProUGUI titleText; // "레벨업" or "승급"

    // 현재 상태
    public TextMeshProUGUI currentLvTitle;
    public TextMeshProUGUI currentStatText;

    // 다음 상태
    public TextMeshProUGUI nextLvTitle;
    public TextMeshProUGUI nextStatText;

    public TextMeshProUGUI confirmText;
    public Button btnCancel;
    public Button btnConfirm;
    public Button btnBack;

    private CharacterSceneController _controller;
    private System.Action _onCloseCallback;

    public void Init(CharacterSceneController controller)
    {
        _controller = controller;
        _bgImage = GetComponent<Image>();
        btnCancel.onClick.AddListener(Close);
        btnBack.onClick.AddListener(Close);
    }

    // 캐릭터 레벨업 팝업 열기
    public void Open(string heroId, bool isLevelUp, System.Action onClose = null)
    {
        _onCloseCallback = onClose;
        // 1. 백엔드 데이터 가져오기
        CharacterData save = null;
        if (BackendGameData.userData.characters.ContainsKey(heroId))
            save = BackendGameData.userData.characters[heroId];

        if (save == null) return;

        gameObject.SetActive(true);

        // 애니메이션 초기화
        mainPanel.localScale = Vector3.zero;
        Color c = _bgImage.color;
        c.a = 0f;
        _bgImage.color = c;

        _bgImage.DOFade(220f / 255f, 0.3f).SetUpdate(true);
        mainPanel.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);

        // 팝업 UI 업데이트
        UpdatePopupUI(heroId, save, isLevelUp);
    }

    // 무기 레벨업 팝업 열기
    public void Open(string weaponId, System.Action onClose = null)
    {
        _onCloseCallback = onClose;
        // 1. 백엔드 데이터 가져오기
        WeaponData save = null;
        if (BackendGameData.userData.weapons.ContainsKey(weaponId))
            save = BackendGameData.userData.weapons[weaponId];

        if (save == null) return;

        gameObject.SetActive(true);

        // 애니메이션 초기화
        mainPanel.localScale = Vector3.zero;
        Color c = _bgImage.color; c.a = 0f; _bgImage.color = c;
        _bgImage.DOFade(220f / 255f, 0.3f).SetUpdate(true);
        mainPanel.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);

        UpdateWeaponPopupUI(weaponId, save);
    }

    // 팝업 UI 업데이트 (열기 또는 버튼 클릭 시 호출)
    private void UpdatePopupUI(string heroId, CharacterData save, bool isLevelUp)
    {
        if (isLevelUp)
        {
            // [레벨업 모드]
            titleText.text = LocalizationUtils.Get("TITLE_LEVELUP");

            // 현재 스탯
            var curr = HeroGrowthLogic.CalculateStats(heroId, save.level);
            currentLvTitle.text = $"{LocalizationUtils.Get("LABEL_STATS")} <color=white>LV {save.level}</color>";
            currentStatText.text = FormatStatString(curr);

            // 다음 스탯
            var next = HeroGrowthLogic.CalculateStats(heroId, save.level + 1);
            nextLvTitle.text = $"{LocalizationUtils.Get("LABEL_STATS")} <color=white>LV {save.level + 1}</color>";
            nextStatText.text = FormatStatString(next);

            // 비용 및 버튼
            double cost = HeroGrowthLogic.LevelUpCost(save.level);
            string color = BackendGameData.userData.gold >= cost ? "green" : "red";
            // "골드 <color={0}>x{1}</color>을 소모하여\n레벨업을 진행하시겠습니까?"
            confirmText.text = LocalizationUtils.Get("MSG_CONFIRM_LEVELUP_GOLD", color, (Number)cost);
            SetupConfirmButton(heroId, true);
        }
        else
        {
            // [승급]
            titleText.text = LocalizationUtils.Get("TITLE_PROMOTION");

            // 현재 시너지
            float currSyn = HeroGrowthLogic.CalculateSynergy(save.promotionLevel);
            currentLvTitle.text = $"{LocalizationUtils.Get("LABEL_PARTY_BUFF")} <color=white>LV {save.promotionLevel}</color>";
            currentStatText.text = FormatSynergyString(heroId, currSyn);

            // 다음 시너지 (승급 레벨 + 1)
            float nextSyn = HeroGrowthLogic.CalculateSynergy(save.promotionLevel + 1);
            nextLvTitle.text = $"{LocalizationUtils.Get("LABEL_PARTY_BUFF")} <color=white>LV {save.promotionLevel + 1}</color>";
            nextStatText.text = FormatSynergyString(heroId, nextSyn);

            // 비용 및 버튼 (승급 재료 필요)
            int cost = HeroGrowthLogic.PromotionCost(save.promotionLevel);
            string color = save.pieceAmount >= cost ? "green" : "red";
            // "조각 <color={0}>{1}개</color>(현재:{2})를 소모하여\n승급을 진행하시겠습니까?"
            confirmText.text = LocalizationUtils.Get("MSG_CONFIRM_PROMOTION_PIECE", color, cost, save.pieceAmount);

            SetupConfirmButton(heroId, false);
        }
    }

    private void UpdateWeaponPopupUI(string weaponId, WeaponData save)
    {
        titleText.text = LocalizationUtils.Get("TITLE_WEAPON_ENHANCE");

        // 현재 효과
        var curr = WeaponUIManager.Instance.GetStats(weaponId, save.level);
        currentLvTitle.text = $"{LocalizationUtils.Get("LABEL_EQUIP_EFFECT")} <color=white>LV {save.level}</color>";
        currentStatText.text = FormatWeaponStat(curr);

        // 다음 스탯
        var next = WeaponUIManager.Instance.GetStats(weaponId, save.level + 1);
        nextLvTitle.text = $"{LocalizationUtils.Get("LABEL_EQUIP_EFFECT")} <color=white>LV {save.level + 1}</color>";
        nextStatText.text = FormatWeaponStat(next);

        // 비용 확인
        int req = HeroGrowthLogic.PromotionCost(save.level);
        string color = save.pieceAmount >= req ? "white" : "red";
        // "조각 <color={0}>{1}개</color>(현재:{2})를 소모하여\n강화를 진행하시겠습니까?"
        confirmText.text = LocalizationUtils.Get("MSG_CONFIRM_ENHANCE_PIECE", color, req, save.pieceAmount);

        btnConfirm.onClick.RemoveAllListeners();
        btnConfirm.onClick.AddListener(() =>
        {
            WeaponUIManager.Instance.TryLevelUp(weaponId);
            UpdateWeaponPopupUI(weaponId, save); // 갱신
            _controller.RefreshAll();
        });
    }

    private string FormatWeaponStat((float atk, float aspd) s)
    {
        return $"{LocalizationUtils.Get("STAT_ATK")} <color=white>+{s.atk * 100:F2}</color>     {LocalizationUtils.Get("STAT_ASPD")} <color=white>+{s.aspd * 100:F2}%</color>";
    }

    private void SetupConfirmButton(string heroId, bool isLevelUp)
    {
        btnConfirm.onClick.RemoveAllListeners();
        btnConfirm.onClick.AddListener(() =>
        {
            if (isLevelUp)
                CharacterUIManager.Instance.TryLevelUp(heroId);
            else
                CharacterUIManager.Instance.TryPromote(heroId);

            // 데이터 새로고침 (저장 후)
            // HeroSaveData newSave = CharacterUIManager.Instance.GetSaveData(heroId);
            CharacterData newSave = BackendGameData.userData.characters[heroId];
            UpdatePopupUI(heroId, newSave, isLevelUp);

            // 뒤에 있는 UI 새로고침
            _controller.RefreshAll();
        });
    } // 확인 버튼 설정 끝

    // 스탯 텍스트 포맷 (캐릭터용)
    private string FormatStatString((double hp, double atk, double aspd) s)
    {
        return $"{LocalizationUtils.Get("STAT_HP")} <color=white>{s.hp:F0}</color>     {LocalizationUtils.Get("STAT_ATK")} <color=white>{s.atk:F0}</color>     {LocalizationUtils.Get("STAT_ASPD")} <color=white>{s.aspd:F2}</color>";
    }

    // 시너지 텍스트 포맷 (승급용)
    private string FormatSynergyString(string heroId, float value)
    {
        string statName = LocalizationUtils.Get("LABEL_STATS");
        switch (DataTable.Characters[heroId].partyBuffType)
        {
            case "hp":
                statName = LocalizationUtils.Get("STAT_HP");
                break;
            case "atk":
                statName = LocalizationUtils.Get("STAT_ATK");
                break;
            case "atkspeed":
                statName = LocalizationUtils.Get("STAT_ASPD");
                break;
        }
        // Logic to fetch buff name from Chart using heroId
        return $"{statName}: <color=white>+{value:F1}%</color>";
    }

    public void Close()
    {
        _onCloseCallback?.Invoke();
        _onCloseCallback = null;

        _bgImage.DOFade(0f, 0.2f).SetUpdate(true);
        mainPanel.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetUpdate(true)
            .OnComplete(() => gameObject.SetActive(false));
    }
}