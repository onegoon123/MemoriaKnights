using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using BackEnd; // Added for completeness if needed, though mostly using strings/BackendGameData global

[System.Serializable]
public class WeaponSaveData
{
    public string weaponName;
    public int level = 1;
    public int fragmentCount = 0;

    // 승급/레벨업 요구량: 2^level (2, 4, 8, 16...)
    public int fragmentReq => (int)Mathf.Pow(2, level);
}

public class WeaponUIManager : MonoBehaviour, IMenu
{
    public static WeaponUIManager Instance;

    public GridLayoutGroup grid;
    public ContentSizeFitter sizeFitter;

    private bool _isDirty = false;

    private void Awake()
    {
        Instance = this;
    }

    public WeaponData GetSaveData(string name) // Changed return type to BackendData
    {
        if (BackendGameData.userData.weapons.ContainsKey(name))
            return BackendGameData.userData.weapons[name];
        return null;
    }

    //     ( + 5% )
    // : Base * (1 + (Lv-1) * 0.05)
    public (float atk, float aspd) GetStats(string weaponId, int level) // Changed signature
    {
        if (!DataTable.Weapons.ContainsKey(weaponId)) return (0, 0);

        var data = DataTable.Weapons[weaponId];

        // 1. 무기 공격력: 차트의 atkBase, atkGrowth 사용
        float finalAtk = (float)BalanceManager.Instance.WeaponAtkGrowth.Evaluate(level, data.atkBase, data.atkGrowth);

        // 2. 무기 공속: 최대 레벨(10) 제한 적용
        int aspdCalcLevel = Mathf.Min(level, 10);
        float finalAspd = (float)BalanceManager.Instance.WeaponAspdGrowth.Evaluate(aspdCalcLevel, data.atkspeedBase, data.atkspeedGrowth);

        return (finalAtk, finalAspd);
    }

    //     ã
    public CharacterData GetOwner(string weaponName) // Changed return type
    {
        // Iterate Backend characters
        foreach (var charKey in BackendGameData.userData.characters.Keys)
        {
            var charData = BackendGameData.userData.characters[charKey];
            if (charData.weapon == weaponName)
                return charData;
        }
        return null;
    }

    public void TryLevelUp(string weaponName)
    {
        var save = GetSaveData(weaponName);
        int req = HeroGrowthLogic.PromotionCost(save.level);
        if (save != null && save.pieceAmount >= req)
        {
            save.pieceAmount -= req;
            save.level++;
            save.pieceAmount -= req;
            save.level++;

            // 배칭: Dirty Flag 설정
            _isDirty = true;
            //BackendGameData.Instance.UpdateWeapons(); // [Optimizing] AutoSave로 이관

            // Chat Event Log
            ChatState.AddEventLog($"Weapon [{weaponName}] Enhanced! (Lv.{save.level})", 3, $"WeaponLevelUp_{weaponName}");
        }
    }

    public void OnMenuOpen()
    {
        if (CharacterSceneController.Instance.RefreshWeaponList() || grid.enabled)
        {
            grid.enabled = true;
            sizeFitter.enabled = true;
            StartCoroutine(DisableGridAfterFrame());
        }

    }

    private IEnumerator DisableGridAfterFrame()
    {
        yield return null; // 1프레임 대기 (레이아웃 계산)
        grid.enabled = false;
        sizeFitter.enabled = false;
    }

    public void OnMenuClose()
    {
        if (_isDirty)
        {
            // BackendGameData.Instance.UpdateWeapons(); // [Optimizing] AutoSave로 이관
            _isDirty = false;
        }
    }
}