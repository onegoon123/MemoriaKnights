using Cysharp.Threading.Tasks;
using UnityEngine;

public class Hero : BaseCharacter
{
    
    public CharacterData Data
    {
        get { return BackendGameData.userData.characters[HeroId]; }
    }

    public CharacterChartData ChartData
    {
        get { return DataTable.Characters[HeroId]; }
    }

    public WeaponData Weapon
    {
        get { return BackendGameData.userData.weapons[Data.weapon]; }
    }

    public WeaponChartData WeaponChartData
    {
        get { return DataTable.Weapons[Data.weapon]; }
    }

    public string HeroId;
    public float LastAttackTime { get; set; }
    private float attackSpeed;

    StatModifier weaponAtkModifier = null;
    StatModifier weaponSpeedModifier = null;

    protected override void Start() // 부모의 Start 호출 (필요시 추가)
    {
        base.Start();
        // 초기화 호출은 FormationManager 또는 Spawner에서 처리됨
    }

    // 생성 (풀링) 후 1회 호출: 초기 이벤트 설정
    public void Initialize(string heroId)
    {
        HeroId = heroId;

        // 리소스에서 비주얼 직접 로드
        if (VisualRenderer != null)
        {
            Sprite sprite = VisualDataManager.Instance.GetBattleSprite(HeroId);
            
            if (sprite != null)
                VisualRenderer.sprite = sprite;
            else
                Debug.LogWarning($"[Hero] Visual Data not found for: {HeroId}");
        }

        // 전투 관리자에 등록
        BattleManager.Instance.RegisterHero(this);

        // 이벤트 재구독 방지
        GlobalStatManager.Instance.OnUpgradeStats -= UpdateHeroStats;
        GlobalStatManager.Instance.OnUpgradeStats += UpdateHeroStats;
        BattleManager.Instance.OnSynergyChanged -= UpdateHeroStats;
        BattleManager.Instance.OnSynergyChanged += UpdateHeroStats;

        // 상태 리셋
        ResetState();
    }

    // 부활 (웨이브/스테이지 이동) 시 호출
    public void ResetState()
    {
        gameObject.SetActive(true);
        IsDead = false;

        // 부활 카운트 갱신
        BattleManager.Instance.OnHeroRevive(this);

        // 스탯 업데이트
        UpdateHeroStats();
        CurrentHp = MaxHpStat.Value;

        // HPBar 재연결 (위치 초기화)
        if (_hpBar != null) BattleUIManager.Instance.ReturnHPBar(_hpBar);
        _hpBar = BattleUIManager.Instance.CreateHPBar(this);

        // FSM 초기화
        RefreshToken();
        StateMachine.Initialize(new HeroIdleState(this, StateMachine), StateTokenSource.Token);

        LastAttackTime = 0f;
    }

    protected override void Die()
    {
        IsDead = true;

        // 사망 이벤트 및 UI 반환
        BattleManager.Instance.OnHeroDead(this);
        if (_hpBar != null)
        {
            BattleUIManager.Instance.ReturnHPBar(_hpBar);
            _hpBar = null;
        }

        Anim.PlayDie();
        StateMachine.Stop();

        // 비활성화 및 전멸 체크
        gameObject.SetActive(false);
        CheckAllDead();
    }

    // 강제 반환 및 종료 작업
    public void ForceDespawn()
    {
        // HPBar 반환
        if (_hpBar != null)
        {
            BattleUIManager.Instance.ReturnHPBar(_hpBar);
            _hpBar = null;
        }

        StateMachine.Stop();
        IsDead = false; // 상태 초기화

        // 풀로 반환
        if (ObjectPool.Instance != null)
            ObjectPool.Instance.ReturnToPool("Hero", gameObject);
        else
            gameObject.SetActive(false);
    }

    private void CheckAllDead()
    {
        if (BattleManager.Instance.ActiveHeroes.Count == 0)
            WaveManager.Instance?.OnAllHeroesDead();
    }

    // 스탯 갱신 (외부 호출용)
    public void RefreshStats()
    {
        UpdateHeroStats();
    }

    // 스탯 갱신
    private void UpdateHeroStats()
    {
        // 초기화
        AttackStat.ClearModifiers();
        DefenseStat.ClearModifiers();
        MaxHpStat.ClearModifiers();
        ASPDStat.ClearModifiers();

        var stat = HeroGrowthLogic.CalculateStats(HeroId, Data.level);
        
        AttackStat.BaseValue = stat.atk;
        DefenseStat.BaseValue = 1; // 기본 방어력 (차트에 없음)
        MaxHpStat.BaseValue = stat.hp;
        ASPDStat.BaseValue = stat.aspd;

        // 글로벌 강화 & 시너지 적용
        var globalMgr = GlobalStatManager.Instance;
        AttackStat.AddModifier(new StatModifier(globalMgr.GetTotalAttackBonus(), StatModType.Flat, this));
        DefenseStat.AddModifier(new StatModifier(globalMgr.GetTotalDefenseBonus(), StatModType.Flat, this));
        MaxHpStat.AddModifier(new StatModifier(globalMgr.GetTotalHpBonus(), StatModType.Flat, this));
        ASPDStat.AddModifier(new StatModifier(globalMgr.GetTotalAspdBonus(), StatModType.Flat, this));

        // 현재 무기를 보유중
        if (!Data.weapon.Equals("None") && DataTable.Weapons.ContainsKey(Data.weapon))
        {
            float atkValue = WeaponChartData.atkBase * Mathf.Pow(WeaponChartData.atkGrowth, Weapon.level);
            float atkspeedValue = WeaponChartData.atkspeedBase * Mathf.Pow(WeaponChartData.atkspeedGrowth, Weapon.level);
            weaponAtkModifier = new StatModifier(atkValue, StatModType.PercentAdd, this);
            weaponSpeedModifier = new StatModifier(atkspeedValue, StatModType.PercentAdd, this);
            AttackStat.AddModifier(weaponAtkModifier);
            ASPDStat.AddModifier(weaponSpeedModifier);
            AttackStat.AddModifier(weaponAtkModifier);
            ASPDStat.AddModifier(weaponSpeedModifier);
        }

        // 호감도 보너스 (1당 0.2% = 0.002)
        if (Data.affinity > 0)
        {
            float bonusMult = 1f + (Data.affinity * 0.002f);
            switch (Data.bonusStat)
            {
                case "Atk":
                    AttackStat.AddModifier(new StatModifier(bonusMult, StatModType.PercentMult, this));
                    break;
                case "Def":
                    DefenseStat.AddModifier(new StatModifier(bonusMult, StatModType.PercentMult, this));
                    break;
                case "Aspd":
                    ASPDStat.AddModifier(new StatModifier(bonusMult, StatModType.PercentMult, this));
                    break;
                default: // 기본 Atk
                    AttackStat.AddModifier(new StatModifier(bonusMult, StatModType.PercentMult, this));
                    break;
            }
        }

        // 시너지 처리
        if (BattleManager.Instance != null)
        {
            ApplySynergy(BattleManager.Instance.SynergyAttackBonus, AttackStat);
            ApplySynergy(BattleManager.Instance.SynergyDefBonus, DefenseStat);
            ApplySynergy(BattleManager.Instance.SynergyHpBonus, MaxHpStat);
        }

        Debug.Log(AttackStat);
    }

    private void ApplySynergy(float bonus, Stat stat)
    {
        if (bonus > 0) stat.AddModifier(new StatModifier(1f + (bonus * 0.01f), StatModType.PercentMult, this));
    }

    public override void EquipWeapon(string newWeaponId)
    {
        CurrentWeaponId = newWeaponId;
        if (string.IsNullOrEmpty(newWeaponId)) return;

        // 차트 데이터 가져오기
        if (!DataTable.Weapons.ContainsKey(newWeaponId)) return;
        var weaponData = DataTable.Weapons[newWeaponId];

        // 스탯 적용 (현재는 단순 합산, 복잡해질 수 있음)
        // 참고: 실제 스탯 로직은 백엔드 데이터 레벨을 따라야 할 수 있습니다. 다른 곳에서 처리되거나 전달받나요?
        // 배틀 유닛은 보통 최종 스탯으로 초기화됩니다. EquipWeapon은 런타임 변경일까요?
        // 런타임 변경이라면 스탯 업데이트:
        AttackStat.AddModifier(new StatModifier(weaponData.atkBase, StatModType.Flat, this)); 
        // 필요시 투사체 프리팹 로드 로직
        // GameObject proj = Resources.Load<GameObject>($"Prefabs/Projectiles/{weaponData.projectileId}");
    }
}