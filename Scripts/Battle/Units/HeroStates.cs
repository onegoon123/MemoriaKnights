using Cysharp.Threading.Tasks;
using UnityEngine;
using System;

// 1. Idle State (대기 및 적 탐색)
public class HeroIdleState : AsyncState
{
    private Hero _hero;

    public HeroIdleState(BaseCharacter owner, AsyncStateMachine sm) : base(owner, sm)
    {
        _hero = owner as Hero;
    }

    public override UniTask Enter()
    {
        _hero.Anim.PlayRun(true);
        return UniTask.CompletedTask;
    }

    public override async UniTask Execute()
    {
        if (_hero == null || _hero.IsDead) return;

        // 토큰 캐싱 (최적화)
        var token = _hero.StateTokenSource.Token;

        while (true)
        {
            if (token.IsCancellationRequested || _hero == null || _hero.IsDead) return;

            // 적 탐색
            var target = BattleManager.Instance.GetClosestEnemy(_hero.transform.position);

            if (target != null && !target.IsDead)
            {
                // 적 발견 -> 전투 상태로 전환
                await _stateMachine.ChangeState(new HeroCombatState(_hero, _stateMachine, target));
                return;
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: token);
        }
    }
}

// 2. Combat State (추적, 공격, 카이팅 통합)
public class HeroCombatState : AsyncState
{
    private BaseCharacter _target;
    private Hero _hero;

    private Vector3 _positionOffset; // 겹침 방지

    public HeroCombatState(BaseCharacter owner, AsyncStateMachine sm, BaseCharacter target)
        : base(owner, sm)
    {
        _target = target;
        _hero = owner as Hero;
    }

    public override UniTask Enter()
    {
        _hero.Anim.PlayRun(false);

        // 랜덤 위치 오프셋
        float randomX = UnityEngine.Random.Range(-0.5f, 0.5f);
        _positionOffset = new Vector3(randomX, 0, 0);

        return UniTask.CompletedTask;
    }

    float attackRange = 2.0f;
    float moveSpeed = 3.0f;

    public override async UniTask Execute()
    {
        // 토큰 캐싱
        var token = _hero.StateTokenSource.Token;

        // Fetch static data (optimize by caching in Enter if needed, but lookup is fast enough)
        if (!DataTable.Characters.ContainsKey(_hero.HeroId)) return;
        var heroChart = DataTable.Characters[_hero.HeroId];

        // 0. Retreat logic (Range check)
        // Chart needs 'isRanged', 'attackRange', 'moveSpeed'. 
        // Assuming ChartData has these fields. If not, defaults needed.

        // 1. Pursuit & Attack
        while (_target != null && !_target.IsDead && !_hero.IsDead)
        {
            if (token.IsCancellationRequested) return;

            float distance = Vector2.Distance(_hero.transform.position, _target.transform.position);

            // A. Move to Range
            if (distance > attackRange)
            {
                _hero.Anim.PlayRun(true);

                float stopDist = 1.0f;
                Vector3 targetPos = _target.transform.position + (Vector3.left * stopDist);
                Vector3 finalDest = targetPos + _positionOffset;

                _hero.transform.position = Vector3.MoveTowards(_hero.transform.position, finalDest, moveSpeed * Time.deltaTime);
            }
            // B. Attack
            else
            {
                if (_hero.IsDead) return;

                _hero.Anim.PlayRun(false);

                double finalAttackSpeed = Math.Max(0.1, _hero.ASPDStat.Value);
                double cooldown = 1 / finalAttackSpeed;

                if (Time.time >= _hero.LastAttackTime + cooldown)
                {
                    _hero.Combat.Attack(_target);
                    // Play Character specific attack sound
                    SoundManager.Instance.PlaySFX(_hero.HeroId+"_Attack");
                    _hero.Anim.PlayAttack();
                    _hero.LastAttackTime = Time.time;
                }
            }

            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: token);
        }

        // 아주 잠깐 대기 (프레임 튀는 것 방지 및 사망 처리 대기)    
        await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: token);

        if (token.IsCancellationRequested || _hero == null || _hero.IsDead) return;

        // 가장 가까운 **다른 적**을 찾습니다.
        var nextTarget = BattleManager.Instance.GetClosestEnemy(_hero.transform.position);

        if (nextTarget != null && !nextTarget.IsDead)
        {
            // A. 남은 적이 있다 -> 즉시 그 적을 타겟으로 전투 상태 재시작 (복귀 안 함)
            await _stateMachine.ChangeState(new HeroCombatState(_hero, _stateMachine, nextTarget));
        }
        else
        {
            // B. 남은 적이 없다 -> 이제서야 포메이션 복귀
            await _stateMachine.ChangeState(new HeroReturnState(_hero, _stateMachine));
        }
    }
}

// 3. Return State (포메이션 복귀)
public class HeroReturnState : AsyncState
{
    private Hero _hero;

    public HeroReturnState(BaseCharacter owner, AsyncStateMachine sm) : base(owner, sm)
    {
        _hero = owner as Hero;
    }

    public override UniTask Enter()
    {
        _hero.Anim.PlayRun(true);
        return UniTask.CompletedTask;
    }

    public override async UniTask Execute()
    {
        // 1. Return to Formation logic

        // Default or Fetch speed
        float baseSpeed = 3.0f;

        float returnSpeed = baseSpeed * 1.5f;

        await _hero.Movement.ReturnToFormationAsync(returnSpeed);

        // 2. Back to Idle
        await _stateMachine.ChangeState(new HeroIdleState(_hero, _stateMachine));
    }
}