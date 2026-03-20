using System;

[System.Serializable]
public class ChatModelData
{
    public string modelName;
    public string modelInfo;
    public ModelType type;
    public string modelID;
    public int energyCost;
}

public enum ModelType
{
    GPT,
    Gemini,
    Claude
}
