using System;
using UnityEngine;

public class GlobalStatManager : MonoBehaviour
{
    public static GlobalStatManager Instance;

    // 현재 강화 레벨 (BackendGameData 연동)
    public int AttackLevel { get => GetLevel("Atk"); set => SetLevel("Atk", value); }
    public int DefenseLevel { get => GetLevel("Def"); set => SetLevel("Def", value); }
    public int HpLevel { get => GetLevel("Hp"); set => SetLevel("Hp", value); }
    public int AspdLevel { get => GetLevel("Aspd"); set => SetLevel("Aspd", value); }

    // 최적화: Dirty Flag 패턴
    private bool isDirty = false;

    private int GetLevel(string key)
    {
        if (BackendGameData.userData == null) return 1;
        if (!BackendGameData.userData.upgradeStatLevels.ContainsKey(key))
        {
            BackendGameData.userData.upgradeStatLevels.Add(key, 1);
        }
        return BackendGameData.userData.upgradeStatLevels[key];
    }

    private void SetLevel(string key, int value)
    {
        if (BackendGameData.userData == null) return;
        if (!BackendGameData.userData.upgradeStatLevels.ContainsKey(key))
        {
            BackendGameData.userData.upgradeStatLevels.Add(key, value);
        }
        else
        {
            BackendGameData.userData.upgradeStatLevels[key] = value;
        }
    }

    // 최대 레벨 상수 (공격속도)
    public const int MaxAspdLevel = 10;

    // 이벤트: 스탯이 변경되면 UI나 캐릭터들이 구독해서 반응함
    public event Action OnUpgradeStats;

    private void Awake()
    {
        Instance = this;
    }

    // 보너스 계산
    public float GetTotalAttackBonus() => BalanceManager.Instance.GetGlobalAtkBonus(AttackLevel);
    public float GetTotalDefenseBonus() => BalanceManager.Instance.GetGlobalDefBonus(DefenseLevel);
    public float GetTotalHpBonus() => BalanceManager.Instance.GetGlobalHpBonus(HpLevel);
    public float GetTotalAspdBonus() => BalanceManager.Instance.GetGlobalAspdBonus(AspdLevel);

    public void UpgradeAttack()
    {
        AttackLevel++;
        OnUpgradeStats?.Invoke();
        isDirty = true;  // 저장은 나중에
    }

    public void UpgradeDefense()
    {
        DefenseLevel++;
        OnUpgradeStats?.Invoke();
        isDirty = true;  // 저장은 나중에
    }

    public void UpgradeHp()
    {
        HpLevel++;
        OnUpgradeStats?.Invoke();
        isDirty = true;  // 저장은 나중에
    }

    public void UpgradeAspd()
    {
        if (AspdLevel >= MaxAspdLevel) return;

        AspdLevel++;
        OnUpgradeStats?.Invoke();
        isDirty = true;  // 저장은 나중에
    }

    /// <summary>
    /// 변경사항이 있으면 Backend에 저장합니다. UI 닫을 때 호출하세요.
    /// </summary>
    public void SaveIfDirty()
    {
        if (isDirty)
        {
            Debug.Log("[GlobalStatManager] 스탯 변경사항 저장 중...");
            // BackendGameData.Instance.UpdateUserData(); // [Optimizing] AutoSave로 이관
            isDirty = false;
        }
    }
}