using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class GoogleAppsScriptTranslateAPI
{
    // 나중에 인스펙터나 생성자로 받을 URL 저장 변수
    private string webAppUrl;

    // GAS로 보낼 데이터 구조
    [System.Serializable]
    private class GASRequest
    {
        public string text;
        public string target;
        public string source;
    }

    // GAS에서 받을 데이터 구조
    [System.Serializable]
    private class GASResponse
    {
        public string translatedText;
    }

    private MonoBehaviour coroutineRunner;

    // 생성자
    public GoogleAppsScriptTranslateAPI(MonoBehaviour runner, string url)
    {
        coroutineRunner = runner;
        webAppUrl = url;
    }

    public void Translate(string text, string targetLang, Action<string> onSuccess, Action<string> onError)
    {
        coroutineRunner.StartCoroutine(TranslateCoroutine(text, targetLang, onSuccess, onError));
    }

    private IEnumerator TranslateCoroutine(string text, string targetLang, Action<string> onSuccess, Action<string> onError)
    {
        // 1. 요청 JSON 만들기
        GASRequest requestData = new GASRequest
        {
            text = text,
            target = targetLang, // 예: "ko", "en"
            source = ""          // 공백이면 구글이 알아서 감지함
        };

        string jsonData = JsonUtility.ToJson(requestData);

        // 2. 웹 요청 보내기 (POST 방식)
        using (UnityWebRequest request = new UnityWebRequest(webAppUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    // 3. 결과 받기
                    GASResponse response = JsonUtility.FromJson<GASResponse>(request.downloadHandler.text);
                    onSuccess?.Invoke(response.translatedText);
                }
                catch (Exception e)
                {
                    onError?.Invoke("JSON 파싱 실패: " + e.Message);
                }
            }
            else
            {
                // GAS 배포 설정(모든 사용자)이 잘못되면 302 리다이렉트나 401 에러가 날 수 있음
                onError?.Invoke($"통신 오류: {request.error} (배포 설정을 확인하세요)");
            }
        }
    }
}

// ===== ChatMessage 클래스 =====
[System.Serializable]
public class ChatMessage
{
    public string originalText;
    public string translatedText;
    public bool isTranslated;
    public bool hasEnglish;

    public ChatMessage(string text)
    {
        originalText = text;
        translatedText = "";
        isTranslated = false;
        hasEnglish = ContainsEnglish(text);
    }

    // 영어가 포함되어 있는지 확인
    // TODO: 영어 말고 다른 언어도 포함
    private bool ContainsEnglish(string text)
    {
        foreach (char c in text)
        {
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
            {
                return true;
            }
        }
        return false;
    }
}