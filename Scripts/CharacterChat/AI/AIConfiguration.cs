using UnityEngine;

[CreateAssetMenu(fileName = "AIConfiguration", menuName = "AI/AIConfiguration")]
public class AIConfiguration : ScriptableObject
{
    [Header("Gemini")]
    public string geminiApiKey;

    [Header("Claude")]
    public string claudeApiKey;
}
