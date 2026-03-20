using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BackEnd;
using Managers;
using Utils;

using Unity.Services.Core;
using Unity.Services.Authentication;
using System.Threading.Tasks;
using Unity.Services.Authentication.PlayerAccounts;

public class BackendManager : MonoBehaviour
{
    public static BackendManager Instance = null;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    async void Start()
    {
        // 1. 유니티 서비스 초기화
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
                Debug.Log("유니티 서비스 초기화 완료");
            }

            // [Add] 광고 시스템 초기화 (미리 로드)
            await AdMobManager.InitializeRewarded();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }

        // 2. 뒤끝 초기화
        if (!Backend.IsInitialized)
        {
            // 프로젝트 이름 설정 (뒤끝 콘솔 및 Unity Editor > The Backend > Edit Multi Settings 와 일치해야 함)
            const string PROJECT_NAME_TEST = "release";
            const string PROJECT_NAME_RELEASE = "release";

            string targetProjectName = PROJECT_NAME_RELEASE;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            targetProjectName = PROJECT_NAME_TEST;
#endif

            Debug.Log($"[BackendManager] 프로젝트 뒤끝 초기화 시도: {targetProjectName}");

            var multiProject = BackEnd.MultiSettings.MultiSettingManager.FindByProjectName(targetProjectName);
            if (multiProject == null)
            {
                Debug.LogError($"[BackendManager] 프로젝트 설정을 찾을 수 없습니다: {targetProjectName}. 'The Backend > Edit Multi Settings' 메뉴를 확인해주세요.");
                return;
            }

            var bro = Backend.InitializeByMultiProject(multiProject);

            if (bro.IsSuccess())
            {
                Debug.Log($"초기화 성공 ({targetProjectName}) : " + bro);

                // [Optimization] 핸들러 초기화 (폴링 방식 대신 핸들러 사용)
                // Backend.ErrorHandler.InitializePoll(true); // Error: Not found in this SDK version. Assuming internal polling or manual polling elsewhere if needed.

                // 1. 점검 핸들러
                Backend.ErrorHandler.OnMaintenanceError = () =>
                {
                    Debug.Log("점검 중입니다.");
                    TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_MAINTENANCE"), () =>
                    {
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#else
                        Application.Quit();
#endif
                    });
                };

                // 2. 타 기기 접속 핸들러
                Backend.ErrorHandler.OnOtherDeviceLoginDetectedError = () =>
                {
                    Debug.Log("다른 기기에서 접속이 감지되었습니다.");
                    TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_OTHER_DEVICE_LOGIN"), () =>
                    {
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#else
                        Application.Quit();
#endif
                    });
                };

                if (VersionCheck() == false) return;

                Backend.BMember.LoginWithTheBackendToken((callback) =>
                {
                    if (callback.IsSuccess())
                    {
                        Debug.Log("자동 로그인에 성공했습니다");
                        CheckNickname();
                    }
                    else
                    {
                        Debug.Log("자동 로그인에 실패했습니다");
                        ShowLoginCanvas();
                    }
                });
            }
            else
            {
                Debug.LogError($"초기화 실패 ({targetProjectName}) : " + bro);
                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_SERVER_CONNECT_FAIL"), () =>
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                });
            }
        }
        else
        {
            ShowLoginCanvas();
        }
    }

    private bool VersionCheck()
    {
        BackendReturnObject bro = Backend.Utils.GetLatestVersion();

        if (bro.IsSuccess() == false)
        {
#if UNITY_EDITOR
            return true;
#endif
        }

        string version = bro.GetReturnValuetoJSON()["version"].ToString();
        //최신 버전일 경우
        if (version == Application.version)
        {
            return true;
        }
        else
        {
            string url = "";
#if UNITY_ANDROID
            url = "market://details?id=" + Application.identifier;
#elif UNITY_IOS
            url = "https://itunes.apple.com/kr/app/apple-store/" + "id1461432877";
#endif
            TitleUIManager.Instance.ShowMessagePopup(LocalizationUtils.Get("MSG_NEW_VERSION_AVAILABLE"), () => Application.OpenURL(url));
            //앱 스토어로 이동
            return false;
        }
    }

    public void GuestLogin()
    {
        TitleUIManager.Instance?.SetLoginCanvasInteractable(false);

        GuestLoginCall((loginSuccess, loginMsg) =>
        {
            if (loginSuccess)
            {
                CheckNickname();
            }
            else
            {
                Debug.LogError("로그인 실패: " + loginMsg);
                TitleUIManager.Instance?.SetLoginCanvasInteractable(true);
                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_GUEST_LOGIN_FAIL_TOAST"));
            }
        });
    }

    private void LoadChartData()
    {
        // 이미 로드되어 있다면 건너뜀
        if (DataTable.Characters != null)
        {
            return;
        }

        try
        {
            // 차트 로드
            DataTable.Initialize();

            // 로드 확인
            if (DataTable.Characters == null)
            {
                Debug.LogError("차트 데이터가 비어있습니다.");
                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_DATA_CONFIG_FAIL_CHART"), () => LoadChartData());
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"차트 로드 중 예외 발생: {e.Message}");
            TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_DATA_LOAD_ERROR"), () => LoadChartData());
        }
    }

    private void GetGameData()
    {
        BackendGameData.Instance.GameDataGet((getSuccess, getMsg) =>
        {
            if (getSuccess)
            {
                if (getMsg == BackendGameData.MSG_DATA_NOT_FOUND) InsertGameData();
                else
                {
                    TitleUIManager.Instance?.ShowMainPanel();
                }
            }
            else
            {
                Debug.LogError("데이터 로드 실패: " + getMsg);
                // 데이터 로드 실패 시 재시도
                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_GAME_DATA_LOAD_ERROR") + getMsg, GetGameData);
            }
        });
    }

    private void InsertGameData()
    {
        BackendGameData.Instance.GameDataInsert((insertSuccess, insertMsg) =>
        {
            if (insertSuccess)
            {
                TitleUIManager.Instance?.ShowMainPanel();
            }
            else
            {
                Debug.LogError("데이터 생성 실패: " + insertMsg);
                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_NEW_GAME_DATA_CREATE_FAIL") + insertMsg, InsertGameData);
            }
        });
    }

    private void Update()
    {
        // 전면 광고 타이머 체크
        AdMobManager.HandleInterstitialTimer();
    }

    public async void StartPlayerAccountsLogInAsync()
    {
        // 중복 클릭 방지: 즉시 UI 잠금
        TitleUIManager.Instance?.SetLoginCanvasInteractable(false);

        if (PlayerAccountService.Instance.IsSignedIn)
        {
            await LogInWithUnityAuth();
            return;
        }

        try
        {
            await PlayerAccountService.Instance.StartSignInAsync();
            await LogInWithUnityAuth();
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
            TitleUIManager.Instance?.SetLoginCanvasInteractable(true); // 에러 발생 시 UI 잠금 해제
            TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_UNITY_LOGIN_ERROR") + ex.Message);
        }
    }

    private async Task LogInWithUnityAuth()
    {
        try
        {
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                int retries = 0;
                while (string.IsNullOrEmpty(PlayerAccountService.Instance.AccessToken) && retries < 30)
                {
                    await Task.Delay(100);
                    retries++;
                }

                if (string.IsNullOrEmpty(PlayerAccountService.Instance.AccessToken))
                {
                    throw new System.Exception("토큰을 가져올 수 없습니다.");
                }

                await AuthenticationService.Instance.SignInWithUnityAsync(PlayerAccountService.Instance.AccessToken);
            }

            string unityPlayerId = AuthenticationService.Instance.PlayerId;
            string defaultPassword = "ProjectWIG_Password_2024!";

            Debug.Log($"Unity Auth Success. PlayerId: {unityPlayerId}. Attempting Backend Login...");

            CustomLogin(unityPlayerId, defaultPassword, (loginSuccess, loginMsg) =>
            {
                if (loginSuccess)
                {
                    CheckNickname();
                }
                else
                {
                    Debug.LogWarning($"Login Failed: {loginMsg}");

                    if (loginMsg.Contains("404") || loginMsg.Contains("Not Found") || loginMsg.Contains("401") || loginMsg.Contains("bad customId"))
                    {
                        Debug.Log("계정이 없으므로 회원가입을 시도합니다.");
                        CustomSignUp(unityPlayerId, defaultPassword, (signUpSuccess, signUpMsg) =>
                        {
                            if (signUpSuccess)
                            {
                                CustomLogin(unityPlayerId, defaultPassword, (reLoginSuccess, reLoginMsg) =>
                                {
                                    if (reLoginSuccess) CheckNickname();
                                    else
                                    {
                                        TitleUIManager.Instance?.SetLoginCanvasInteractable(true);
                                        TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_LOGIN_PROCESS_ERROR") + reLoginMsg);
                                    }
                                });
                            }
                            else
                            {
                                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_ACCOUNT_CREATE_FAIL") + signUpMsg);
                                TitleUIManager.Instance?.SetLoginCanvasInteractable(true);
                            }
                        });
                    }
                    else
                    {
                        TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_LOGIN_FAIL") + loginMsg);
                        TitleUIManager.Instance?.SetLoginCanvasInteractable(true);
                    }
                }
            });

        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
            TitleUIManager.Instance?.SetLoginCanvasInteractable(true);
            TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_AUTH_PROCESS_ERROR") + ex.Message);
        }
    }

    private void ShowLoginCanvas()
    {
        TitleUIManager.Instance?.SetLoginCanvasInteractable(true);
        TitleUIManager.Instance?.FadeLoginCanvas(1, 0.5f);
    }

    // 로그인 성공 후 닉네임 상태 확인
    private void CheckNickname()
    {
        GetUserInfo((success, msg, nickname) =>
        {
            if (success)
            {
                if (string.IsNullOrEmpty(nickname))
                {
                    Debug.Log("닉네임 없음 -> 닉네임 입력 팝업 띄우기");
                    TitleUIManager.Instance?.ShowNicknamePanel();
                }
                else
                {
                    Debug.Log($"닉네임 존재: {nickname} -> 게임 데이터 로드");
                    LoadChartData();
                    GetGameData();
                }
            }
            else
            {
                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_USER_INFO_FAIL") + msg);
            }
        });
    }

    public void UpdateNickname(string nickname)
    {
        UpdateNicknameCall(nickname, (success, msg) =>
        {
            if (success)
            {
                Debug.Log("닉네임 설정 완료 -> 게임 데이터 로드");
                LoadChartData();
                GetGameData();
            }
            else
            {
                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_NICKNAME_SET_FAIL") + msg);
            }
        });
    }



    // =================================================================================
    // Backend SDK Direct Calls (Integrated from BackendLogin)
    // =================================================================================

    public void CustomSignUp(string id, string pw, System.Action<bool, string> callback = null)
    {
        Debug.Log("회원가입 요청");
        Backend.BMember.CustomSignUp(id, pw, bro =>
        {
            if (bro.IsSuccess()) callback?.Invoke(true, LocalizationUtils.Get("MSG_SIGNUP_SUCCESS"));
            else callback?.Invoke(false, bro.GetMessage());
        });
    }

    public void CustomLogin(string id, string pw, System.Action<bool, string> callback = null)
    {
        Debug.Log("로그인 요청");
        Backend.BMember.CustomLogin(id, pw, bro =>
        {
            if (bro.IsSuccess()) callback?.Invoke(true, LocalizationUtils.Get("MSG_LOGIN_SUCCESS"));
            else callback?.Invoke(false, bro.GetMessage());
        });
    }

    public void StartGoogleLogin()
    {
        Debug.Log("Google Login Start!!!!!!");
        TheBackend.ToolKit.GoogleLogin.Android.GoogleLogin(false, GoogleLoginCallback);
    }

    private void GoogleLoginCallback(bool isSuccess, string errorMessage, string token)
    {
        if (isSuccess == false)
        {
            Debug.LogError(errorMessage);
            return;
        }

        Debug.Log("구글 토큰 : " + token);
        var bro = Backend.BMember.AuthorizeFederation(token, FederationType.Google);
        Debug.Log("페데레이션 로그인 결과 : " + bro);
        CheckNickname();
    }

    public void StartGoogleBinding()
    {
        Debug.Log("Google Account Binding Start...");
        // Google Login to get Token
        TheBackend.ToolKit.GoogleLogin.Android.GoogleLogin(false, (isSuccess, errorMessage, token) =>
        {
            if (isSuccess == false)
            {
                Debug.LogError(errorMessage);
                TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_GOOGLE_LOGIN_FAIL") + errorMessage);
                return;
            }

            Debug.Log("Binding Token: " + token);
            // Change Custom(Guest) to Federation
            Backend.BMember.ChangeCustomToFederation(token, FederationType.Google, bro =>
            {
                if (bro.IsSuccess())
                {
                    Debug.Log("계정 연동 성공");
                    TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_ACCOUNT_LINK_SUCCESS"));
                    // Optional: Delete Local Guest Info to prevent auto-guest-login priority?
                    // Typically not needed if we are now logged in as the same user.
                }
                else
                {
                    Debug.LogError("계정 연동 실패: " + bro);
                    if (bro.StatusCode == 409)
                    {
                        TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_ACCOUNT_LINK_ALREADY"));
                    }
                    else
                    {
                        TitleUIManager.Instance?.ShowMessagePopup(LocalizationUtils.Get("MSG_ACCOUNT_LINK_FAIL") + bro.GetMessage());
                    }
                }
            });
        });
    }

    public void GuestLoginCall(System.Action<bool, string> callback = null)
    {
        Debug.Log("게스트 로그인 요청");
        Backend.BMember.GuestLogin(bro =>
        {
            if (bro.IsSuccess()) callback?.Invoke(true, LocalizationUtils.Get("MSG_GUEST_LOGIN_SUCCESS"));
            else callback?.Invoke(false, bro.GetMessage());
        });
    }

    public void UpdateNicknameCall(string nickname, System.Action<bool, string> callback = null)
    {
        Debug.Log("닉네임 변경 요청");
        Backend.BMember.UpdateNickname(nickname, bro =>
        {
            if (bro.IsSuccess()) callback?.Invoke(true, LocalizationUtils.Get("MSG_NICKNAME_CHANGE_SUCCESS"));
            else
            {
                if (bro.StatusCode == 400)
                {
                    callback?.Invoke(false, LocalizationUtils.Get("MSG_NICKNAME_INVALID"));
                }
                else if (bro.StatusCode == 409)
                {
                    callback?.Invoke(false, LocalizationUtils.Get("MSG_NICKNAME_DUPLICATE"));
                }
                else
                {
                    callback?.Invoke(false, bro.GetMessage());
                }
            }
        });
    }

    public bool IsGuest { get; private set; } = false;

    public void GetUserInfo(System.Action<bool, string, string> callback = null)
    {
        Backend.BMember.GetUserInfo(bro =>
        {
            if (bro.IsSuccess())
            {
                var row = bro.GetReturnValuetoJSON()["row"];
                string nickname = row["nickname"]?.ToString();

                // Check Federation ID to determine if Guest (Custom) or Federated
                if (row.ContainsKey("federationId") && row["federationId"] != null && !string.IsNullOrEmpty(row["federationId"].ToString()))
                {
                    IsGuest = false;
                }
                else
                {
                    IsGuest = true;
                }
                Debug.Log($"User Type Detected: {(IsGuest ? "Guest/Custom" : "Federated")}");

                callback?.Invoke(true, LocalizationUtils.Get("MSG_USER_INFO_SUCCESS"), nickname);
            }
            else
            {
                callback?.Invoke(false, bro.GetMessage(), null);
            }
        });
    }

    public void LogoutCall(System.Action<bool, string> callback = null)
    {
        Backend.BMember.Logout(bro =>
        {
            if (bro.IsSuccess()) callback?.Invoke(true, LocalizationUtils.Get("MSG_LOGOUT_SUCCESS"));
            else callback?.Invoke(false, bro.GetMessage());
        });
    }

    public void WithdrawAccountCall(System.Action<bool, string> callback = null)
    {
        Backend.BMember.WithdrawAccount(bro =>
        {
            if (bro.IsSuccess()) callback?.Invoke(true, LocalizationUtils.Get("MSG_WITHDRAW_SUCCESS"));
            else callback?.Invoke(false, bro.GetMessage());
        });
    }

    [ContextMenu("Delete Guest Info")]
    public void DeleteGuestInfo()
    {
        Backend.BMember.DeleteGuestInfo();
        Debug.Log("로컬 게스트 정보를 삭제했습니다.");
    }
}