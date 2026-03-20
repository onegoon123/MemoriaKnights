using UnityEngine;
using Managers;
using Utils;
public class MobileBackKeyManager : MonoBehaviour
{
    private static MobileBackKeyManager _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (_instance == null)
        {
            GameObject go = new GameObject("MobileBackKeyManager");
            _instance = go.AddComponent<MobileBackKeyManager>();
            DontDestroyOnLoad(go);
        }
    }

    private void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleBackKey();
        }
    }

    private void HandleBackKey()
    {
        // 1. CommonPopupUI 닫기 (최우선)
        if (CommonPopupUI.Instance != null && CommonPopupUI.Instance.IsOpen)
        {
            CommonPopupUI.Instance.Close();
            return;
        }

        // 2. BattleUIManager 메뉴 닫기
        // BattleUIManager가 씬에 존재하고 메뉴가 열려있다면 닫기
        if (BattleUIManager.Instance != null && BattleUIManager.Instance.IsMenuOpen)
        {
            BattleUIManager.Instance.CloseCurrentMenu();
            return;
        }

        // 3. 타이틀 화면 등의 다른 팝업 처리 (필요 시 추가)
        if (TitleUIManager.Instance != null && TitleUIManager.Instance.popupPanel != null && TitleUIManager.Instance.popupPanel.activeSelf)
        {
            TitleUIManager.Instance.ClosePopup();
            return;
        }

        // 4. 앱 종료 확인 팝업
        ShowExitConfirmation();
    }

    private void ShowExitConfirmation()
    {
        if (CommonPopupUI.Instance != null)
        {
            CommonPopupUI.Instance.ShowNotice(
                LocalizationUtils.Get("TITLE_NOTICE"),
                LocalizationUtils.Get("GameQuitPopup"),
                () =>
                {
                    SaveAndQuit();
                },
                null
            );
        }
        else
        {
            Debug.Log("[MobileBackKeyManager] CommonPopupUI instance not found. Quitting immediately.");
            Application.Quit();
        }
    }

    private void SaveAndQuit()
    {
        // 중복 저장 방지를 위해 AutoSaveManager 비활성화
        if (AutoSaveManager.Instance != null)
        {
            AutoSaveManager.Instance.IsAutoSaveEnabled = false;
        }

        Debug.Log("[MobileBackKeyManager] Saving data before exit...");

        // 저장 시도
        if (BackendGameData.Instance != null)
        {
            BackendGameData.Instance.GameDataUpdate((success, msg) =>
            {
                if (success) Debug.Log("Save Success");
                else Debug.LogError($"Save Failed: {msg}");

                QuitApp();
            });
        }
        else
        {
            QuitApp();
        }
    }

    private void QuitApp()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
