using Cysharp.Threading.Tasks;
using UnityEngine;
using System;

// 1. 적 이동 상태 (왼쪽으로 전진)
public class EnemyMoveState : AsyncState
{
    private Enemy _enemy;

    public EnemyMoveState(BaseCharacter owner) : base(owner, owner.StateMachine)
    {
        _enemy = owner as Enemy;
    }

    public override UniTask Enter()
    {
        _enemy.Anim.PlayRun(true);
        return UniTask.CompletedTask;
    }

    public override async UniTask Execute()
    {
        while (_enemy != null && !_enemy.IsDead)
        {
            if (_enemy == null || _enemy.transform == null) return;

            // 1. 타겟(영웅) 탐색
            var target = _enemy.FindTarget();

            // 2. 타겟 발견 & 사거리 체크
            if (target != null && !target.IsDead)
            {
                float dist = Vector3.Distance(_enemy.transform.position, target.transform.position);

                // 공격 사거리 내 진입 -> 공격 상태로 전환
                if (dist <= _enemy.Data.attackRange)
                {
                    await _stateMachine.ChangeState(new EnemyAttackState(_enemy, target));
                    return;
                }
            }

            // 3. 이동 (왼쪽으로 전진)
            float moveStep = _enemy.Data.moveSpeed * Time.deltaTime;
            _enemy.transform.Translate(Vector3.left * moveStep);

            // 화면 왼쪽 끝(예: x = -10)을 넘어가면 삭제 or 놓친 처리 로직 필요 시 여기에 추가
            // 대기 시 토큰 감시 (파괴되면 즉시 멈춤)
            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: _enemy.GetCancellationTokenOnDestroy());
        }
    }
}

// 2. 적 공격 상태
public class EnemyAttackState : AsyncState
{
    private Enemy _enemy;
    private BaseCharacter _target;

    public EnemyAttackState(BaseCharacter owner, BaseCharacter target) : base(owner, owner.StateMachine)
    {
        _enemy = owner as Enemy;
        _target = target;
    }

    public override UniTask Enter()
    {
        _enemy.Anim.PlayRun(false); // 멈춤
        return UniTask.CompletedTask;
    }

    public override async UniTask Execute()
    {
        while (!_enemy.IsDead)
        {
            // 타겟이 죽거나 사라지면 -> 다시 이동 상태로
            if (_target == null || _target.IsDead)
            {
                await _stateMachine.ChangeState(new EnemyMoveState(_enemy));
                return;
            }

            // 사거리 벗어남 (영웅이 도망감) -> 다시 이동 상태로
            float dist = Vector3.Distance(_enemy.transform.position, _target.transform.position);
            if (dist > _enemy.Data.attackRange + 0.5f) // 0.5f는 완충 거리(떨림 방지)
            {
                await _stateMachine.ChangeState(new EnemyMoveState(_enemy));
                return;
            }

            // 공격 수행
            _enemy.Combat.Attack(_target);
            _enemy.Anim.PlayAttack();

            // 공격 속도 대기 (Data에 정의된 attackSpeed 사용)
            // attackSpeed가 1이면 1초 쿨타임, 2면 0.5초
            float cooldown = 1f / Mathf.Max(0.1f, _enemy.Data.attackSpeed);

            await UniTask.Delay(TimeSpan.FromSeconds(cooldown), cancellationToken: _enemy.StateTokenSource.Token);
        }
    }
}