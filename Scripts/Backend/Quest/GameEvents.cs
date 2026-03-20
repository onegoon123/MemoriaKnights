using System;

// 퀘스트 타입
public enum QuestType { Login, UpgradeStat, LevelUpChar, ClearStage, SpendGem, WatchAd, ReachStage, EquipWeapon, UnequipWeapon, AssignCharacter, KillEnemy }

/// <summary>
/// 퀘스트 혹은 범용 게임 이벤트 모음
/// </summary>
public static class GameEvents
{
    // 1. 스테이지/웨이브 관련
    public static Action<int> OnStageClear;       // 스테이지 번호
    
    // 2. 성장 관련
    public static Action OnStatUpgraded;          // 스탯 업그레이드 시
    public static Action OnCharacterLevelUp;      // 캐릭터 레벨업 시
    
    // 3. 재화/광고 관련
    public static Action<int> OnGemUsed;          // 사용한 보석 양
    public static Action OnAdWatched;             // 광고 시청 완료 시
    
    // 4. 출석
    public static Action OnLogin;
    
    public static Action<string> OnWeaponEquipped; // 무기 ID 반환 (필요시)
    public static Action<int> OnCharacterAssigned; // 슬롯 인덱스 혹은 단순 카운트
    public static Action OnEnemyKilled;            // 적 처치 시
}