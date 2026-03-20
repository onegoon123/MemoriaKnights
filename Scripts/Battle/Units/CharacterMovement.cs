using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

public class CharacterMovement : MonoBehaviour
{
    private Transform _transform;
    private Vector3 _formationPos; // 원래 내 자리

    private void Awake() => _transform = transform;

    public Vector3 FormationPosition => _formationPos;
    public void SetFormationPosition(Vector3 pos) => _formationPos = pos;

    // 근거리 유닛: 타겟 + 랜덤 오프셋 이동
    public async UniTask MoveToTargetAsync(Transform target, float attackRange, float speed, CancellationToken token)
    {
        // 겹침 방지: 타겟을 중심으로 약간 랜덤한 위치 선정
        Vector2 randomOffset = Random.insideUnitCircle * 0.5f;

        while (target != null && !token.IsCancellationRequested)
        {
            // 타겟의 왼쪽(공격 사거리만큼 떨어진 곳) + 랜덤 오프셋
            Vector3 dest = target.position + new Vector3(-attackRange * 0.8f, 0, 0) + (Vector3)randomOffset;

            float dist = Vector3.Distance(_transform.position, dest);
            if (dist <= 0.1f) break; // 도착

            _transform.position = Vector3.MoveTowards(_transform.position, dest, speed * Time.deltaTime);
            await UniTask.Yield(PlayerLoopTiming.Update);
        }
    }

    // 원거리 유닛: 뒤로 계속 빠지기 (화면 밖 허용)
    public async UniTask KiteBackwardsAsync(float speed)
    {
        // 1프레임만 뒤로 이동 (FSM Loop에서 계속 호출됨)
        _transform.position += Vector3.left * speed * Time.deltaTime;
        await UniTask.Yield(PlayerLoopTiming.Update);
    }

    // 포메이션 복귀
    public async UniTask ReturnToFormationAsync(float speed)
    {
        while (Vector3.Distance(_transform.position, _formationPos) > 0.1f)
        {
            _transform.position = Vector3.MoveTowards(_transform.position, _formationPos, speed * Time.deltaTime);
            await UniTask.Yield(PlayerLoopTiming.Update);
        }
        _transform.position = _formationPos;
    }
}