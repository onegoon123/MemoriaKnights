using System;
using System.Collections.Generic;
using UnityEngine;

public class BalanceManager : MonoBehaviour
{
    public static BalanceManager Instance;

    // 생성된 GrowthDef 캐싱 (Key: 차트의 Key)
    private Dictionary<string, GrowthDef> _defCache = new Dictionary<string, GrowthDef>();

    private void Awake() => Instance = this;

    // 캐싱된 GrowthDef 가져오기 (없으면 생성)
    public GrowthDef GetDef(string key)
    {
        if (_defCache.TryGetValue(key, out var def))
            return def;

        if (DataTable.Balances.TryGetValue(key, out var chartData))
        {
            def = new GrowthDef(chartData);
            _defCache[key] = def;
            return def;
        }

        Debug.LogWarning($"[BalanceManager] 키가 존재하지 않음: {key}");
        // 누락 시 기본 선형 로직 반환하여 에러 방지
        return new GrowthDef(new BalanceChartData { growthType = "Linear", factor = 1 });
    }

    // === 1. 경제 ===
    public double GetGoldReward(int level) => GetDef("GoldPerKill").Evaluate(level);
    public double GetStageClearGold(int level) => GetDef("GoldPerStageClear").Evaluate(level);

    // === 2. 플레이어 ===
    public long GetLevelUpCost(int level) => (long)GetDef("LevelUpCost").Evaluate(level);
    public GrowthDef AttackGrowth => GetDef("AttackStat");
    public GrowthDef HealthGrowth => GetDef("HealthStat");
    public GrowthDef AspdGrowth => GetDef("AspdStat");

    // === 3. 적 ===
    public double GetEnemyHp(int level) => GetDef("EnemyHealth").Evaluate(level);
    public double GetEnemyAtk(int level) => GetDef("EnemyAttack").Evaluate(level);

    // === 4. 승급 ===
    public long GetPromotionCost(int level) => (long)GetDef("PromotionCost").Evaluate(level);
    public float GetSynergyBonus(int level) => (float)GetDef("SynergyBonus").Evaluate(level);

    // === 5. 무기 스탯 ===
    public GrowthDef WeaponAtkGrowth => GetDef("WeaponAtk");
    public GrowthDef WeaponAspdGrowth => GetDef("WeaponAspd");

    // === 6. 글로벌 강화 ===
    public float GetGlobalAtkBonus(int level) => (float)GetDef("GlobalAttackGrowth").Evaluate(level);
    public long GetGlobalAtkCost(int level) => (long)GetDef("GlobalAttackCost").Evaluate(level);
    public float GetGlobalDefBonus(int level) => (float)GetDef("GlobalDefenseGrowth").Evaluate(level);
    public long GetGlobalDefCost(int level) => (long)GetDef("GlobalDefenseCost").Evaluate(level);
    public float GetGlobalHpBonus(int level) => (float)GetDef("GlobalHpGrowth").Evaluate(level);
    public long GetGlobalHpCost(int level) => (long)GetDef("GlobalHpCost").Evaluate(level);
    public float GetGlobalAspdBonus(int level) => (float)GetDef("GlobalAspdGrowth").Evaluate(level);
    public long GetGlobalAspdCost(int level) => (long)GetDef("GlobalAspdCost").Evaluate(level);

    // === 7. 방치 ===
    public double GetIdleGoldPerMin(int stage) => GetDef("IdleGoldPerMinute").Evaluate(stage);
    public double GetIdleExpPerMin(int stage) => GetDef("IdleExpPerMinute").Evaluate(stage);

    // === 초보자 난이도 보정 (1~100 스테이지) ===

    public double GetBalancedStat(string key, int statLevel, int currentStage, double customBase)
    {
        // 1. 차트 스탯 계산은 'statLevel (난이도)'을 따름 (점점 강해져야 하므로)
        GrowthDef def = GetDef(key);
        double originalValue = def.Evaluate(statLevel, customBase);

        // 2. 초보자 보정 기준은 'currentStage (스테이지)'를 따름
        const int NormalStage = 100; // 100스테이지부터 리부트 정상화

        if (currentStage < NormalStage)
        {
            // 1스테이지(1/100) ~ 비율 계산
            double ratio = (double)Math.Max(1, currentStage) / NormalStage;

            // 곡선 적용 (낮은 스테이지일수록 값을 더 많이 깎음)
            double dampenedValue = originalValue * Math.Pow(ratio, 1.5);

            return Math.Max(1, dampenedValue); 
        }

        return originalValue;
    }
}