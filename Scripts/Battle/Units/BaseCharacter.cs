using System.Threading;
using UnityEngine;
using Extension;

public abstract class BaseCharacter : MonoBehaviour
{
    // Components
    public CharacterMovement Movement { get; private set; }
    public CharacterCombat Combat { get; private set; }
    public CharacterAnimation Anim { get; private set; }
    public SpriteRenderer VisualRenderer { get; private set; }

    // FSM & State
    public AsyncStateMachine StateMachine { get; protected set; }
    public CancellationTokenSource StateTokenSource { get; private set; }
    public bool IsDead { get; protected set; }

    // Stats
    public Stat AttackStat = new Stat(10);
    public Stat DefenseStat = new Stat(1);
    public Stat MaxHpStat = new Stat(100);
    public Stat ASPDStat = new Stat(1);
    public double CurrentHp { get; protected set; }

    // Items & UI
    public string CurrentWeaponId; // Changed from WeaponDataSO
    protected HPBar _hpBar;

    protected virtual void Awake()
    {
        VisualRenderer = GetComponentInChildren<SpriteRenderer>();
        Movement = gameObject.GetOrAddComponent<CharacterMovement>();
        Combat = gameObject.GetOrAddComponent<CharacterCombat>();
        Anim = gameObject.GetOrAddComponent<CharacterAnimation>();

        StateMachine = new AsyncStateMachine();
        StateTokenSource = new CancellationTokenSource();
    }

    // 풀링 환경에서는 Start() 대신 Initialize() 패턴 사용 권장
    protected virtual void Start() { }
    
    protected virtual void OnDisable() => StateTokenSource?.Cancel();

    public void RefreshToken()
    {
        StateTokenSource?.Cancel();
        StateTokenSource = new CancellationTokenSource();
    }

    public void TakeDamage(double damage)
    {
        if (IsDead) return;

        //double defenseMult = 100f / (100f + DefenseStat.Value);
        double finalDmg = damage * (1f - (DefenseStat.Value / (DefenseStat.Value + 100f))); // 방어율 공식 점검 필요, 일단 유지
        
        CurrentHp -= finalDmg;
        
        Anim.PlayHit();
        BattleUIManager.Instance.ShowDamageText(finalDmg, transform.position);

        if (CurrentHp <= 0)
        {
            IsDead = true;
            Die();
        }

        PlayDamageEffect(IsDead);
    }

    protected void PlayDamageEffect(bool isDead)
    {
        if (isDead)
        {
            ObjectPool.Instance.SpawnFromPool("FX_BasicDead", transform.position + Vector3.up * 0.5f, Quaternion.identity);
            //VisualDataManager.Instance.PlaySFX("DeadSound", transform.position);
            return;
        }

        if (this is Hero hero)
        {
            ObjectPool.Instance.SpawnFromPool("FX_BasicHit", transform.position + Vector3.up * 0.5f, Quaternion.identity);
            //VisualDataManager.Instance.PlaySFX("HitSound", transform.position);
        }
    }

    public abstract void EquipWeapon(string newWeaponId); // Changed signature
    protected abstract void Die();
}