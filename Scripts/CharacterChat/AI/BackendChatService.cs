using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;

using BackEnd;
using LitJson;

public class BackendChatService : IChatService
{
    private string provider;
    private string modelId;

    [System.Serializable]
    public class BackendMessage
    {
        public string role;
        public string content;

        public BackendMessage(string r, string c)
        {
            role = r;
            content = c;
        }
    }

    public BackendChatService(string provider, string modelId)
    {
        this.provider = provider;
        this.modelId = modelId;
    }

    public void Initialize()
    {
    }

    public async UniTask<string> SendChatAsync(List<Message> history, string systemPrompt)
    {
        // 1. Convert history to BackendMessage list
        List<BackendMessage> messages = new List<BackendMessage>();

        if (!string.IsNullOrEmpty(systemPrompt))
        {
            messages.Add(new BackendMessage("system", systemPrompt));
        }

        foreach (var msg in history)
        {
            if (msg.Role == Role.System) continue;
            messages.Add(new BackendMessage(msg.Role.ToString().ToLower(), msg.Content.ToString()));
        }

        // 2. Prepare Param
        Param param = new Param();
        param.Add("provider", provider);
        param.Add("model", modelId);
        param.Add("messages", messages);

        // 3. Call Backend Function
        var completionSource = new UniTaskCompletionSource<string>();

        // "AIChat" function name
        Backend.BFunc.InvokeFunction("AIChat", param, callback =>
        {
            if (callback.IsSuccess())
            {
                try
                {
                    JsonData json = callback.GetReturnValuetoJSON();
                    if (json != null)
                    {
                        if (json.Keys.Contains("response"))
                        {
                            string response = json["response"].ToString();
                            completionSource.TrySetResult(response);
                        }
                        else if (json.Keys.Contains("result"))
                        {
                            try
                            {
                                JsonData innerJson = null;
                                if (json["result"].IsObject)
                                {
                                    innerJson = json["result"];
                                }
                                else if (json["result"].IsString)
                                {
                                    var innerJsonString = ((string)json["result"]).Trim();

                                    // Check if it's double-serialized (starts with quote)
                                    // LitJson might not support parsing a root string, so we manually unescape
                                    if (innerJsonString.StartsWith("\"") && innerJsonString.EndsWith("\""))
                                    {
                                        innerJsonString = innerJsonString.Substring(1, innerJsonString.Length - 2);
                                        innerJsonString = innerJsonString.Replace("\\\"", "\"")
                                                                         .Replace("\\\\", "\\")
                                                                         .Replace("\\n", "\n")
                                                                         .Replace("\\r", "\r")
                                                                         .Replace("\\t", "\t");
                                    }

                                    innerJson = JsonMapper.ToObject(innerJsonString);
                                }

                                if (innerJson != null && innerJson.Keys.Contains("response"))
                                {
                                    string response = innerJson["response"].ToString();
                                    completionSource.TrySetResult(response);
                                }
                                else
                                {
                                    string logContent = json["result"].IsString ? (string)json["result"] : "Object";
                                    Debug.LogError($"AIChat Backend Error: Inner JSON invalid or missing 'response'. Content: {logContent}");
                                    completionSource.TrySetResult("");
                                }
                            }
                            catch (System.Exception ex)
                            {
                                string content = json["result"].IsString ? (string)json["result"] : "Object";
                                Debug.LogError($"AIChat Backend Error: Failed to parse inner JSON. {ex.Message} / Content: {content}");
                                completionSource.TrySetResult("");
                            }
                        }
                        else
                        {
                            // If response is empty or invalid structure
                            Debug.LogError($"AIChat Backend Error: Response format invalid. {callback}");
                            completionSource.TrySetResult("");
                        }
                    }
                }
                catch (System.Exception e)
                {
                    completionSource.TrySetException(e);
                }
            }
            else
            {
                Debug.LogError($"Backend Function Failed: {callback}");
                completionSource.TrySetException(new System.Exception($"Backend Function Error: {callback.GetMessage()}"));
            }
        });

        return await completionSource.Task;
    }
}
