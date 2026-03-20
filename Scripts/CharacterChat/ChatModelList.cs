using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ChatModelList", menuName = "AI/Chat Model List")]
public class ChatModelList : ScriptableObject
{
    public List<ChatModelData> models = new List<ChatModelData>
    {
        new ChatModelData { modelName = "Gemini 1.5 Flash", type = ModelType.Gemini, modelID = "gemini-1.5-flash", energyCost = 0 },
        new ChatModelData { modelName = "GPT-4o mini", type = ModelType.GPT, modelID = "gpt-4o-mini", energyCost = 2 },
        new ChatModelData { modelName = "Claude 3 Haiku", type = ModelType.Claude, modelID = "claude-3-haiku-20240307", energyCost = 3 },
        new ChatModelData { modelName = "Claude 3.5 Sonnet", type = ModelType.Claude, modelID = "claude-3-5-sonnet-20241022", energyCost = 15 },
        new ChatModelData { modelName = "Gemini 1.5 Pro", type = ModelType.Gemini, modelID = "gemini-1.5-pro", energyCost = 12 },
        new ChatModelData { modelName = "GPT-4o", type = ModelType.GPT, modelID = "gpt-4o", energyCost = 18 },
        new ChatModelData { modelName = "Claude 3 Opus", type = ModelType.Claude, modelID = "claude-3-opus-20240229", energyCost = 75 },
        new ChatModelData { modelName = "OpenAI o1-preview", type = ModelType.GPT, modelID = "o1-preview", energyCost = 100 }
    };
}
