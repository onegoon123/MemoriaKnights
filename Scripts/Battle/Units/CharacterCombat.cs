using UnityEngine;

public class CharacterCombat : MonoBehaviour
{
    private BaseCharacter _owner;
    private Hero _heroOwner;

    private void Awake()
    {
        _owner = GetComponent<BaseCharacter>();
        _heroOwner = _owner as Hero;
    }

    // 공격 실행 메서드
    public void Attack(BaseCharacter target)
    {
        if (target == null || target.IsDead) return;

        // 1. 데미지 계산
        double damage = _owner.AttackStat.Value;

        // 2. 데미지 전달
        target.TakeDamage(damage);

        // 3. 파티클
        // 영웅일 경우 고유 이펙트 및 사운드 재생
        if (_heroOwner != null)
        {
            // 타겟 위치에 이펙트 생성 (또는 무기 끝 위치 등 상황에 맞춰 조정)
            Vector3 effectPos = target.transform.position + Vector3.up * 0.5f;

            // 매니저 호출 (HeroId 사용)
            VisualDataManager.Instance.PlayVFX(_heroOwner.HeroId, effectPos, Quaternion.identity);
            VisualDataManager.Instance.PlaySFX(_heroOwner.HeroId, transform.position);
        }

        if (!string.IsNullOrEmpty(_owner.CurrentWeaponId) && DataTable.Weapons.ContainsKey(_owner.CurrentWeaponId))
        {
            var weaponChart = DataTable.Weapons[_owner.CurrentWeaponId];
            // Let's assume we load "Effect/{weaponId}_Hit" or similar.
            Vector3 hitPos = target.transform.position + Vector3.up * 0.5f;
        }
        else
        {
            // Default Hit Effect
            Vector3 hitPos = target.transform.position + Vector3.up * 0.5f;
            //ObjectPool.Instance.SpawnFromPool("HitEffect", hitPos, Quaternion.identity);
        }
    }
}