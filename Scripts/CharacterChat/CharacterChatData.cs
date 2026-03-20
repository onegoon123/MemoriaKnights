using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacter", menuName = "AI/Character Data")]
public class CharacterChatData : ScriptableObject
{
    public string characterName;
    [TextArea(5, 50)]
    public string systemPrompt;
    [TextArea(3, 10)]
    public string summaryPrompt; // 다른 캐릭터가 이 캐릭터를 인식할 때 사용할 요약 정보

    [System.Serializable]
    public struct Expression
    {
        public string expressionName;
        public Sprite expressionSprite;
    }

    public List<Expression> expressions = new List<Expression>();
}
