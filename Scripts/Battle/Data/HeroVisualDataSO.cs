using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class HeroVisualEntry
{
    public string heroId;          // 영웅 ID (CSV와 일치해야 함. 예: "Edeline")
    public Sprite battleSprite;
    public string attackVFXKey;   // ObjectPool에 있는 파티클 key값
    public AudioClip attackSound;  // 공격 사운드 클립
    // 필요하다면 피격 이펙트, 스킬 이펙트 등 추가 가능
}

[CreateAssetMenu(fileName = "HeroVisualData", menuName = "Data/HeroVisualData")]
public class HeroVisualDataSO : ScriptableObject
{
    public List<HeroVisualEntry> visualEntries;
}