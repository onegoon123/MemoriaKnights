using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Utils;

public class CharacterUIManager : MonoBehaviour, IMenu
{
    public static CharacterUIManager Instance;

    private void Awake()
    {
        Instance = this;
    }

    public CharacterData GetSaveData(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (BackendGameData.userData.characters.ContainsKey(name))
            return BackendGameData.userData.characters[name];
        return null;
    }

    // --- 성장 로직 (레벨업/승급) ---

    // 레벨업 실행
    public void TryLevelUp(string name)
    {
        var save = GetSaveData(name);
        if (save == null) return;

        double cost = HeroGrowthLogic.LevelUpCost(save.level); // 공식
        if (BackendGameData.userData.gold >= cost)
        {
            BackendGameData.userData.gold -= cost;
            save.level++;
            BattleManager.Instance.StatsUpdate(name);

            // Chat Event Log (MergeKey 사용)
            ChatState.AddEventLog($"Level Up! {name} is now Lv.{save.level}", 3, $"LevelUp_{name}");
            GameEvents.OnCharacterLevelUp?.Invoke();

        }
        else
        {
            BattleUIManager.Instance.ShowResourceShortagePopup(LocalizationUtils.Get("TITLE_NOTICE"), "Gold", () =>
            {
                UI_CharacterDetail.Instance.Close();
                CharacterSceneController.Instance.levelUpPopup.Close();
            });
        }
    }

    // 승급 실행
    public void TryPromote(string name)
    {
        var save = GetSaveData(name);
        if (save == null) return;

        // 조각 개수 체크
        int cost = HeroGrowthLogic.PromotionCost(save.promotionLevel); // 공식
        if (save.pieceAmount >= cost)
        {
            save.pieceAmount -= cost;
            save.promotionLevel++;
            BattleManager.Instance.StatsUpdate(name);

            // Chat Event Log
            ChatState.AddEventLog($"Promotion! {name} is now Tier {save.promotionLevel}", 2, $"Promotion_{name}");

        }
    }

    // --- 편성(Formation) 관리 메서드 ---
    public void EquipHero(int slotIndex, string heroName)
    {
        if (slotIndex < 0 || slotIndex >= BackendGameData.userData.formation.Count) return;

        // 1. 중복 장착 방지: 이미 다른 슬롯에 있다면 그곳을 비움
        for (int i = 0; i < BackendGameData.userData.formation.Count; i++)
        {
            if (BackendGameData.userData.formation[i] == heroName)
            {
                BackendGameData.userData.formation[i] = "None";
            }
        }

        // 2. 해당 슬롯에 장착
        BackendGameData.userData.formation[slotIndex] = heroName;
        GameEvents.OnCharacterAssigned?.Invoke(slotIndex);
    }

    public void UnequipHero(string heroName)
    {
        for (int i = 0; i < BackendGameData.userData.formation.Count; i++)
        {
            if (BackendGameData.userData.formation[i] == heroName)
                BackendGameData.userData.formation[i] = "None";
        }
    }

    // 특정 영웅이 현재 편성되어 있는지 확인
    public bool IsEquipped(string heroName)
    {
        return BackendGameData.userData.formation.Contains(heroName);
    }

    public void OnMenuOpen()
    {
        CharacterSceneController.Instance.RefreshList();
    }

    public void OnMenuClose()
    {
    }
}