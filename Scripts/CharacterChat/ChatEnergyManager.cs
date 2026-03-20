using System;
using UnityEngine;
using BackEnd;
using LitJson;

/// <summary>
/// 서버(Backend Function)에서 ChatEnergy를 안전하게 관리하는 매니저
/// 모든 검증/차감/추가는 서버에서 실행되어 클라이언트 변조 불가
/// </summary>
public static class ChatEnergyManager
{
    private static int _cachedBalance = 0;
    public static bool IsInitialized { get; private set; } = false;

    // 잔액 변경 이벤트 (UI 갱신용)
    public static event Action<int> OnBalanceChanged;

    // 캐시된 잔액 반환 (동기) - UI 표시용
    public static int GetCachedBalance() => _cachedBalance;

    /// <summary>
    /// 서버에서 현재 잔액 조회 (Backend Function)
    /// </summary>
    public static void LoadBalance(Action<bool, int> callback = null)
    {
        Param param = new Param();
        param.Add("action", "get");

        Backend.BFunc.InvokeFunction("ChatEnergy", param, bro =>
        {
            if (bro.IsSuccess())
            {
                try
                {
                    JsonData response = bro.GetReturnValuetoJSON();

                    // [Debug] 전체 응답 로그
                    Debug.Log($"[ChatEnergy] 서버 응답 전체: {response.ToJson()}");

                    // Parse nested result (Backend Function returns {"result": "{...}"} or triple encoded)
                    JsonData actualData = null;
                    if (response.Keys.Contains("result"))
                    {
                        if (response["result"].IsString)
                        {
                            string resultString = response["result"].ToString();

                            // [Fix] 트리플 인코딩 처리 ("\"{\\\"balance\\\":0}\"")
                            if (resultString.StartsWith("\"") && resultString.EndsWith("\""))
                            {
                                resultString = resultString.Substring(1, resultString.Length - 2);
                                resultString = resultString.Replace("\\\"", "\"")
                                                           .Replace("\\\\", ("\\"));
                            }

                            actualData = JsonMapper.ToObject(resultString);
                        }
                        else if (response["result"].IsObject)
                        {
                            actualData = response["result"];
                        }
                    }
                    else
                    {
                        actualData = response;
                    }

                    if (actualData == null)
                    {
                        Debug.LogError("[ChatEnergy] 응답 파싱 실패");
                        callback?.Invoke(false, 0);
                        return;
                    }

                    if (actualData.ContainsKey("error"))
                    {
                        Debug.LogError($"[ChatEnergy] 로드 오류: {actualData["error"]}");
                        callback?.Invoke(false, 0);
                        return;
                    }

                    int balance = int.Parse(actualData["balance"].ToString());
                    _cachedBalance = balance;
                    IsInitialized = true;
                    OnBalanceChanged?.Invoke(_cachedBalance);
                    Debug.Log($"[ChatEnergy] 로드 성공: {balance}");
                    callback?.Invoke(true, balance);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ChatEnergy] 파싱 오류: {e.Message}");
                    callback?.Invoke(false, 0);
                }
            }
            else
            {
                Debug.LogError($"[ChatEnergy] 함수 호출 실패: {bro}");
                callback?.Invoke(false, 0);
            }
        });
    }

    /// <summary>
    /// 에너지 추가 (보상 지급) - 서버에서 검증
    /// </summary>
    public static void AddEnergy(int amount, Action<bool, int> callback = null)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("[ChatEnergy] 추가량은 양수여야 합니다");
            callback?.Invoke(false, _cachedBalance);
            return;
        }

        Param param = new Param();
        param.Add("action", "add");
        param.Add("amount", amount);

        Backend.BFunc.InvokeFunction("ChatEnergy", param, bro =>
        {
            if (bro.IsSuccess())
            {
                try
                {
                    JsonData response = bro.GetReturnValuetoJSON();

                    // Parse nested result
                    // Parse nested result
                    JsonData actualData = null;
                    if (response.Keys.Contains("result"))
                    {
                        if (response["result"].IsString)
                        {
                            string resultString = response["result"].ToString();

                            // [Fix] 트리플 인코딩 처리
                            if (resultString.StartsWith("\"") && resultString.EndsWith("\""))
                            {
                                resultString = resultString.Substring(1, resultString.Length - 2);
                                resultString = resultString.Replace("\\\"", "\"")
                                                           .Replace("\\\\", ("\\"));
                            }

                            actualData = JsonMapper.ToObject(resultString);
                        }
                        else if (response["result"].IsObject)
                        {
                            actualData = response["result"];
                        }
                    }
                    else { actualData = response; }

                    if (actualData == null)
                    {
                        Debug.LogError("[ChatEnergy] 응답 파싱 실패");
                        callback?.Invoke(false, 0);
                        return;
                    }

                    if (actualData.ContainsKey("error"))
                    {
                        Debug.LogError($"[ChatEnergy] 추가 오류: {actualData["error"]}");
                        callback?.Invoke(false, _cachedBalance);
                        return;
                    }

                    int newBalance = int.Parse(actualData["balance"].ToString());
                    _cachedBalance = newBalance;
                    OnBalanceChanged?.Invoke(_cachedBalance);
                    Debug.Log($"[ChatEnergy] 추가 성공: +{amount} = {newBalance}");
                    callback?.Invoke(true, newBalance);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ChatEnergy] 파싱 오류: {e.Message}");
                    callback?.Invoke(false, _cachedBalance);
                }
            }
            else
            {
                Debug.LogError($"[ChatEnergy] 함수 호출 실패: {bro}");
                callback?.Invoke(false, _cachedBalance);
            }
        });
    }

    /// <summary>
    /// 에너지 사용 (채팅 비용 차감) - 서버에서 잔액 검증
    /// </summary>
    public static void UseEnergy(int amount, Action<bool, int> callback = null)
    {
        if (amount <= 0)
        {
            Debug.LogWarning("[ChatEnergy] 사용량은 양수여야 합니다");
            callback?.Invoke(false, _cachedBalance);
            return;
        }

        Param param = new Param();
        param.Add("action", "use");
        param.Add("amount", amount);

        Backend.BFunc.InvokeFunction("ChatEnergy", param, bro =>
        {
            if (bro.IsSuccess())
            {
                try
                {
                    JsonData response = bro.GetReturnValuetoJSON();

                    // Parse nested result
                    // Parse nested result
                    JsonData actualData = null;
                    if (response.Keys.Contains("result"))
                    {
                        if (response["result"].IsString)
                        {
                            string resultString = response["result"].ToString();

                            // [Fix] 트리플 인코딩 처리
                            if (resultString.StartsWith("\"") && resultString.EndsWith("\""))
                            {
                                resultString = resultString.Substring(1, resultString.Length - 2);
                                resultString = resultString.Replace("\\\"", "\"")
                                                           .Replace("\\\\", ("\\"));
                            }

                            actualData = JsonMapper.ToObject(resultString);
                        }
                        else if (response["result"].IsObject)
                        {
                            actualData = response["result"];
                        }
                    }
                    else { actualData = response; }

                    if (actualData == null)
                    {
                        Debug.LogError("[ChatEnergy] 응답 파싱 실패");
                        callback?.Invoke(false, 0);
                        return;
                    }

                    if (actualData.ContainsKey("error"))
                    {
                        string errorMsg = actualData["error"].ToString();
                        Debug.LogWarning($"[ChatEnergy] 사용 실패: {errorMsg}");

                        // 잔액 부족인 경우 서버 응답의 balance 반영
                        if (errorMsg.Contains("Insufficient") && actualData.ContainsKey("balance"))
                        {
                            _cachedBalance = int.Parse(actualData["balance"].ToString());
                            OnBalanceChanged?.Invoke(_cachedBalance);
                        }

                        callback?.Invoke(false, _cachedBalance);
                        return;
                    }

                    int newBalance = int.Parse(actualData["balance"].ToString());
                    _cachedBalance = newBalance;
                    OnBalanceChanged?.Invoke(_cachedBalance);
                    Debug.Log($"[ChatEnergy] 사용 성공: -{amount} = {newBalance}");
                    callback?.Invoke(true, newBalance);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ChatEnergy] 파싱 오류: {e.Message}");
                    callback?.Invoke(false, _cachedBalance);
                }
            }
            else
            {
                Debug.LogError($"[ChatEnergy] 함수 호출 실패: {bro}");
                callback?.Invoke(false, _cachedBalance);
            }
        });
    }

    /// <summary>
    /// 잔액 직접 설정 (마이그레이션용) - 서버에서 처리
    /// </summary>
    public static void SetBalance(int balance, Action<bool, int> callback = null)
    {
        // Add로 기존 잔액을 덮어쓰는 방식 (서버에서 현재 잔액 확인 후 차이만큼 추가)
        // 또는 별도 "set" action을 Backend Function에 추가할 수 있음
        LoadBalance((success, currentBalance) =>
        {
            if (!success)
            {
                callback?.Invoke(false, 0);
                return;
            }

            int diff = balance - currentBalance;
            if (diff > 0)
            {
                AddEnergy(diff, callback);
            }
            else if (diff < 0)
            {
                UseEnergy(-diff, callback);
            }
            else
            {
                callback?.Invoke(true, balance);
            }
        });
    }

    /// <summary>
    /// 기존 USER_DATA에서 마이그레이션 (한 번만 실행)
    /// </summary>
    public static void MigrateFromUserData(int legacyBalance, Action<bool> callback = null)
    {
        if (legacyBalance <= 0)
        {
            callback?.Invoke(true);
            return;
        }

        LoadBalance((success, currentBalance) =>
        {
            if (success && currentBalance == 0)
            {
                SetBalance(legacyBalance, (setSuccess, newBalance) =>
                {
                    if (setSuccess)
                    {
                        Debug.Log($"[ChatEnergy] 마이그레이션 완료: {legacyBalance} -> 서버");
                    }
                    callback?.Invoke(setSuccess);
                });
            }
            else
            {
                callback?.Invoke(true);
            }
        });
    }
}
