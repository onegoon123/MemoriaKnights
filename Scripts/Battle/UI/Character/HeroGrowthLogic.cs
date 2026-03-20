using System;
using Unity.VisualScripting;
using UnityEngine;

public static class HeroGrowthLogic
{
    // 1. Stats Calculation
    public static (double hp, double atk, double aspd) CalculateStats(string heroId, int level)
    {
        if (string.IsNullOrEmpty(heroId) || !DataTable.Characters.ContainsKey(heroId))
            return (0, 0, 0);

        var data = DataTable.Characters[heroId];

        double hp = BalanceManager.Instance.HealthGrowth.Evaluate(level, data.hpBase, data.hpGrowth);
        double atk = BalanceManager.Instance.AttackGrowth.Evaluate(level, data.atkBase, data.atkGrowth);
        int aspdCalcLevel = Mathf.Min(level, 50); // 공격속도 최대 레벨
        double aspd = BalanceManager.Instance.AspdGrowth.Evaluate(aspdCalcLevel, data.atkspeedBase, data.atkspeedGrowth);

        return (hp, atk, aspd);
    }

    // 2. Synergy Calculation
    public static float CalculateSynergy(int promotionLevel)
    {
        return BalanceManager.Instance.GetSynergyBonus(promotionLevel + 1);
    }

    public static double LevelUpCost(int level)
    {
        return BalanceManager.Instance.GetLevelUpCost(level);
    }

    public static int PromotionCost(int promotionLevel)
    {
        return (int)BalanceManager.Instance.GetPromotionCost(promotionLevel);
    }
}