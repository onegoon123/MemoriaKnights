using System.Collections.Generic;
using UnityEngine;

public class FormationManager : MonoBehaviour
{
    public static FormationManager Instance;

    [Header("Settings")]
    public Transform[] SpawnPoints; // 슬롯 위치 (Slot_0 ~ Slot_3)

    private void Awake() => Instance = this;

    private void Start()
    {
        BackendGameData.AddUserDataInitializedEvent(RebuildFormation);
    }

    // 현재 편성 데이터대로 영웅들을 전장에 재배치
    public void RebuildFormation()
    {
        // CharacterUIManager가 준비되었는지 확인
        if (CharacterUIManager.Instance == null) return;

        // 1. 기존에 나와있던 영웅 싹 다 치우기
        BattleManager.Instance.DespawnAllHeroes();

        // formationSlots = CharacterUIManager.Instance.formationSlots; // 백엔드 데이터를 직접 사용

        if (BackendGameData.userData.formation.Count == 0)
        {
            Debug.LogWarning("백엔드 편성 데이터가 비어있습니다.");
            return;
        }

        // 2. 슬롯 데이터 순회
        for (int i = 0; i < BackendGameData.userData.formation.Count; i++)
        {
            string heroName = BackendGameData.userData.formation[i];

            // 빈 슬롯이면 패스
            if (heroName.Equals("None")) continue;

            // 유저가 해당 캐릭터를 보유하고 있는지 확인
            if (BackendGameData.userData.characters.ContainsKey(heroName))
            {
                Debug.Log($"영웅 소환: {heroName} (슬롯 {i})");
                SpawnHeroFromPool(heroName, i);
            }
            else
            {
                Debug.LogWarning($"유저가 영웅을 보유하고 있지 않습니다: {heroName}");
            }
        }
    }

    private void SpawnHeroFromPool(string heroId, int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= SpawnPoints.Length) return;
        Transform spawnPoint = SpawnPoints[slotIndex];

        // 1. Ǯ  (± "Hero")
        GameObject go = ObjectPool.Instance.SpawnFromPool("Hero", spawnPoint.position, Quaternion.identity);

        if (go != null)
        {
            Hero hero = go.GetComponent<Hero>();

            // 2. ʱȭ (  -> Initialize -> ResetState  )
            hero.Initialize(heroId);

            // 3. ġ  ("  ")
            hero.Movement.SetFormationPosition(spawnPoint.position);
        }
    }
}