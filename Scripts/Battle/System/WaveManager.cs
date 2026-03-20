using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance;

    [Header("Settings")]
    public Transform SpawnPoint;
    public EnemyData[] EnemyTypes;
    public int BaseEnemyCount = 1;

    private int _remainingEnemies;
    private int _currentDifficulty;
    private bool _isWaveInProgress = false;

    // Concurrency Control
    private int _waveSessionId = 0;
    private CancellationTokenSource _waveCts;       // 적 소환 루틴 취소
    private CancellationTokenSource _transitionCts; // 스테이지 이동 취소

    private void Awake() => Instance = this;
    public bool IsBossWave => StageController.Instance.CurrentWave == StageController.Instance.MaxWavePerStage;

    // --- 스테이지 이동 및 초기화 ---

    public void MoveToStage(int targetStage)
    {
        // 1. StageController의 대기 중인 웨이브 시작 로직 중단
        StageController.Instance?.StopWaveRoutine();

        // 2. 초기화 로직 중복 실행 방지
        _isWaveInProgress = false;
        _waveSessionId++;

        if (_transitionCts != null) { _transitionCts.Cancel(); _transitionCts.Dispose(); }
        _transitionCts = new CancellationTokenSource();

        if (_waveCts != null) { _waveCts.Cancel(); _waveCts.Dispose(); _waveCts = null; }

        MoveToStageRoutine(targetStage, _transitionCts.Token).Forget();
    }

    private async UniTaskVoid MoveToStageRoutine(int targetStage, CancellationToken token)
    {
        if (BattleUIManager.Instance != null) await BattleUIManager.Instance.FadeIn(0.5f);

        if (token.IsCancellationRequested) return;

        ClearAllEnemies();
        await UniTask.Yield(); // 비동기 정리 대기
        ClearAllEnemies();

        FormationManager.Instance.RebuildFormation();

        StageController.Instance.CurrentStage = targetStage;
        StageController.Instance.CurrentWave = 1;
        StageController.Instance.NotifyStageChanged();

        // 대기 중 취소 시 즉시 종료
        if (await UniTask.Delay(500, cancellationToken: token).SuppressCancellationThrow()) return;

        if (BattleUIManager.Instance != null) await BattleUIManager.Instance.FadeOut(0.5f);

        int difficulty = ((targetStage - 1) * StageController.Instance.MaxWavePerStage) + 1;
        StartWave(difficulty);
    }

    // --- 웨이브 시작 ---

    public void StartWave(int difficulty)
    {
        _currentDifficulty = difficulty;
        _isWaveInProgress = true;
        _waveSessionId++;

        if (_waveCts != null) _waveCts.Dispose();
        _waveCts = new CancellationTokenSource();

        SpawnEnemiesRoutine(_waveSessionId).Forget();
    }

    private async UniTaskVoid SpawnEnemiesRoutine(int sessionId)
    {
        int bonusEnemyCount = StageController.Instance.CurrentStage / 10; 
        int count = IsBossWave ? 1 : BaseEnemyCount + bonusEnemyCount;
        
        _remainingEnemies = count;

        for (int i = 0; i < count; i++)
        {
            if (!_isWaveInProgress || sessionId != _waveSessionId || (_waveCts != null && _waveCts.IsCancellationRequested)) return;

            SpawnEnemy();

            if (i < count - 1)
            {
                float delay = UnityEngine.Random.Range(1.5f, 3.0f);
                // 딜레이 중 취소 발생 시 즉시 종료
                if (await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: _waveCts.Token).SuppressCancellationThrow()) return;

                // 딜레이 후 유효성 재검사
                if (!_isWaveInProgress || sessionId != _waveSessionId) return;
            }
        }
    }

    private void SpawnEnemy()
    {
        if (!_isWaveInProgress) return;

        EnemyData data = IsBossWave
            ? EnemyTypes[EnemyTypes.Length - 1]
            : EnemyTypes[UnityEngine.Random.Range(0, Mathf.Max(1, EnemyTypes.Length - 1))];

        GameObject go = ObjectPool.Instance.SpawnFromPool("Enemy", SpawnPoint.position, Quaternion.identity);
        if (go != null)
        {
            Enemy enemy = go.GetComponent<Enemy>();
            int level = IsBossWave ? _currentDifficulty + 5 : _currentDifficulty;
            enemy.Initialize(data, level);

            if (IsBossWave) BattleUIManager.Instance.ShowBossUI(enemy);
        }
    }

    // --- 유틸리티 ---

    private void ClearAllEnemies()
    {
        var enemies = new List<Enemy>(BattleManager.Instance.ActiveEnemies);
        foreach (var enemy in enemies) if (enemy != null) enemy.ForceDespawn();
        BattleManager.Instance.ActiveEnemies.Clear();

        if (BattleUIManager.Instance != null) BattleUIManager.Instance.HideBossUI();
    }

    public void OnAllHeroesDead() => MoveToStage(StageController.Instance.CurrentStage);

    public void OnEnemyKilled()
    {
        if (!_isWaveInProgress) return;

        GameEvents.OnEnemyKilled?.Invoke();
        int currentWave = StageController.Instance.CurrentWave;

        // 골드 획득
        double goldReward = BalanceManager.Instance.GetGoldReward(currentWave);
        StageController.Instance.AddGold(goldReward);

        _remainingEnemies--;
        if (_remainingEnemies <= 0) StageController.Instance.OnWaveClear().Forget();
    }
}