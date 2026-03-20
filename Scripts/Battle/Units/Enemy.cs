using Cysharp.Threading.Tasks;
using UnityEngine;

public class Enemy : BaseCharacter
{
    public EnemyData Data;
    private Collider2D _collider;

    protected override void Awake()
    {
        base.Awake();
        _collider = GetComponent<Collider2D>();
    }

    // 풀에서 꺼낼 때 호출
    public void Initialize(EnemyData data, int level)
    {
        Data = data;
        IsDead = false;
        RefreshToken();

        if (_collider != null) _collider.enabled = true;
        if (VisualRenderer != null) VisualRenderer.sprite = Data.characterSprite;

        // 웨이브 스케일링
        int currentStage = StageController.Instance.CurrentStage;
        AttackStat.BaseValue = BalanceManager.Instance.GetBalancedStat("EnemyAttack", level, currentStage, data.baseAttack);
        MaxHpStat.BaseValue = BalanceManager.Instance.GetBalancedStat("EnemyHealth", level, currentStage, data.baseMaxHp);
        CurrentHp = MaxHpStat.Value;
        Debug.Log(CurrentHp);

        // 등록 및 UI
        if (!BattleManager.Instance.ActiveEnemies.Contains(this))
            BattleManager.Instance.ActiveEnemies.Add(this);

        if (_hpBar != null) BattleUIManager.Instance.ReturnHPBar(_hpBar);
        _hpBar = BattleUIManager.Instance.CreateHPBar(this);

        StateMachine.Initialize(new EnemyMoveState(this), StateTokenSource.Token);
    }

    protected override void Die()
    {
        IsDead = true;
        BattleManager.Instance.ActiveEnemies.Remove(this);
        if (_collider != null) _collider.enabled = false;

        // UI 반납
        if (_hpBar != null)
        {
            BattleUIManager.Instance.ReturnHPBar(_hpBar);
            _hpBar = null;
        }

        Anim.PlayDie();
        WaveManager.Instance.OnEnemyKilled();

        // 애니메이션 후 반납
        //DestroySelfAsync().Forget();
        ObjectPool.Instance.ReturnToPool("Enemy", gameObject);
    }

    // [추가] 스테이지 초기화용 강제 퇴장 (보상 없음, 사망 모션 없음)
    public void ForceDespawn()
    {
        IsDead = true;

        StateTokenSource?.Cancel();

        if (BattleManager.Instance != null)
            BattleManager.Instance.ActiveEnemies.Remove(this);

        if (_hpBar != null)
        {
            BattleUIManager.Instance.ReturnHPBar(_hpBar);
            _hpBar = null;
        }

        StateMachine.Stop();

        if (ObjectPool.Instance != null)
            ObjectPool.Instance.ReturnToPool("Enemy", gameObject);
    }

    private async UniTaskVoid DestroySelfAsync()
    {
        await UniTask.Delay(1000); // 사망 연출 대기
        ObjectPool.Instance.ReturnToPool("Enemy", gameObject);
    }

    // 타겟(가장 가까운 영웅) 찾기
    public BaseCharacter FindTarget()
    {
        if (this == null || transform == null) return null;

        // BattleManager를 통해 가장 가까운 영웅 검색
        return BattleManager.Instance.GetClosestHero(transform.position);
    }

    public override void EquipWeapon(string newWeaponId) { } // Empty Implementation
}