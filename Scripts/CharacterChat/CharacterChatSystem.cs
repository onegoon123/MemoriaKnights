using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Text.RegularExpressions;
using Managers;
using System.Text;
using Utils;

public class CharacterChatSystem : MonoBehaviour
{
    [Header("AI")]


    [Header("Models")]
    public ChatModelList modelList; // Reference to the ScriptableObject

    [Header("Model Selection UI")]
    public Transform modelListRoot;      // Parent transform for the list items (e.g., Content of ScrollRect)
    public GameObject modelListItemPrefab; // Prefab with ModelListItem script
    public GameObject modelListPanel;    // The whole UI panel to toggle
    public Button modelListToggleButton; // Button to open/close the list
    public TextMeshProUGUI currentModelText; // Text to show current model Name

    private IChatService currentService;
    private ChatModelData currentModelData;
    // Client removed
    private string characterID = "";
    private CharacterChatData character; // 현재 대화 중인 캐릭터 데이터
    private List<Message> chatHistory = new List<Message>();    // 대화 내역

    public bool testMode = false;   // 테스트 모드 시 AI를 사용하지 않고 테스트 메세지만 대답
    private bool aiWait = false;

    [Header("UI")]
    public CanvasGroup pannel;
    public TMP_InputField inputField;       // 텍스트 입력창
    public TextMeshProUGUI affinityText;         // 호감도
    public TextMeshProUGUI changeText;   // 호감도 변경 사항
    public TextMeshProUGUI chatCountText;        // 채팅 횟수 표시
    public Button modeChangeButton;
    public Button closeButton;
    private bool isChatMode = false;

    [Header("Chat")]
    public GameObject chatObject;
    public ScrollRect chatScroll;
    public GameObject characterChatPrefab;
    public GameObject playerChatPrefab;

    [Header("Dialogue")]
    public GameObject dialogueObject;
    public TextMeshProUGUI dialogueText;
    public Image portraitImage; // 캐릭터 초상화 이미지

    void Start()
    {
        modeChangeButton.onClick.AddListener(ModeChange);
        closeButton.onClick.AddListener(UIOff);
        inputField.onSubmit.AddListener(SendChat);
        // 모바일 키보드 관련 설정: 네이티브 입력란 숨김 (채팅창 UI 직접 사용)
        inputField.shouldHideMobileInput = true;

        // Model Dropdown Setup Removed

        // 한영키 및 IME 입력 문제 해결
        Input.imeCompositionMode = IMECompositionMode.On;

        // Model List Toggle Setup
        if (modelListToggleButton != null && modelListPanel != null)
        {
            modelListToggleButton.onClick.AddListener(() =>
            {
                modelListPanel.SetActive(!modelListPanel.activeSelf);
            });
        }

        // UI 리스트 생성
        CreateModelListUI();

        // 일일 초기화 체크
        CheckDailyReset();
    }

    private void CheckDailyReset()
    {
        string today = System.DateTime.Now.ToString("yyyy-MM-dd");
        if (BackendGameData.userData.lastChatResetDate != today)
        {
            BackendGameData.userData.dailyFreeChatCount = 0;
            BackendGameData.userData.lastChatResetDate = today;
            BackendGameData.Instance.UpdateUserData();
            Debug.Log($"[Daily Reset] Free Chat Count Reset. Date: {today}");
        }
    }

    private void CreateModelListUI()
    {
        if (modelList == null || modelListRoot == null || modelListItemPrefab == null) return;

        // 기존 아이템 삭제 (초기화)
        foreach (Transform child in modelListRoot)
        {
            Destroy(child.gameObject);
        }

        // 리스트 생성
        foreach (var model in modelList.models)
        {
            GameObject obj = Instantiate(modelListItemPrefab, modelListRoot);
            if (obj.TryGetComponent(out ModelListItem item))
            {
                item.Setup(model, SetModel); // 클릭 시 SetModel 호출
            }
        }
    }

    // Public API to set model by ID
    public void SetModel(string modelID)
    {
        if (modelList == null) return;
        var model = modelList.models.FirstOrDefault(m => m.modelID == modelID);
        if (model != null)
        {
            ApplyModel(model);
        }
        else
        {
            Debug.LogError($"Model ID not found: {modelID}");
        }
    }

    // Public API to set model by Index
    public void SetModel(int index)
    {
        if (modelList == null || index < 0 || index >= modelList.models.Count) return;
        ApplyModel(modelList.models[index]);
    }

    // Internal logic to switch service
    private void ApplyModel(ChatModelData model)
    {
        currentModelData = model;
        Debug.Log($"[CharacterChatSystem] Model Switched to: {currentModelData.modelName} (ID: {currentModelData.modelID})");

        // Save Last Used Model
        PlayerPrefs.SetString("LastUsedModelID", currentModelData.modelID);
        PlayerPrefs.Save();

        // UI Update
        if (currentModelText != null)
        {
            currentModelText.text = currentModelData.modelName;
        }

        // Close list panel after selection (Optional UX)
        if (modelListPanel != null)
        {
            modelListPanel.SetActive(false);
        }

        switch (currentModelData.type)
        {
            case ModelType.GPT:
                currentService = new BackendChatService("openai", currentModelData.modelID);
                break;
            case ModelType.Gemini:
                currentService = new BackendChatService("gemini", currentModelData.modelID);
                break;
            case ModelType.Claude:
                currentService = new BackendChatService("claude", currentModelData.modelID);
                break;
        }
    }

    private void InitializeDefaultModel()
    {
        if (currentService != null) return; // Already set

        // Try Load Last Used Model
        string lastModelID = PlayerPrefs.GetString("LastUsedModelID", "");
        if (!string.IsNullOrEmpty(lastModelID))
        {
            var savedModel = modelList.models.FirstOrDefault(m => m.modelID == lastModelID);
            if (savedModel != null)
            {
                ApplyModel(savedModel);
                return;
            }
        }

        if (modelList != null && modelList.models.Count > 0)
        {
            SetModel(0); // Default to first model
        }
    }

    public void ChatStart(string characterID)
    {
        this.characterID = characterID;
        CharacterChatData chatData = Resources.Load<CharacterChatData>("CharacterChat/" + characterID);
        dialogueText.text = string.Empty;
        inputField.text = string.Empty;
        if (chatData != null)
        {
            character = chatData;

            // 페이드인 (검은 화면) -> API 초기화 -> 채팅 UI 켜기 -> 페이드아웃
            SceneTransitionManager.Instance.FadeIn(0.5f, () =>
            {
                ChatStartCoroutine();
            });
        }
    }

    private async void ChatStartCoroutine()
    {
        // 1. API 초기화 (렉 발생 가능 구간)
        // Initialize Models if not already
        if (currentService == null)
        {
            await System.Threading.Tasks.Task.Yield();
            InitializeDefaultModel();
        }

        StopLoading();
        aiWait = false;

        // 2. UI 설정
        UIOn();
        ClearHistory();     // UI 초기화
        chatHistory.Clear(); // 데이터 초기화 (혹시 UIOff가 안 불린 경우 대비)

        if (BackendGameData.userData.characters.ContainsKey(characterID))
        {
            affinityText.text = LocalizationUtils.Get("LABEL_AFFINITY") + BackendGameData.userData.characters[characterID].affinity;
        }
        else
        {
            affinityText.text = LocalizationUtils.Get("LABEL_AFFINITY") + "0";
        }
        portraitImage.sprite = character.expressions[0].expressionSprite;

        // 채팅 시작 알림 및 로그 갱신 차단
        ChatState.IsChatting = true;

        // 3. 화면 복귀 (페이드 아웃)
        SceneTransitionManager.Instance.FadeOut(0.5f);
    }

    private void UIOn()
    {
        SoundManager.Instance.SetVolumeSFX(0.1f);
        gameObject.SetActive(true);
        pannel.blocksRaycasts = true; // 터치 가능
        pannel.alpha = 0;
        pannel.DOFade(1, 0.5f).SetEase(Ease.OutQuad);
    }

    private void UIOff()
    {
        SoundManager.Instance.SetVolumeSFX(1.0f);
        ChatState.IsChatting = false; // 채팅 종료 알림
        SummarizeChat();
        pannel.blocksRaycasts = false; // 터치 차단
        pannel.DOFade(0, 0.5f).SetEase(Ease.OutQuad).OnComplete(() => gameObject.SetActive(false));
        UI_CharacterDetail.Instance.HeroUpdate();
    }

    public string BuildPrompt()
    {
        ChatState.StateUpdate();
        var userData = BackendGameData.userData;
        StringBuilder prompt = new();

        // 0. 안전성 검사
        if (!userData.characters.ContainsKey(characterID))
        {
            Debug.LogError("보유하지 않은 캐릭터와 채팅을 시작했습니다.");
            return string.Empty;
        }

        int affinity = userData.characters[characterID].affinity;

        // ==========================================
        // 1. 시스템 지시 (역할 및 출력 규칙)
        // ==========================================
        prompt.AppendLine("### System Instruction ###");
        prompt.AppendLine("- You are acting as the character defined below.");
        prompt.AppendLine("- The USER is the player/protagonist.");
        prompt.AppendLine("- KEEP IT SHORT. Max 1-2 sentences. Less than 50 words.");

        prompt.AppendLine("[IMMERSION RULE: CRITICAL]");
        prompt.AppendLine("- NEVER mention game terms like 'Affinity', 'Level', 'System', 'Stat', 'User', 'AI', 'Prompt'.");
        prompt.AppendLine("- NEVER say things like 'My affinity for you is high' or 'I checked the party list'.");
        prompt.AppendLine("- Act 100% naturally as a person living in this fantasy world.");
        prompt.AppendLine("- Stay in character at all times. Do not break the fourth wall.");
        prompt.AppendLine();

        // ==========================================
        // 2. 캐릭터 페르소나 (하이브리드: 신원 + 말투 + 예시)
        // ==========================================
        prompt.AppendLine("### Character Persona ###");
        prompt.AppendLine(character.systemPrompt);
        prompt.AppendLine();

        // ==========================================
        // 3. 세계관 컨텍스트 (시간, 장소, 파티, 장비)
        // ==========================================
        prompt.AppendLine("### World Context ###");
        // [시간 및 부재]
        prompt.AppendLine($"[Current Time]: {System.DateTime.Now:yyyy-MM-dd HH:mm}");
        string lastLogout = BackendGameData.Instance.lastLogoutTime;
        if (!string.IsNullOrEmpty(lastLogout) && System.DateTime.TryParse(lastLogout, out System.DateTime lastTime))
        {
            System.TimeSpan absence = System.DateTime.UtcNow - lastTime.ToUniversalTime();
            if (absence.TotalHours > 1)
                prompt.AppendLine($"[Time since last meeting]: {absence.TotalHours:F1} hours.");
        }

        // [플레이어 상태]
        prompt.AppendLine($"[Player Info]: Level {ChatState.level}, Current Stage {ChatState.currentStage}");

        // [파티 및 장비]
        prompt.Append(GetPartyContext());
        prompt.Append(GetEquipmentContext());

        // [장기 기억]
        string memory = userData.characters[characterID].summary;
        if (!string.IsNullOrEmpty(memory) && !memory.Equals("None"))
        {
            prompt.AppendLine("[Long-term Memory (Past conversations)]");
            prompt.AppendLine(memory);
        }

        // 2. 최근 로그 주입 및 반응 지시 (최대 10개)
        var recentLogs = ChatState.GetRecentLogs(10);
        if (recentLogs != null && recentLogs.Count > 0)
        {
            prompt.AppendLine("[Recent Events (Things that just happened)]");
            foreach (var log in recentLogs)
            {
                prompt.AppendLine($"- {log.log} (Time: {log.timestamp})");
            }
            prompt.AppendLine("Reference these events naturally if they are relevant to the conversation context.");
        }

        prompt.AppendLine();

        // ==========================================
        // 4. 호감도 및 감정 프로토콜 (규칙)
        // ==========================================
        prompt.AppendLine("### Output Protocol (Affinity & Emotion) ###");

        // 표정 태그
        string expressionTags = "";
        if (character.expressions != null && character.expressions.Count > 0)
            expressionTags = "<" + string.Join(">, <", character.expressions.Select(e => e.expressionName)) + ">";

        if (!string.IsNullOrEmpty(expressionTags))
            prompt.AppendLine($"1. End your response with ONE emotion tag: ({expressionTags})");

        // 호감도 로직
        prompt.AppendLine($"[Current Affinity]: {affinity}");
        prompt.AppendLine($"[Affinity Evaluation Required]");
        prompt.AppendLine("2. Evaluate affinity impact (-10 to +10) strictly based on:");
        prompt.AppendLine("   - Simple Greeting/Agreement: +1");
        prompt.AppendLine("   - Compliment/Consolation/Interest: +3 to +5");
        prompt.AppendLine("   - Perfect Gift/Deep Emotional Bonding/Saving Life: +6 to +10");
        prompt.AppendLine("   - Rude/Insult/Betrayal: -5 to -10");
        prompt.AppendLine("3. IF changed, append '<Affinity+X>' or '<Affinity-X>' at the end.");

        prompt.AppendLine("### RESPONSE FORMAT ###");
        prompt.AppendLine("[Dialogue Content] [Emotion Tag] [Affinity Tag] [Action/Stat Tag]");
        prompt.AppendLine("Example: \"Thank you! I love it.\" <happy> <Affinity+3> <Action=Jump>");

        if (affinity <= -10)
        {
            prompt.AppendLine("   [RELATIONSHIP: ENEMY] You despise the user. Be aggressive, rude, and refuse to cooperate. IGNORE your normal politeness.");
        }
        else if (affinity < 0)
        {
            prompt.AppendLine("   [RELATIONSHIP: HOSTILE] You dislike the user. Be cold, sarcastic, and short-tempered.");
        }
        else if (affinity <= 20)
        {
            prompt.AppendLine("   [RELATIONSHIP: STRANGER] You don't know the user well. Be polite, formal, and distant.");
        }
        else if (affinity < 50)
        {
            prompt.AppendLine("   [RELATIONSHIP: ACQUAINTANCE] You know the user. Be friendly but maintain boundaries.");
        }
        else if (affinity < 80)
        {
            prompt.AppendLine("   [RELATIONSHIP: CLOSE FRIEND] You trust the user. Be casual, warm, and comfortable.");
        }
        else if (affinity < 100)
        {
            prompt.AppendLine("   [RELATIONSHIP: LOVER] You love the user deeply. Be affectionate, caring, and sweet.");
        }
        else
        {
            prompt.AppendLine("   [RELATIONSHIP: SOULMATE] You are completely devoted to the user. Express unwavering love and loyalty.");
        }

        // 4-1. 고백/로맨스 반응 제어 (중요: 낮은 호감도에서 고백 거절)
        prompt.AppendLine("[Protocol for Romantic Advances]");
        if (affinity < 0)
        {
            prompt.AppendLine("   - If user flirts or confesses: React with DISGUST or ANGER. You hate them.");
            prompt.AppendLine("   - NEVER use <Heart> effect or <love>/<shy> tags.");
        }
        else if (affinity < 40)
        {
            prompt.AppendLine("   - If user flirts or confesses: You are NOT interested. REJECT them firmly or treat it as a weird joke.");
            prompt.AppendLine("   - Do NOT accept their feelings. Do NOT use <Heart> effect.");
        }
        else if (affinity < 80)
        {
            prompt.AppendLine("   - If user confesses: You are surprised/flustered but hesitant. You value the friendship too much to risk it yet, or you are just not sure.");
        }
        else
        {
            prompt.AppendLine("   - If user confesses: You may accept their feelings happily.");
        }

        // 보너스 스탯 제어
        prompt.AppendLine($"[Bonus Stat Request]: Current Bonus is {userData.characters[characterID].bonusStat}");
        prompt.AppendLine("5. If user asks for 'Attack/Offense', append '<Stat=Atk>'.");
        prompt.AppendLine("6. If user asks for 'Defense/Protection', append '<Stat=Def>'.");
        prompt.AppendLine("7. If user asks for 'Speed/Aspd', append '<Stat=Aspd>'.");

        // 액션 및 이펙트
        prompt.AppendLine("8. You can use Action/Effect tags (Choose ONLY from the list below):");
        prompt.AppendLine("   [Actions]: Shake, Jump, Left, Right, Punch");
        prompt.AppendLine("   [Effects]: Sweat, Angry, Heart");
        prompt.AppendLine("   IMPORTANT: Do NOT invent new actions. Use format <Action=Shake>, <Effect=Heart>.");

        // 질투 시스템 (조건부)
        if (affinity >= 50)
        {
            prompt.AppendLine();
            prompt.AppendLine("[Jealousy Protocol]");
            prompt.AppendLine("9. Be aware of other [Party Members] around you.");
            prompt.AppendLine("   - If another member seems close to the user, express jealousy naturally.");
            prompt.AppendLine("   - Show possessiveness or insecurity based on your personality (e.g. 'Why do you only look at her?', 'Am I not enough?').");
            prompt.AppendLine("   - Do NOT say 'Because her affinity is high'. Just react to their presence.");
        }

        string userLanguage = Application.systemLanguage.ToString();
        prompt.AppendLine($"IMPORTANT: You MUST respond in {userLanguage}.");

        Debug.Log(prompt.ToString());
        return prompt.ToString();
    }

    // 유저가 전송 버튼을 누르면 호출될 함수
    public void SendChat(string text)
    {
        if (aiWait || text == string.Empty) return;

        // 횟수 체크
        if (!CanChat())
        {
            if (currentModelData != null && currentModelData.energyCost == 0)
            {
                // 무료 횟수 소진 시 팝업
                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_DAILY_CHAT_LIMIT"), null);
            }
            else
            {
                ShowChargePopup();
            }
            return;
        }

        // [Changed] 에너지 차감은 AI 응답 성공 후로 이동 (ProcessAIResponse)
        // ConsumeChatCount();

        inputField.text = string.Empty;

        // 유저 메시지 추가
        chatHistory.Add(new Message(Role.User, text));
        AddHistory(true, text);

        // API 요청 생성
        RequestChat();
    }

    // 유저가 전송 버튼을 누르면 호출될 함수
    public void SendChat()
    {
        SendChat(inputField.text);
    }

    public void SendExample(string text)
    {
        SendChat(LocalizationUtils.Get(text));
    }

    public async void RequestChat()
    {
        if (testMode == true)
        {
            ProcessAIResponse("테스트");
            UpdateAffinity(1);
            return;
        }

        // 로딩 시작
        StartLoading();

        // [시스템 프롬프트 갱신]
        // 호감도, 시간, 파티 상태 등 최신 정보를 프롬프트에 반영하기 위해 시스템 메시지 갱신
        if (chatHistory.Count > 0 && chatHistory[0].Role == Role.System)
        {
            chatHistory[0] = new Message(Role.System, BuildPrompt());
        }

        // API 요청 생성
        // var request = new ChatRequest(chatHistory, model: "gpt-4o-mini-2024-07-18");
        aiWait = true;

        try
        {
            if (currentService == null)
            {
                Debug.LogError("Chat Service is not initialized!");
                aiWait = false;
                StopLoading();
                return;
            }

            // Use abstract service
            string aiResponse = await currentService.SendChatAsync(chatHistory, BuildPrompt());

            // UI 업데이트
            if (!string.IsNullOrEmpty(aiResponse))
            {
                ProcessAIResponse(aiResponse);
            }
            else
            {
                Debug.LogError("AI Response is empty (Server Error or Timeout).");
                StopLoading();
                aiWait = false;
                AddHistory(false, "[System Notice]\n서버 응답이 늦어지고 있습니다.\n잠시 후 다시 시도해주세요.\n(Server Timeout)");
                // 마지막 유저 메시지 삭제(선택사항) - 다시 입력하게 유도하려면 유지하는 게 나음
            }
            aiWait = false;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"에러 발생: {e.Message}");
            aiWait = false;
            StopLoading();

            string errorMsg = e.Message;
            if (errorMsg.Contains("Timedout") || errorMsg.Contains("timeout"))
            {
                errorMsg = "AI 모델이 응답하지 않습니다. (시간 초과)\n잠시 후 다시 시도해주세요.";
            }

            AddHistory(false, $"[System Error]\n{errorMsg}"); // 유저에게 에러 알림
        }
    }

    // AI 답변을 받으면 호출될 함수
    // AI 답변을 받으면 호출될 함수
    private void ProcessAIResponse(string fullText)
    {
        Debug.Log($"[ProcessAIResponse Raw] {fullText}");
        StopLoading();

        // [Changed] AI 응답 성공 시 에너지 차감
        ConsumeChatCount();

        string dialogue = fullText;
        string emotionTag = "보통"; // Default logic needs checking, likely "Normal" or specific char def

        // 1. 감정 태그 처리 (<감정> 또는 /감정 형식 모두 인식)
        // <Tag> 형식
        string pattern1 = @"<(?!Affinity|Stat|Action|Effect)\s*(\w+)\s*>";
        var emotionRegex1 = new Regex(pattern1, RegexOptions.IgnoreCase);
        var emotionMatches1 = emotionRegex1.Matches(fullText);

        foreach (Match match in emotionMatches1)
        {
            if (match.Success)
            {
                emotionTag = match.Groups[1].Value; // 마지막 태그가 최종 표정이 됨
                dialogue = dialogue.Replace(match.Value, ""); // 텍스트에서 태그 제거
            }
        }

        // /Tag 형식 (Fallback for legacy or AI creativity)
        string pattern2 = @"/(?!Action|Effect|Stat)(\w+)(?=\s|$|[^=])";
        var emotionRegex2 = new Regex(pattern2, RegexOptions.IgnoreCase);
        var emotionMatches2 = emotionRegex2.Matches(dialogue);

        foreach (Match match in emotionMatches2)
        {
            if (match.Success)
            {
                emotionTag = match.Groups[1].Value; // 마지막 태그가 최종 표정
                dialogue = dialogue.Replace(match.Value, ""); // 제거
            }
        }

        Debug.Log("[표정 처리 후] " + dialogue);
        // 호감도 태그 처리 (<Affinity+1>, <Affinity-2> 등)
        dialogue = ProcessAffinityTag(dialogue);
        Debug.Log("[호감도 처리 후] " + dialogue);

        // 스탯 변경 태그 처리 (<Stat=Atk> 등)
        dialogue = ProcessStatTag(dialogue);
        Debug.Log("[스탯 처리 후] " + dialogue);

        // 액션 및 이펙트 태그 처리 (<Action=...>, <Effect=...>)
        dialogue = ProcessActionTag(dialogue);
        dialogue = ProcessEffectTag(dialogue);
        Debug.Log("[액션 처리 후] " + dialogue);

        // 남은 태그 잔재 제거 (처리가 안 된 예약어 태그들 강제 삭제)
        dialogue = Regex.Replace(dialogue, @"<(Affinity|Stat|Action|Effect)[^>]*>", "", RegexOptions.IgnoreCase);

        // 최종 괄호 제거 및 공백 정리
        dialogue = dialogue.Replace("<", "").Replace(">", "").Trim();

        // 2. 표정 변경 실행
        ChangeExpression(emotionTag);

        // 3. 텍스트 표시
        chatHistory.Add(new Message(Role.Assistant, fullText)); // 히스토리에는 원본 저장 (AI 기억용)
        AddHistory(false, dialogue); // UI에는 정제된 텍스트 표시
        dialogueText.text = string.Empty;
        dialogueText.DOText(dialogue, 0.5f);
    }

    private string ProcessAffinityTag(string text)
    {
        string processedText = text;
        // 호감도 태그 추출 (예: <Affinity+3>, <Affinity - 1>) - 공백/대소문자 허용
        var affinityRegex = new Regex(@"<Affinity\s*([+-]?\d+)\s*>", RegexOptions.IgnoreCase);
        var affinityMatches = affinityRegex.Matches(text);
        foreach (Match match in affinityMatches)
        {
            if (match.Success && int.TryParse(match.Groups[1].Value, out int change))
            {
                UpdateAffinity(change);
                processedText = processedText.Replace(match.Value, "");
            }
        }
        return processedText;
    }

    private string ProcessStatTag(string text)
    {
        string processedText = text;
        // <Stat=Atk> 또는 <Stat:Atk> 허용
        string pattern = @"<Stat\s*[=:]\s*(\w+)\s*>";
        Match match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
        if (match.Success)
        {
            string newStat = match.Groups[1].Value;
            if (newStat == "Atk" || newStat == "Def" || newStat == "Aspd")
            {
                if (BackendGameData.userData.characters.ContainsKey(characterID))
                {
                    BackendGameData.userData.characters[characterID].bonusStat = newStat;
                    Debug.Log($"보너스 스탯 변경: {newStat}");

                    // UI 갱신 표시 (선택사항)
                    changeText.DOKill();
                    changeText.rectTransform.DOKill();
                    changeText.text = $"보너스 스탯 변경: {newStat}";
                    changeText.color = new Color(0, 1, 1, 0); // Cyan with alpha 0
                    changeText.rectTransform.localPosition = Vector3.zero;
                    changeText.DOFade(1, .5f).OnComplete(() =>
                    {
                        changeText.DOFade(0, 1.5f).SetEase(Ease.InExpo);
                    });
                    changeText.rectTransform.DOLocalMoveY(30, 1);
                }
            }
            processedText = processedText.Replace(match.Value, "");
        }
        return processedText;
    }

    private string ProcessActionTag(string text)
    {
        string processedText = text;
        // <Action=Shake> 또는 <Action:Shake> 허용
        string pattern = @"<Action\s*[=:]\s*(\w+)\s*>";
        var matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase);
        foreach (Match match in matches)
        {
            if (match.Success)
            {
                string action = match.Groups[1].Value;
                DoAction(action);
                processedText = processedText.Replace(match.Value, "");
            }
        }
        return processedText;
    }

    private string ProcessEffectTag(string text)
    {
        string processedText = text;
        // <Effect=Heart> 또는 <Effect:Heart> 허용
        string pattern = @"<Effect\s*[=:]\s*(\w+)\s*>";
        var matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase);
        foreach (Match match in matches)
        {
            if (match.Success)
            {
                string effect = match.Groups[1].Value;
                ShowEffect(effect);
                processedText = processedText.Replace(match.Value, "");
            }
        }

        // Fallback: Remove old slash tags if they slip through
        var slashMatches = Regex.Matches(processedText, @"/(Action|Effect|Stat)=(\w+)");
        foreach (Match match in slashMatches)
        {
            // Optionally process or just clean
            processedText = processedText.Replace(match.Value, "");
        }

        return processedText;
    }

    private void DoAction(string action)
    {
        portraitImage.transform.DOKill(true); // 기존 트윈 즉시 완료

        switch (action)
        {
            case "Shake":
                portraitImage.transform.DOShakePosition(0.5f, 30, 20);
                break;
            case "Jump":
                portraitImage.transform.DOLocalJump(portraitImage.transform.localPosition, 50, 1, 0.5f);
                break;
            case "Left":
                portraitImage.transform.DOLocalMoveX(portraitImage.transform.localPosition.x - 50, 0.5f).SetEase(Ease.OutQuad).OnComplete(() => portraitImage.transform.DOLocalMoveX(0, 0.5f).SetDelay(1f));
                break;
            case "Right":
                portraitImage.transform.DOLocalMoveX(portraitImage.transform.localPosition.x + 50, 0.5f).SetEase(Ease.OutQuad).OnComplete(() => portraitImage.transform.DOLocalMoveX(0, 0.5f).SetDelay(1f));
                break;
            case "Punch":
                portraitImage.transform.DOPunchScale(Vector3.one * 0.2f, 0.3f, 10, 1);
                break;
        }
    }

    private void ShowEffect(string effect)
    {
        // 파티클 시스템 또는 이미지 프리팹 로드 및 재생
        // 여기서는 임시로 로그만 남김. 실제 구현 시 Resources.Load 등으로 프리팹 인스턴스화
        Debug.Log($"[Effect] {effect}");

        // 예시: 리소스 폴더에 Effects/Sweat, Effects/Angry 등이 있다고 가정
        string path = $"Effects/{effect}";
        GameObject prefab = Resources.Load<GameObject>(path);
        if (prefab != null)
        {
            GameObject go = Instantiate(prefab, portraitImage.transform); // 초상화 자식으로 생성
            //go.transform.localPosition = Vector3.zero; // 위치 조정
            Destroy(go, 5f); // 2초 후 삭제
        }
        else
        {
            Debug.LogWarning($"이펙트 리소스를 찾을 수 없습니다: {path}");
        }
    }

    private void UpdateAffinity(int change)
    {
        if (change == 0) return;
        string charName = character.characterName;
        int currentAffinity = 0;

        // 기존 호감도 가져오기
        if (BackendGameData.userData.characters.ContainsKey(characterID))
        {
            currentAffinity = BackendGameData.userData.characters[characterID].affinity;
        }

        // 호감도 갱신
        int newAffinity = Mathf.Clamp(currentAffinity + change, -20, 100);

        if (BackendGameData.userData.characters.ContainsKey(characterID))
        {
            BackendGameData.userData.characters[characterID].affinity = newAffinity;
        }

        affinityText.text = LocalizationUtils.Get("LABEL_AFFINITY") + newAffinity;

        // UI 애니메이션
        changeText.DOKill();
        changeText.rectTransform.DOKill();
        changeText.text = LocalizationUtils.Get("LABEL_AFFINITY") + string.Format("{0:+0;-0}", change);
        changeText.color = change > 0 ? new Color(0, 1, 0, 0) : new Color(1, 0, 0, 0);
        changeText.DOFade(1, .5f).OnComplete(() =>
        {
            changeText.DOFade(0, 1.5f).SetEase(Ease.InExpo);
        });
        changeText.rectTransform.localPosition = Vector3.zero;
        changeText.rectTransform.DOLocalMoveY(30, 1);

        Debug.Log($"[Affinity Update] {charName}: {currentAffinity} -> {newAffinity} (Change: {change})");
    }


    private void ChangeExpression(string tag)
    {
        // 태그에서 '/' 제거 (예: "/웃음" -> "웃음")
        string expName = tag.Replace("/", "").Trim();

        // 1. 기본 표정 처리 (보통인 경우) - 이미지가 필요하면 데이터에 "보통"도 추가 권장
        // 만약 "보통" 표정이 따로 정의되어 있다면 리스트에서 검색될 것임.

        // 2. 리스트에서 검색
        if (character.expressions != null)
        {
            var expression = character.expressions.Find(x => x.expressionName == expName);

            // 구조체는 null 체크 불가, 이름으로 확인
            if (!string.IsNullOrEmpty(expression.expressionName))
            {
                if (portraitImage != null && expression.expressionSprite != null)
                {
                    portraitImage.sprite = expression.expressionSprite;
                    // portraitImage.SetNativeSize(); // 필요시 사이즈 조정
                }
                Debug.Log($"표정 변경: {expName}");
                return;
            }

            if (character.expressions.Count != 0)
            {
                portraitImage.sprite = character.expressions[0].expressionSprite;
                Debug.Log($"표정 변경: {character.expressions[0].expressionName}");
            }
            return;
        }

        Debug.LogWarning($"표정을 찾을 수 없음: {tag}");
    }

    private Tween scrollTween;
    private void AddHistory(bool isPlayer, string text)
    {
        GameObject historyObj = Instantiate(isPlayer ? playerChatPrefab : characterChatPrefab, chatScroll.content);
        var textField = historyObj.transform.GetChild(0).GetChild(0).GetComponent<TextMeshProUGUI>();
        textField.text = text;

        // 신고 기능 추가 (AI 메시지인 경우)
        if (!isPlayer)
        {
            Button btn = historyObj.GetComponentInChildren<Button>();
            if (btn == null)
            {
                // 말풍선 자체에 버튼 컴포넌트 추가 (혹은 이미지가 있는 자식에)
                var bubble = historyObj.transform.GetChild(0);
                btn = bubble.gameObject.GetComponent<Button>();
                if (btn == null) btn = bubble.gameObject.AddComponent<Button>();
            }

            btn.onClick.AddListener(() =>
            {
                CommonPopupUI.Instance.ShowNotice(LocalizationUtils.Get("TITLE_REPORT"), LocalizationUtils.Get("MSG_REPORT_CONFIRM"), () =>
                {
                    // 신고 처리
                    BackendGameData.Instance.SendReportLog(characterID, text, "User Report", (success) =>
                    {
                        if (success)
                        {
                            textField.text = LocalizationUtils.Get("MSG_CHAT_HIDDEN");
                            CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_REPORT_SUCCESS"), null);
                        }
                        else
                        {
                            CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_REPORT_FAIL"), null);
                        }
                    });
                }, null);
            });
        }

        // 트윈이 재생중이면 return
        if (scrollTween != null && scrollTween.IsActive()) return;

        scrollTween = DOTween.To(() => chatScroll.verticalNormalizedPosition,
                   x => chatScroll.verticalNormalizedPosition = x,
                   0f, 0.5f).SetEase(Ease.OutCubic);
    }

    private void ClearHistory()
    {
        foreach (Transform t in chatScroll.content) Destroy(t.gameObject);
    }

    public static bool IsSummarizing = false;

    private async void SummarizeChat()
    {
        if (chatHistory.Count <= 1) return;

        IsSummarizing = true;

        var conversationLog = string.Join("\n", chatHistory.Where(m => m.Role != Role.System).Select(m => $"{m.Role}: {m.Content}"));

        string currentMemory = "";
        if (BackendGameData.userData.characters.ContainsKey(characterID))
            currentMemory = BackendGameData.userData.characters[characterID].summary;

        string prompt = "You are a memory manager. Update the 'Current Memory' based on the 'New Conversation'.\n" +
                        "1. Incorporate new important facts (names, preferences, events) into the memory.\n" +
                        "2. Keep the summary concise.\n" +
                        "3. Do not lose existing important information unless it contradicts the new info.\n\n" +
                        $"[Current Memory]\n{currentMemory}\n\n" +
                        $"[New Conversation]\n{conversationLog}";

        // Use Gemini Pro for cost-effective summarization via Backend
        var summarizer = new BackendChatService("gemini", "gemini-2.0-flash-lite");
        var messages = new List<Message> { new Message(Role.User, prompt) };

        try
        {
            // System prompt is empty here as the instruction is in the user message
            string newMemory = await summarizer.SendChatAsync(messages, "");

            if (BackendGameData.userData.characters.ContainsKey(characterID))
            {
                BackendGameData.userData.characters[characterID].summary = newMemory;
                // BackendGameData.Instance.GameDataUpdate(); // [Optimizing] AutoSave로 이관 (채팅 종료 시에도 안 함)
                Debug.Log($"Memory Updated (Gemini Flash): {newMemory}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Summary Error: {e.Message}");
        }
        finally
        {
            IsSummarizing = false;
        }
    }

    private string GetPartyContext()
    {
        string context = "";
        var userData = BackendGameData.userData;

        if (userData.formation == null) return "";

        List<string> members = new List<string>();

        for (int i = 0; i < userData.formation.Count; i++)
        {
            string memberID = userData.formation[i];
            if (memberID == "None" || memberID == characterID) continue;

            if (userData.characters.ContainsKey(memberID))
            {
                var memberData = userData.characters[memberID];
                string personality = "A companion.";

                // 프롬프트 요약을 위해 정적 데이터 로드 시도
                CharacterChatData chatData = Resources.Load<CharacterChatData>("CharacterChat/" + memberID);
                if (chatData != null)
                {
                    // 1순위: summaryPrompt 사용
                    if (!string.IsNullOrEmpty(chatData.summaryPrompt))
                    {
                        personality = chatData.summaryPrompt;
                    }
                    // 2순위: systemPrompt의 일부 사용
                    else if (!string.IsNullOrEmpty(chatData.systemPrompt))
                    {
                        int dotIndex = chatData.systemPrompt.IndexOf('.');
                        if (dotIndex > 0 && dotIndex < 100)
                            personality = chatData.systemPrompt.Substring(0, dotIndex + 1);
                        else if (chatData.systemPrompt.Length > 50)
                            personality = chatData.systemPrompt.Substring(0, 50) + "...";
                        else
                            personality = chatData.systemPrompt;
                    }
                }

                members.Add($"- {memberID} (Level {memberData.level}, Affinity {memberData.affinity}): {personality}");
            }
        }

        if (members.Count > 0)
        {
            context += "[Party Members (People currently with us)]\n";
            context += string.Join("\n", members) + "\n\n";
        }

        return context;
    }

    private string GetEquipmentContext()
    {
        var userData = BackendGameData.userData;
        if (!userData.characters.ContainsKey(characterID)) return "";

        string weaponID = userData.characters[characterID].weapon;
        if (weaponID == "None" || string.IsNullOrEmpty(weaponID))
            return "[Equipment]\n- Weapon: None (Bare hands)\n\n";

        if (DataTable.Weapons.ContainsKey(weaponID))
        {
            var weapon = DataTable.Weapons[weaponID];
            // 형식: 무기 이름 (등급, 스탯)
            return $"[Equipment]\n- Weapon: {weapon.name} (Rarity: {weapon.rarity} Stars, Base ATK: {weapon.atkBase})\n\n";
        }

        return $"[Equipment]\n- Weapon: {weaponID} (Unknown details)\n\n";
    }

    public void ModeChange()
    {
        isChatMode = !isChatMode;

        if (isChatMode)
        {
            chatScroll.gameObject.SetActive(true);
            dialogueObject.SetActive(false);
        }
        else
        {
            chatScroll.gameObject.SetActive(false);
            dialogueObject.SetActive(true);
        }

    }

    [ContextMenu("SetAffinity100")]
    public void SetAffinity100()
    {
        BackendGameData.userData.characters[characterID].affinity = 100;
        affinityText.text = LocalizationUtils.Get("LABEL_AFFINITY") + 100;
    }
    [ContextMenu("SetAffinity-20")]
    public void SetAffinitym20()
    {
        BackendGameData.userData.characters[characterID].affinity = -20;
        affinityText.text = LocalizationUtils.Get("LABEL_AFFINITY") + "-20";
    }
    [ContextMenu("SetAffinity50")]
    public void SetAffinity50()
    {
        BackendGameData.userData.characters[characterID].affinity = 50;
        affinityText.text = LocalizationUtils.Get("LABEL_AFFINITY") + 50;
    }

    private Coroutine loadingCoroutine;

    private void StartLoading()
    {
        if (loadingCoroutine != null) StopCoroutine(loadingCoroutine);
        loadingCoroutine = StartCoroutine(LoadingRoutine());
    }

    private void StopLoading()
    {
        if (loadingCoroutine != null)
        {
            StopCoroutine(loadingCoroutine);
            loadingCoroutine = null;
        }
        inputField.text = "";
        inputField.readOnly = false;
    }

    private IEnumerator LoadingRoutine()
    {
        inputField.readOnly = true;
        WaitForSeconds wait = new WaitForSeconds(0.5f);
        string[] dots = { ".", "..", "..." };
        int index = 0;

        while (true)
        {
            inputField.text = dots[index % dots.Length];
            index++;
            yield return wait;
        }
    }

    // --- Chat Limit Logic ---

    private bool CanChat()
    {
        // 모델 정보가 없으면 기본 유료 체크
        if (currentModelData == null) return ChatEnergyManager.GetCachedBalance() > 0;

        // 무료 모델인 경우
        if (currentModelData.energyCost == 0)
        {
            return BackendGameData.userData.dailyFreeChatCount < 10;
        }

        // 유료 모델인 경우 - 서버 잔액 기준
        return ChatEnergyManager.GetCachedBalance() >= currentModelData.energyCost;
    }

    private void ConsumeChatCount()
    {
        int cost = currentModelData != null ? currentModelData.energyCost : 1;

        // 무료 모델
        if (currentModelData != null && currentModelData.energyCost == 0)
        {
            BackendGameData.userData.dailyFreeChatCount++;
            Debug.Log($"무료 채팅 사용: {BackendGameData.userData.dailyFreeChatCount}/10");
        }
        // 유료 모델 - 서버에서 차감
        else
        {
            if (cost == 0) return;

            ChatEnergyManager.UseEnergy(cost, (success, newBalance) =>
            {
                if (success)
                {
                    BackendGameData.userData.chatEnergy = newBalance; // UI 동기화
                    Debug.Log($"[ChatEnergy] 서버 차감 성공: {newBalance}");
                }
                else
                {
                    Debug.LogError("[ChatEnergy] 서버 차감 실패");
                }
            });
        }
    }

    private void ShowChargePopup()
    {
        // 0원이면 팝업 안 띄움 (로직상 CanChat에서 걸러지므로 여기 올 일은 없음)
        if (currentModelData != null && currentModelData.energyCost == 0) return;

        BattleUIManager.Instance.ShowResourceShortagePopup("챗 에너지", "ChatEnergy", () =>
        {
            SummarizeChat();
            pannel.blocksRaycasts = false; // 터치 차단
            pannel.DOFade(0, 0.5f).SetEase(Ease.OutQuad).OnComplete(() => gameObject.SetActive(false));
            UI_CharacterDetail.Instance.Close();
        });
    }
}
