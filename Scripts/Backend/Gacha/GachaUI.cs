using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using UnityEngine.InputSystem;
using Extension.Number;
using Utils;

public class GachaUI : MonoBehaviour
{
    private static GachaUI instance;

    public static GachaUI Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<GachaUI>();
            }
            return instance;
        }
        private set { instance = value; }
    }

    [Header("References")]
    [SerializeField] private GachaManager gachaManager;

    [Header("Probability UI")]
    [SerializeField] private GameObject probabilityPanel;
    [SerializeField] private GameObject probabilitySlotPrefab;
    [SerializeField] private Transform probabilitycontentRoot;
    [SerializeField] private Button probabilityButton;

    [Header("Result UI")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private GameObject resultSlotPrefab;
    [SerializeField] private Transform resultContentRoot;

    private void Awake()
    {
        instance = this;
    }

    [Header("Gacha Control UI")]
    [SerializeField] private Button tenPullButton;
    [SerializeField] private Button nPullButton;
    [SerializeField] private TextMeshProUGUI tenPullCostText;
    [SerializeField] private TextMeshProUGUI nPullCostText; // "N회 (Cost)" 
    [SerializeField] private TextMeshProUGUI nPullCountText; // "35회 뽑기" 등

    [Header("Gacha Type UI")]
    [SerializeField] private Button characterTypeButton;
    [SerializeField] private Button weaponTypeButton;

    private GachaType currentGachaType = GachaType.Character;
    [SerializeField] private GameObject characterPannel;
    [SerializeField] private GameObject weaponPannel;


    private void OnEnable()
    {
        BackendGameData.AddUserDataInitializedEvent(OnDataInitialized);
    }

    private void OnDataInitialized()
    {
        UpdateGachaUI(BackendGameData.userData.diamond);
        BackendGameData.userData.OnDiamondChange += UpdateGachaUI;
    }

    private void Start()
    {
        if (gachaManager == null)
            gachaManager = FindFirstObjectByType<GachaManager>();

        if (gachaManager != null)
        {
            gachaManager.OnGachaPulled += ShowResults;
        }

        if (tenPullButton != null)
            tenPullButton.onClick.AddListener(OnTenPullClicked);

        if (nPullButton != null)
            nPullButton.onClick.AddListener(OnNPullClicked);

        if (characterTypeButton != null)
            characterTypeButton.onClick.AddListener(() => SetGachaType(GachaType.Character));

        if (weaponTypeButton != null)
            weaponTypeButton.onClick.AddListener(() => SetGachaType(GachaType.Weapon));

        if (probabilityButton != null)
            probabilityButton.onClick.AddListener(() => gachaManager.GetProbabilityAsync(currentGachaType));

        SetGachaType(GachaType.Character);
    }

    private void SetGachaType(GachaType type)
    {
        currentGachaType = type;
        if (type == GachaType.Character) { characterPannel.SetActive(true); weaponPannel.SetActive(false); }
        else { characterPannel.SetActive(false); weaponPannel.SetActive(true); }

        // 탭 전환 시 시각적 효과 추가 가능 (버튼 색상 변경 등)

        // 확률 정보 갱신 (만약 열려있다면)
        if (probabilityPanel != null && probabilityPanel.activeSelf)
        {
            gachaManager.GetProbabilityAsync(currentGachaType);
        }
    }

    private void OnDisable()
    {
        BackendGameData.userData.OnDiamondChange -= UpdateGachaUI;
        // 패널이 비활성화될 때(다른 곳으로 이동 등) 정리 작업 수행
        CleanupResults();
    }

    private void CleanupResults()
    {
        // 1. 시퀀스 중단 및 제거
        if (resultSequence != null)
        {
            resultSequence.Kill();
            resultSequence = null;
        }

        isResultAnimating = false;

        // 2. 슬롯들의 트윈 및 파티클 정리 후 삭제
        foreach (Transform child in resultContentRoot)
        {
            // 자식 오브젝트에 걸린 모든 DOTween 제거 (경고 방지)
            child.DOKill(true);

            // 하위의 GachaResultSlot 컴포넌트 내부 트윈도 정리 필요하면 여기서 처리
            // 예: child.GetComponent<GachaResultSlot>()?.KillTweens(); -> 지금은 DOKill(true)로 커버 가능

            Destroy(child.gameObject);
        }
    }

    private void UpdateGachaUI(double diamond)
    {
        if (gachaManager == null) return;

        int cost = gachaManager.GetSinglePullCost();

        // 10회 뽑기 UI
        if (tenPullCostText != null)
        {
            Number number = cost * 10;
            tenPullCostText.text = number.ToString();
        }

        // N회 뽑기 UI
        int maxPulls = (int)diamond / cost;
        int nPullCount = Mathf.Min(maxPulls, 30);
        int nPullCost = nPullCount * cost;

        if (nPullCount == 0)
        {
            // 0회일 경우 (재화 부족) -> 30회(최대)로 표시하고 비활성화
            if (nPullCountText != null) nPullCountText.text = LocalizationUtils.Get("BTN_PULL_30");
            Number number = 30 * cost;
            if (nPullCostText != null) nPullCostText.text = number.ToString();
            if (nPullButton != null) nPullButton.interactable = true;
        }
        else
        {
            if (nPullCountText != null) nPullCountText.text = string.Format(LocalizationUtils.Get("BTN_PULL_N_FORMAT"), nPullCount);
            Number number = nPullCount * cost;
            if (nPullCostText != null) nPullCostText.text = number.ToString();
            if (nPullButton != null) nPullButton.interactable = true;
        }
    }


    public void ShowProbability(List<GachaProbabilityItem> items)
    {
        // percent 기준으로 오름차순 정렬
        items.Sort((a, b) =>
        {
            float pA = 0f;
            float pB = 0f;

            string sA = a.percent.Replace("%", "").Trim();
            string sB = b.percent.Replace("%", "").Trim();

            float.TryParse(sA, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out pA);
            float.TryParse(sB, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out pB);

            return pA.CompareTo(pB);
        });

        if (probabilityPanel != null) probabilityPanel.SetActive(true);
        if (resultPanel != null) resultPanel.SetActive(false); // Hide result panel if showing probability
        probabilityPanel.GetComponent<CanvasGroup>().DOFade(1, 0.2f);
        probabilityPanel.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);

        foreach (Transform child in probabilitycontentRoot)
        {
            Destroy(child.gameObject);
        }

        // Create new items
        foreach (var item in items)
        {
            GameObject go = Instantiate(probabilitySlotPrefab, probabilitycontentRoot);
            GachaProbabilitySlot slot = go.GetComponent<GachaProbabilitySlot>();
            if (slot != null)
            {
                slot.SetInfo(item, currentGachaType);
            }
        }
    }

    public void CloseProbability()
    {
        probabilityPanel.GetComponent<CanvasGroup>().DOFade(0, 0.2f);
        probabilityPanel.transform.DOScale(.2f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true).OnComplete(() => probabilityPanel.SetActive(false));
    }

    public void OnTenPullClicked()
    {
        if (gachaManager != null) gachaManager.TryTenPull(currentGachaType);
    }

    public void OnNPullClicked()
    {
        if (gachaManager != null) gachaManager.TryNPull(currentGachaType);
    }

    DG.Tweening.Sequence resultSequence;
    private bool isResultAnimating = false;

    private void Update()
    {
        if (isResultAnimating)
        {
            bool inputDetected = false;
            if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame) inputDetected = true;
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame) inputDetected = true;

            if (inputDetected)
            {
                SkipAnimation();
            }
        }
    }

    private void SkipAnimation()
    {
        if (resultSequence != null && resultSequence.IsActive())
        {
            resultSequence.Complete();
            foreach (Transform child in resultContentRoot)
            {
                child.GetComponent<GachaResultSlot>()?.Show();
            }
            isResultAnimating = false;
        }
    }

    private void ShowResults(List<GachaResultItem> results)
    {
        if (resultPanel != null) resultPanel.SetActive(true);
        if (probabilityPanel != null) probabilityPanel.SetActive(false); // Hide probability panel if showing results

        // Clear previous results safely
        CleanupResults();

        resultSequence = DOTween.Sequence();
        resultSequence.OnComplete(() => isResultAnimating = false);
        resultSequence.AppendInterval(0.25f);
        resultSequence.AppendCallback(() => isResultAnimating = true);

        foreach (var item in results)
        {
            if (resultSlotPrefab != null)
            {
                GameObject go = Instantiate(resultSlotPrefab, resultContentRoot);
                GachaResultSlot slot = go.GetComponent<GachaResultSlot>();
                if (slot != null)
                {
                    slot.SetInfo(item.id, currentGachaType, item.isNewItem);
                }

                resultSequence.AppendCallback(() => slot.Show());
                resultSequence.AppendInterval(0.25f);
            }
        }
    }

    // 결과창 닫기 (확인 버튼 연결용)
    public void CloseResult()
    {
        CleanupResults();
        if (resultPanel != null) resultPanel.SetActive(false);
    }

    public void Close()
    {
        // 닫을 때도 확실하게 정리
        CleanupResults();
        if (resultPanel != null) resultPanel.SetActive(false); // 결과창도 함께 닫기
        gameObject.SetActive(false);
    }
}
