using UnityEngine;
using System;
using System.Threading;
using Cysharp.Threading.Tasks;

public class StageController : MonoBehaviour
{
    public static StageController Instance;

    [Header("Progression")]
    private int _localStage = 1;
    public int CurrentStage
    {
        get
        {
            if (BackendGameData.userData != null)
                return BackendGameData.userData.stage;
            return _localStage;
        }
        set
        {
            if (BackendGameData.userData != null)
                BackendGameData.userData.stage = value;
            else
                _localStage = value;
        }
    }
    public int CurrentWave = 1;
    public int MaxWavePerStage = 5;

    [Header("Settings")]
    public float WaveDelay = 2.0f;

    public event Action<int, int> OnStageInfoChanged;

    private CancellationTokenSource _stageCts; // 웨이브 루틴 취소용

    private void Awake() => Instance = this;

    private void Start() => StartNextWave();

    public void StopWaveRoutine()
    {
        if (_stageCts != null) { _stageCts.Cancel(); _stageCts.Dispose(); _stageCts = null; }
    }

    public async UniTaskVoid OnWaveClear()
    {
        StopWaveRoutine();
        _stageCts = new CancellationTokenSource();

        if (CurrentWave >= MaxWavePerStage)
        {
            WaveManager.Instance.MoveToStage(CurrentStage + 1);
            GameEvents.OnStageClear?.Invoke(CurrentStage);

            // Event Log
            int priority = (CurrentStage % 5 == 0) ? 1 : 2;
            ChatState.AddEventLog($"Stage {CurrentStage} Cleared!", priority, $"StageClear_{CurrentStage}");
        }
        else
        {
            CurrentWave++;
            NotifyStageChanged();

            // ������ �� ���(����) ������ ��� ����
            if (await UniTask.Delay(TimeSpan.FromSeconds(WaveDelay), cancellationToken: _stageCts.Token).SuppressCancellationThrow()) return;

            StartNextWave();
        }
    }

    public void StartNextWave()
    {
        int difficulty = ((CurrentStage - 1) * MaxWavePerStage) + CurrentWave;
        WaveManager.Instance?.StartWave(difficulty);
    }

    // --- Currency & UI ---

    public void AddGold(double amount)
    {
        BackendGameData.userData.gold += amount;
    }

    public bool TrySpendGold(double amount)
    {
        if (BackendGameData.userData.gold >= amount)
        {
            BackendGameData.userData.gold -= amount;
            return true;
        }
        return false;
    }

    public void NotifyStageChanged() => OnStageInfoChanged?.Invoke(CurrentStage, CurrentWave);
}