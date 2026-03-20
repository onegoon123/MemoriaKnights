using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class MainQuestEntry
{
    public string description;     // "적 3마리 처치"
    public QuestType type;         
    public int targetCount;        // 목표 횟수 (누적형)
    public int targetValue;        // 목표 값 (도달형 - ReachStage 등)
    
    [Header("Reward")]
    public string rewardItem = "Diamond"; 
    public int rewardAmount = 500;        
}

[System.Serializable]
public class SpecialQuestEntry
{
    [Tooltip("이 퀘스트 번호(Index)가 되면 생성 로직을 무시하고 이 퀘스트를 사용합니다. (0부터 시작)")]
    public int questIndex; 
    public MainQuestEntry questData;
}

[CreateAssetMenu(fileName = "MainQuestData", menuName = "Data/MainQuestData")]
public class MainQuestDataSO : ScriptableObject
{
    [Header("예외 처리할 퀘스트 목록")]
    public List<SpecialQuestEntry> specialQuests;
}