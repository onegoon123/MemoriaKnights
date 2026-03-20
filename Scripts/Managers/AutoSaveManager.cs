using UnityEngine;
using BackEnd;
using System;

namespace Managers
{
    public class AutoSaveManager : MonoBehaviour
    {
        private static AutoSaveManager _instance;
        public static AutoSaveManager Instance => _instance;

        public bool IsAutoSaveEnabled { get; set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("AutoSaveManager");
                _instance = go.AddComponent<AutoSaveManager>();
                DontDestroyOnLoad(go);
                _instance.IsAutoSaveEnabled = true;
            }
        }

        public float AutoSaveInterval = 300f; // 5분
        private float _timer = 0f;

        private void Update()
        {
            if (!IsAutoSaveEnabled) return;

            if (BackendGameData.userData != null && Backend.IsLogin)
            {
                _timer += Time.deltaTime;
                if (_timer >= AutoSaveInterval)
                {
                    _timer = 0f;
                    Debug.Log("[AutoSave] Interval Checkpoint. Saving Game Data...");
                    SaveGameData();
                }
            }
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                Debug.Log("[AutoSave] Application Paused. Saving Game Data (Sync)...");
                // 앱 종료 직전일 수 있으므로 동기식 저장 사용
                BackendGameData.Instance.GameDataUpdateSync();
            }
        }

        private void OnApplicationQuit()
        {
            // 앱 종료 시에는 비동기 저장이 보장되지 않을 수 있으므로 로그만 남김 (MobileBackKeyManager에서 처리함)
            Debug.Log("[AutoSave] Application Quitting.");
            BackendGameData.Instance.GameDataUpdateSync();
        }

        public void SaveGameData()
        {
            // 데이터가 로드된 상태인지 확인 (userData가 null이면 저장할 필요 없음)
            if (BackendGameData.userData != null && Backend.IsLogin)
            {
                // 중복 저장 방지 (너무 잦은 저장 방지 - 필요한 경우 쿨타임 추가 가능)

                BackendGameData.Instance.GameDataUpdate((success, msg) =>
                {
                    if (success)
                    {
                        Debug.Log($"[AutoSave] Data Saved Successfully. (Next save in {AutoSaveInterval}s)");
                    }
                    else
                    {
                        Debug.LogError($"[AutoSave] Data Save Failed: {msg}");
                    }
                });
            }
        }
    }
}
