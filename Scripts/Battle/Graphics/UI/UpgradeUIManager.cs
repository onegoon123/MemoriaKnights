using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Extension.Number;
using Utils;

public class UpgradeUIManager : MonoBehaviour, IMenu
{
    [Header("Attack Upgrade")]
    public Button AtkUpButton;
    public TextMeshProUGUI AtkLvText;
    public TextMeshProUGUI AtkCostText;
    public TextMeshProUGUI AtkValueText;

    [Header("Defense Upgrade")]
    public Button DefUpButton;
    public TextMeshProUGUI DefLvText;
    public TextMeshProUGUI DefCostText;
    public TextMeshProUGUI DefValueText;

    [Header("HP Upgrade")]
    public Button HpUpButton;
    public TextMeshProUGUI HpLvText;
    public TextMeshProUGUI HpCostText;
    public TextMeshProUGUI HpValueText;

    [Header("ASPD Upgrade")]
    public Button AspdUpButton;
    public TextMeshProUGUI AspdLvText;
    public TextMeshProUGUI AspdCostText;
    public TextMeshProUGUI AspdValueText;

    private void Start()
    {
        BackendGameData.AddUserDataInitializedEvent(Initialize);
    }

    private void Initialize()
    {
        // 1. 이벤트 구독
        BackendGameData.userData.OnGoldChange += UpdateGoldUI;

        if (GlobalStatManager.Instance != null)
            GlobalStatManager.Instance.OnUpgradeStats += RefreshUpgradeUI;

        // 2. 버튼 리스너
        AtkUpButton.onClick.AddListener(TryUpgradeAttack);
        DefUpButton.onClick.AddListener(TryUpgradeDefense);
        HpUpButton.onClick.AddListener(TryUpgradeHp);
        AspdUpButton.onClick.AddListener(TryUpgradeAspd);

        // 3. 초기화
        RefreshUpgradeUI();
        UpdateGoldUI(BackendGameData.userData.gold);
    }

    private void UpdateGoldUI(double gold)
    {
        CheckButtonInteractable();
    }

    // --- 업그레이드 로직 ---
    private long GetAtkCost() => BalanceManager.Instance.GetGlobalAtkCost(GlobalStatManager.Instance.AttackLevel);
    private long GetDefCost() => BalanceManager.Instance.GetGlobalDefCost(GlobalStatManager.Instance.DefenseLevel);
    private long GetHpCost() => BalanceManager.Instance.GetGlobalHpCost(GlobalStatManager.Instance.HpLevel);

    // ASPD 비용: 만렙이면 비용 0 처리 (표시용)
    private long GetAspdCost()
    {
        if (GlobalStatManager.Instance.AspdLevel >= GlobalStatManager.MaxAspdLevel) return 0;
        return BalanceManager.Instance.GetGlobalAspdCost(GlobalStatManager.Instance.AspdLevel);
    }

    private void TryUpgradeAttack()
    {
        long cost = GetAtkCost();
        if (StageController.Instance.TrySpendGold(cost))
        {
            GlobalStatManager.Instance.UpgradeAttack();
            GameEvents.OnStatUpgraded?.Invoke();
        }
    }

    private void TryUpgradeDefense()
    {
        long cost = GetDefCost();
        if (StageController.Instance.TrySpendGold(cost))
        {
            GameEvents.OnStatUpgraded?.Invoke();
            GlobalStatManager.Instance.UpgradeDefense();
        }
    }

    private void TryUpgradeHp()
    {
        if (StageController.Instance.TrySpendGold(GetHpCost()))
        {
            GameEvents.OnStatUpgraded?.Invoke();
            GlobalStatManager.Instance.UpgradeHp();
        }
    }

    private void TryUpgradeAspd()
    {
        // 이미 만렙이면 리턴
        if (GlobalStatManager.Instance.AspdLevel >= GlobalStatManager.MaxAspdLevel) return;

        if (StageController.Instance.TrySpendGold(GetAspdCost()))
        {
            GameEvents.OnStatUpgraded?.Invoke();
            GlobalStatManager.Instance.UpgradeAspd();
        }
    }

    private void RefreshUpgradeUI()
    {
        var mgr = GlobalStatManager.Instance;

        // Attack
        AtkLvText.text = $"Lv.{mgr.AttackLevel}";
        AtkCostText.text = $"{(Number)GetAtkCost()}";
        AtkValueText.text = $"+{mgr.GetTotalAttackBonus():F0}";

        // Defense
        DefLvText.text = $"Lv.{mgr.DefenseLevel}";
        DefCostText.text = $"{(Number)GetDefCost()}";
        DefValueText.text = $"+{mgr.GetTotalDefenseBonus():F0}";

        // HP
        HpLvText.text = $"Lv.{mgr.HpLevel}";
        HpCostText.text = $"{(Number)GetHpCost()}";
        HpValueText.text = $"+{mgr.GetTotalHpBonus():F0}";

        // ASPD
        if (mgr.AspdLevel >= GlobalStatManager.MaxAspdLevel)
        {
            AspdLvText.text = LocalizationUtils.Get("LABEL_LV_MAX_RED");
            AspdCostText.text = LocalizationUtils.Get("LABEL_DASH");
            AspdValueText.text = $"+{mgr.GetTotalAspdBonus():F2}";
        }
        else
        {
            AspdLvText.text = $"Lv.{mgr.AspdLevel}";
            AspdCostText.text = $"{(Number)GetAspdCost()}";
            AspdValueText.text = $"+{mgr.GetTotalAspdBonus():F2}";
        }

        CheckButtonInteractable();
    }

    private void CheckButtonInteractable()
    {
        double currentGold = BackendGameData.userData.gold;
        var mgr = GlobalStatManager.Instance;

        AtkUpButton.interactable = currentGold >= GetAtkCost();
        DefUpButton.interactable = currentGold >= GetDefCost();
        HpUpButton.interactable = currentGold >= GetHpCost();

        // ASPD: 만렙이면 비활성화, 아니면 골드 체크
        if (mgr.AspdLevel >= GlobalStatManager.MaxAspdLevel)
            AspdUpButton.interactable = false;
        else
            AspdUpButton.interactable = currentGold >= GetAspdCost();
    }

    // IMenu 인터페이스 구현
    public void OnMenuOpen()
    {
        RefreshUpgradeUI();
    }

    public void OnMenuClose()
    {
        // 스탯 변경사항이 있으면 저장
        if (GlobalStatManager.Instance != null)
        {
            GlobalStatManager.Instance.SaveIfDirty();
        }
    }
}