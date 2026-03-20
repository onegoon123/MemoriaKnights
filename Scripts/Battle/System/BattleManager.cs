using System.Collections.Generic;
using UnityEngine;
using System;

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance;

    // 영웅 & 적 리스트 (이건 BattleManager의 핵심 역할)
    public List<Hero> ActiveHeroes = new List<Hero>(); // 살아있는 모든 영웅들
    public List<Hero> DeployedHeroes = new List<Hero>(); // 배치된 모든 영웅들

    public List<Enemy> ActiveEnemies = new List<Enemy>();

    // --- [파티 시너지 합산 값 (퍼센트)] ---
    // TODO: 이걸 BattleManager에 관리하는 게 맞나 고민중
    // 예: 20.0f 면 20% 증가
    public float SynergyAttackBonus { get; private set; }
    public float SynergyHpBonus { get; private set; }
    public float SynergyDefBonus { get; private set; }
    public float SynergyAspdBonus { get; private set; }

    // 시너지가 변경되었을 때 알릴 이벤트
    public event Action OnSynergyChanged;

    private void Awake() => Instance = this;

    private void Start()
    {
        SoundManager.Instance.PlayBGM("Game");
    }

    // 영웅 등록 (생성 시 호출)
    public void RegisterHero(Hero hero)
    {
        if (!DeployedHeroes.Contains(hero)) DeployedHeroes.Add(hero);
        if (!ActiveHeroes.Contains(hero)) ActiveHeroes.Add(hero);
    }

    // 영웅 사망 처리 (전투 리스트에서만 제거)
    public void OnHeroDead(Hero hero)
    {
        if (ActiveHeroes.Contains(hero)) ActiveHeroes.Remove(hero);
        RecalculatePartySynergy(); // 시너지 재계산
    }

    // 영웅 부활 처리 (전투 리스트에 복귀)
    public void OnHeroRevive(Hero hero)
    {
        if (!ActiveHeroes.Contains(hero)) ActiveHeroes.Add(hero);
        RecalculatePartySynergy();
    }

    // 가장 가까운 영웅 찾기 (적 AI용)
    public BaseCharacter GetClosestHero(Vector3 position)
    {
        // 기존 코드 그대로 ActiveHeroes 사용
        if (ActiveHeroes.Count == 0) return null;

        BaseCharacter closest = null;
        float minSqrDist = float.MaxValue;

        for (int i = 0; i < ActiveHeroes.Count; i++)
        {
            var hero = ActiveHeroes[i];
            if (hero == null) continue; // IsDead 체크 불필요 (이미 리스트에서 빠졌으므로)

            float sqrDist = (hero.transform.position - position).sqrMagnitude;
            if (sqrDist < minSqrDist)
            {
                minSqrDist = sqrDist;
                closest = hero;
            }
        }
        return closest;
    }

    // 가장 가까운 적 찾기 (아군 AI용)
    public BaseCharacter GetClosestEnemy(Vector3 position)
    {
        BaseCharacter closest = null;
        float minDistSqr = float.MaxValue;

        // for문이 foreach보다 미세하게 빠르고 메모리를 덜 먹음
        for (int i = 0; i < ActiveEnemies.Count; i++)
        {
            var enemy = ActiveEnemies[i];
            if (enemy == null || enemy.IsDead) continue;

            float distSqr = (enemy.transform.position - position).sqrMagnitude;
            if (distSqr < minDistSqr)
            {
                minDistSqr = distSqr;
                closest = enemy;
            }
        }
        return closest;
    }

    // 영웅이 추가되거나 제거될    // Recalculate Synergy
    public void RecalculatePartySynergy()
    {
        // 1. Init
        SynergyAttackBonus = 0f;
        SynergyHpBonus = 0f;
        SynergyDefBonus = 0f;
        SynergyAspdBonus = 0f;

        // 2. Iterate Deployed Heroes
        foreach (var hero in DeployedHeroes)
        {
            if (string.IsNullOrEmpty(hero.HeroId) || !DataTable.Characters.ContainsKey(hero.HeroId))
                continue;

            var chartData = DataTable.Characters[hero.HeroId];
            var value = HeroGrowthLogic.CalculateSynergy(hero.Data.promotionLevel);

            switch (chartData.partyBuffType)
            {
                case "hp":
                    SynergyHpBonus += value;
                    break;
                case "atk":
                    SynergyAttackBonus += value;
                    break;
                case "atkspeed":
                    SynergyAspdBonus += value;
                    break;
                case "def":
                    SynergyDefBonus += value;
                    break;
            }
        }

        Debug.Log($"[시너지 업데이트] Atk:{SynergyAttackBonus}% Def:{SynergyDefBonus}% HP:{SynergyHpBonus}% Aspd:{SynergyAspdBonus}%");

        // 3. Notify
        OnSynergyChanged?.Invoke();
    }

    // 모든 영웅을 강제로 풀로 반납 (편성 변경 시 사용)
    public void DespawnAllHeroes()
    {
        var heroesToReturn = new List<Hero>(DeployedHeroes);

        foreach (var hero in heroesToReturn)
        {
            // 1. 전투 리스트 제거
            ActiveHeroes.Remove(hero);
            hero.ForceDespawn();
        }

        DeployedHeroes.Clear();
        ActiveHeroes.Clear();

        // 시너지 초기화
        RecalculatePartySynergy();
    }

    public void StatsUpdate(string id)
    {
        foreach (var hero in DeployedHeroes)
        {
            if (hero.HeroId.Equals(id))
            {
                hero.RefreshStats();
                break;
            }
        }
        RecalculatePartySynergy();
    }
}