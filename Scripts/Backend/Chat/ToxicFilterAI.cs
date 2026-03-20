using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

public class ToxicFilterAI : MonoBehaviour
{
    public static ToxicFilterAI Instance;

    // ============================================
    // 1. 설정 및 데이터 파일
    // ============================================

    [Header("Data Files (Resources 폴더나 Inspector에 할당)")]
    [Tooltip("욕설이 아닌 정상적인 단어/문장 리스트 (clean_words.txt)")]
    public TextAsset cleanWordsFile;

    [Tooltip("욕설/비하 발언 리스트 (toxic_words.txt)")]
    public TextAsset toxicWordsFile;

    [Header("Detection Settings")]
    [Tooltip("이 수치보다 높으면 비속어로 판단 (0.0 ~ 1.0)")]
    [Range(0f, 1f)]
    public float threshold = 0.60f; // 오탐을 줄이기 위해 약간 높임

    [Tooltip("최소 학습 샘플 수 (이보다 적으면 판단 보류)")]
    public int minSamplesForConfidence = 10;

    // ============================================
    // 2. 내부 데이터 구조
    // ============================================

    // N-gram 빈도수 저장 [CleanCount, ToxicCount]
    private Dictionary<string, int[]> gramCounts = new Dictionary<string, int[]>();

    // 화이트리스트 (무조건 통과)
    private HashSet<string> whitelist = new HashSet<string>();

    // 블랙리스트 (무조건 차단)
    private HashSet<string> blacklist = new HashSet<string>();

    // 자모 패턴 (초성 욕설 등)
    private HashSet<string> jamoPatterns = new HashSet<string>();

    private int totalCleanMessages = 0;
    private int totalToxicMessages = 0;

    // ============================================
    // 3. 초기화
    // ============================================

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        // 기본 데이터 초기화 (파일 로드 전 안전장치)
        InitializeBaseData();

        // 텍스트 파일로부터 데이터 로드 및 학습
        LoadAndTrainData();
    }

    private void InitializeBaseData()
    {
        // 파일이 없거나 로드되기 전 최소한의 필터링을 위한 하드코딩 데이터
        // (자모 패턴은 txt로 관리하기 어려울 수 있으므로 하드코딩 유지 추천)
        string[] patterns = { "ㅅㅂ", "ㅂㅅ", "ㅄ", "ㅗㅗ", "ㅈㄹ", "ㅁㅊㄴ", "ㄱㅅㄲ" };
        foreach (var p in patterns) jamoPatterns.Add(p);

        // 아주 기본적인 블랙리스트
        string[] basicBad = { "시발", "씨발", "병신", "개새끼" };
        foreach (var b in basicBad) blacklist.Add(NormalizeText(b).Replace(" ", ""));
    }

    private void LoadAndTrainData()
    {
        // [핵심 변경] 줄바꿈(\n) 뿐만 아니라 쉼표(,)로도 데이터를 나눕니다.
        char[] separators = new[] { '\n', '\r', ',' };

        // 1. Clean Data 로드
        if (cleanWordsFile != null)
        {
            var entries = cleanWordsFile.text.Split(separators, StringSplitOptions.RemoveEmptyEntries);
            foreach (var entry in entries)
            {
                // [핵심 변경] 쌍따옴표(")를 지우고, 앞뒤 공백을 깔끔하게 제거합니다.
                string text = entry.Replace("\"", "").Trim();
                
                if (string.IsNullOrWhiteSpace(text)) continue;

                whitelist.Add(NormalizeText(text)); 
                Train(text, false);
            }
        }
        else
        {
            Debug.LogWarning("[ToxicFilterAI] CleanWordsFile이 할당되지 않았습니다.");
        }

        // 2. Toxic Data 로드
        if (toxicWordsFile != null)
        {
            var entries = toxicWordsFile.text.Split(separators, StringSplitOptions.RemoveEmptyEntries);
            foreach (var entry in entries)
            {
                string text = entry.Replace("\"", "").Trim();

                if (string.IsNullOrWhiteSpace(text)) continue;
                
                Train(text, true);
            }
        }
        else
        {
            Debug.LogError("[ToxicFilterAI] ToxicWordsFile이 할당되지 않았습니다!");
        }

        Debug.Log($"[ToxicFilterAI] 학습 완료 - Clean: {totalCleanMessages}, Toxic: {totalToxicMessages}");
    }

    // ============================================
    // 4. 메인 예측 함수
    // ============================================

    /// <summary>
    /// 텍스트의 욕설 확률을 반환 (0.0 ~ 1.0)
    /// </summary>
    public float PredictToxicity(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0f;

        string originalLower = text.ToLower();

        // 1단계: 자모 패턴 검사 (공백 제거 후 검사, 예: 'ㅅ ㅂ' 잡기 위해)
        if (ContainsJamoPattern(originalLower.Replace(" ", "")))
        {
            return 0.95f;
        }

        // 2단계: 텍스트 정규화 (공백 유지)
        string normalized = NormalizeText(originalLower);

        // 3단계: 화이트리스트 단어 제거
        // "화염병" -> " " (공백으로 치환하여 앞뒤 단어가 붙어 새로운 욕설이 되는 것 방지)
        string filtered = RemoveWhitelistedWords(normalized);

        // 남은 게 없으면 통과
        if (string.IsNullOrWhiteSpace(filtered.Replace(" ", ""))) return 0f;

        // 4단계: 블랙리스트 정확 매칭
        // 정규화된 텍스트에서 공백을 뺀 버전으로 검사 (우회 방지)
        string noSpaceFiltered = filtered.Replace(" ", "");
        foreach (var bad in blacklist)
        {
            if (noSpaceFiltered.Contains(bad)) return 0.98f;
        }

        // 5단계: N-gram 분석 (핵심 AI 로직)
        var bigrams = GetNgrams(filtered, 2);
        var trigrams = GetNgrams(filtered, 3);

        float bigramScore = CalculateConsecutiveScore(bigrams);
        float trigramScore = CalculateConsecutiveScore(trigrams);

        // 3-gram이 문맥을 더 잘 보므로 가중치를 두거나 Max값 사용
        return Mathf.Max(bigramScore, trigramScore);
    }

    public bool IsToxic(string text)
    {
        return PredictToxicity(text) >= threshold;
    }

    /// <summary>
    /// 디버그용 상세 분석
    /// </summary>
    public ToxicAnalysisResult AnalyzeDetailed(string text)
    {
        var result = new ToxicAnalysisResult
        {
            OriginalText = text,
            NormalizedText = NormalizeText(text.ToLower())
        };

        result.Score = PredictToxicity(text);
        result.IsToxic = result.Score >= threshold;
        result.Bigrams = GetNgrams(result.NormalizedText, 2);

        // [수정됨] 중복 키 에러 방지를 위해 Distinct() 사용
        result.BigramScores = result.Bigrams
            .Distinct()
            .ToDictionary(g => g, g => CalculateGramScore(g));

        return result;
    }

    // ============================================
    // 5. 점수 계산 알고리즘
    // ============================================

    private float CalculateConsecutiveScore(List<string> grams)
    {
        if (grams.Count == 0) return 0f;

        float maxConsecutiveScore = 0f;
        float currentSum = 0f;
        int currentCount = 0;

        foreach (var gram in grams)
        {
            float score = CalculateGramScore(gram);

            // [개선] 확실히 Toxic한 성향(0.55 이상)만 누적
            // 애매한 단어(0.3~0.5)는 무시하여 오탐 방지
            if (score >= 0.55f)
            {
                currentCount++;
                currentSum += score;
            }
            else
            {
                // 연속 구간 종료 및 점수 정산
                if (currentCount > 0)
                {
                    float avg = currentSum / currentCount;
                    // 연속 길이 보너스 (2글자 이상 연속되면 욕설 확률 급증)
                    float bonus = (currentCount > 1) ? 0.15f : 0f;
                    maxConsecutiveScore = Mathf.Max(maxConsecutiveScore, avg + bonus);
                }
                currentCount = 0;
                currentSum = 0f;
            }
        }

        // 마지막 구간 처리
        if (currentCount > 0)
        {
            float avg = currentSum / currentCount;
            float bonus = (currentCount > 1) ? 0.15f : 0f;
            maxConsecutiveScore = Mathf.Max(maxConsecutiveScore, avg + bonus);
        }

        return Mathf.Clamp01(maxConsecutiveScore);
    }

    private float CalculateGramScore(string gram)
    {
        // [개선] 학습되지 않은 단어는 '안전(0.1)'으로 판단 (Innocent until proven guilty)
        if (!gramCounts.ContainsKey(gram)) return 0.1f;

        int cleanCount = gramCounts[gram][0];
        int toxicCount = gramCounts[gram][1];
        int totalSamples = cleanCount + toxicCount;

        // Laplace Smoothing
        float smoothedClean = cleanCount + 1.0f; // Clean 쪽에 가중치
        float smoothedToxic = toxicCount + 0.5f;
        float rawProbability = smoothedToxic / (smoothedClean + smoothedToxic);

        // 신뢰도 보정: 샘플이 적으면 0.1(안전) 쪽으로 끌어당김
        float confidence = Mathf.Clamp01((float)totalSamples / minSamplesForConfidence);
        return Mathf.Lerp(0.1f, rawProbability, confidence);
    }

    // ============================================
    // 6. 텍스트 전처리 및 유틸리티
    // ============================================

    private string NormalizeText(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";

        // 1. 반복 문자 축소 (ㅋㅋㅋ -> ㅋㅋ)
        text = Regex.Replace(text, @"(.)\1{2,}", "$1$1");

        // 2. 숫자/영어 변환 (순수 숫자는 보호)
        if (!Regex.IsMatch(text, @"^[0-9]+$"))
        {
            text = ReplaceNumberPatterns(text);
            text = ReplaceEnglishPatterns(text);
        }

        // 3. 유사 발음 정규화
        text = NormalizeSimilarKorean(text);

        // 4. 특수문자 제거하되 [공백]은 유지 (문맥 파악용)
        text = Regex.Replace(text, @"[^a-z0-9가-힣ㄱ-ㅎㅏ-ㅣ\s]", " ");

        // 5. 다중 공백 축소
        text = Regex.Replace(text, @"\s+", " ");

        return text.Trim();
    }

    private string ReplaceNumberPatterns(string text)
    {
        // 욕설로 자주 쓰이는 숫자만 치환
        var replacements = new Dictionary<string, string>
        {
            {"18", "십팔"}, {"28", "이팔"},
            {"0", "영"}, {"10", "십"},
            {"련", "년"}, {"뇬", "년"}, {"롬", "놈"}
        };
        foreach (var pair in replacements) text = text.Replace(pair.Key, pair.Value);
        return text;
    }

    private string ReplaceEnglishPatterns(string text)
    {
        var replacements = new Dictionary<string, string>
        {
            {"sib", "시발"}, {"ssib", "씨발"}, {"ship", "십"},
            {"fuck", "퍽"}, {"bitch", "비치"}, {"sex", "섹스"},
            {"x", "스"} // '섹x' 같은 패턴
        };
        foreach (var pair in replacements) text = text.Replace(pair.Key, pair.Value);
        return text;
    }

    private string NormalizeSimilarKorean(string text)
    {
        var replacements = new Dictionary<string, string>
        {
            {"킈", "끼"}, {"퀴", "끼"}, {"큐", "끼"}, {"걔", "개"},
            {"싀", "시"}, {"싄", "신"}, {"얘미", "애미"}, {"앰", "애미"},
            {"새킈", "새끼"}, {"새키", "새끼"}, {"세끼", "새끼"},
            {"시팔", "시발"}, {"씨팔", "씨발"}, {"씨바", "씨발"},
            {"븅신", "병신"}, {"빙신", "병신"}, {"존나", "존나"}, {"졸라", "존나"},
            {"미틴", "미친"}
        };
        foreach (var pair in replacements) text = text.Replace(pair.Key, pair.Value);
        return text;
    }

    private string RemoveWhitelistedWords(string text)
    {
        // 긴 단어부터 제거 (정확도 향상)
        foreach (var safe in whitelist.OrderByDescending(w => w.Length))
        {
            if (string.IsNullOrEmpty(safe)) continue;
            text = text.Replace(safe, " ");
        }
        return text;
    }

    private bool ContainsJamoPattern(string text)
    {
        string jamoOnly = Regex.Replace(text, @"[^ㄱ-ㅎㅏ-ㅣ]", "");
        if (jamoOnly.Length < 2) return false;
        foreach (var pattern in jamoPatterns) if (jamoOnly.Contains(pattern)) return true;
        return false;
    }

    private List<string> GetNgrams(string text, int n)
    {
        var list = new List<string>();
        if (string.IsNullOrEmpty(text)) return list;
        if (text.Length < n) { list.Add(text); return list; }
        for (int i = 0; i <= text.Length - n; i++) list.Add(text.Substring(i, n));
        return list;
    }

    // ============================================
    // 7. 학습 함수
    // ============================================

    public void Train(string text, bool isToxic)
    {
        string normalized = NormalizeText(text.ToLower());
        TrainGrams(GetNgrams(normalized, 2), isToxic);
        TrainGrams(GetNgrams(normalized, 3), isToxic);
        if (isToxic) totalToxicMessages++; else totalCleanMessages++;
    }

    private void TrainGrams(List<string> grams, bool isToxic)
    {
        foreach (var gram in grams)
        {
            if (!gramCounts.ContainsKey(gram)) gramCounts[gram] = new int[] { 0, 0 };
            if (isToxic) gramCounts[gram][1]++; else gramCounts[gram][0]++;
        }
    }
}

// ============================================
// 분석 결과용 클래스
// ============================================

[System.Serializable]
public class ToxicAnalysisResult
{
    public string OriginalText;
    public string NormalizedText;
    public float Score;
    public bool IsToxic;
    public List<string> Bigrams;
    public Dictionary<string, float> BigramScores;

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"원본: {OriginalText}");
        sb.AppendLine($"정규화: {NormalizedText}");
        sb.AppendLine($"점수: {Score:F3} ({(IsToxic ? "TOXIC" : "CLEAN")})");
        if (BigramScores != null)
        {
            sb.AppendLine("Bi-gram 분석:");
            foreach (var pair in BigramScores.OrderByDescending(p => p.Value))
            {
                sb.AppendLine($"  [{pair.Key}] = {pair.Value:F3}");
            }
        }
        return sb.ToString();
    }
}