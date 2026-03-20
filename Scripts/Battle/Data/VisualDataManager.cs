using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 영웅 전용 파티클 및 사운드 매니저
/// </summary>
public class VisualDataManager : MonoBehaviour
{
    public static VisualDataManager Instance;
    public HeroVisualDataSO visualDataSO;

    private Dictionary<string, HeroVisualEntry> _visualDict = new Dictionary<string, HeroVisualEntry>();

    private void Awake()
    {
        Instance = this;
        if (visualDataSO == null) return;
        foreach (var entry in visualDataSO.visualEntries)
            _visualDict.TryAdd(entry.heroId, entry);
    }

    public Sprite GetBattleSprite(string heroId) =>
        _visualDict.TryGetValue(heroId, out var entry) ? entry.battleSprite : null;

    public void PlayVFX(string heroId, Vector3 pos, Quaternion rot)
    {
        // 1. 딕셔너리에서 영웅 정보 찾기
        if (_visualDict.TryGetValue(heroId, out var entry))
        {
            // 2. 키 값이 비어있지 않다면 스폰
            if (!string.IsNullOrEmpty(entry.attackVFXKey))
            {
                ObjectPool.Instance.SpawnFromPool(entry.attackVFXKey, pos, rot);
            }
        }
    }

    public void PlaySFX(string heroId, Vector3 pos)
    {
        if (_visualDict.TryGetValue(heroId, out var entry) && entry.attackSound != null)
            AudioSource.PlayClipAtPoint(entry.attackSound, pos);
    }
}