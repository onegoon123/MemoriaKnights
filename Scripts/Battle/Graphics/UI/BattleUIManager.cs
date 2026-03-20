using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Cysharp.Threading.Tasks;
using System;
using Utils;

public interface IMenu
{
    public void OnMenuOpen();
    public void OnMenuClose();
}

public class BattleUIManager : MonoBehaviour
{
    public static BattleUIManager Instance;

    [Header("Fade UI")]
    public CanvasGroup fadeWorldCanvasGroup; // 검은색 패널 (Raycast Target 켜져 있어야 클릭 방지됨)

    [Header("HP Bar Settings")]
    public RectTransform CanvasRect;
    private List<HPBar> _activeHPBars = new List<HPBar>();

    [Header("Wave & Stage Info")]
    public GameObject WavePanel;
    public Image WaveFillImage;
    public TextMeshProUGUI StageInfoText;

    [Header("Boss UI")]
    public GameObject BossPanel;
    public Image BossRedBar;
    public Image BossWhiteBar;
    public TextMeshProUGUI BossNameText;

    private Enemy _currentBoss;

    // 메뉴 탭 시스템 변수
    [Header("Menu System")]
    [Tooltip("순서대로: 0:캐릭터, 1:무기, 2:업그레이드, 3:뽑기")]
    [SerializeField] private CanvasGroup[] menus;
    [SerializeField] private Button[] menuButtons;
    [SerializeField] private int defaultMenuIndex = 2;

    [Header("Locked UI")]
    public GameObject characterLock; // 캐릭터 탭 자물쇠
    public GameObject weaponLock;    // 무기 탭 자물쇠

    [Header("Formation UI")]
    [SerializeField] private CanvasGroup formationSlotsGroup;

    private RectTransform[] _menuRects;
    private int currentMenuIndex = -1;

    public bool IsMenuOpen => currentMenuIndex != -1;
    public void CloseCurrentMenu()
    {
        if (IsMenuOpen)
        {
            OnMenuTabClicked(currentMenuIndex);
        }
    }

    [Header("Menu Animation Settings")]
    [SerializeField] private float animDuration = 0.25f;
    [SerializeField] private float menuHideYPos = -1200f;
    [SerializeField] private float btnSelectMoveY = 32.0f;

    private void Awake()
    {
        Instance = this;

        if (BossPanel) BossPanel.SetActive(false);
        if (WavePanel) WavePanel.SetActive(true);

        if (menus != null)
        {
            _menuRects = new RectTransform[menus.Length];
            for (int i = 0; i < menus.Length; i++)
            {
                _menuRects[i] = menus[i].GetComponent<RectTransform>();
            }
        }
    }

    private void Start()
    {
        if (StageController.Instance != null)
        {
            StageController.Instance.OnStageInfoChanged += UpdateStageInfo;
            UpdateStageInfo(StageController.Instance.CurrentStage, StageController.Instance.CurrentWave);
        }

        if (menuButtons != null)
        {
            for (int i = 0; i < menuButtons.Length; i++)
            {
                int index = i;
                menuButtons[i].onClick.AddListener(() => OnMenuTabClicked(index));
            }
        }

        InitializeMenus();
        
        if (MainQuestManager.Instance != null)
        {
            MainQuestManager.Instance.OnMainQuestUpdated += CheckMenuUnlock;
            CheckMenuUnlock();
        }
    }

    public void CheckMenuUnlock()
    {
        if (BackendGameData.userData == null) return;

        int currentQIdx = BackendGameData.userData.mainQuestIndex;

        // 1. 캐릭터 메뉴 (인덱스 0)
        bool isCharLocked = (currentQIdx < MainQuestManager.UNLOCK_IDX_CHAR);
        if (menuButtons.Length > 0) menuButtons[0].interactable = !isCharLocked;
        if (characterLock) characterLock.SetActive(isCharLocked);

        // 2. 무기 메뉴 (인덱스 1)
        bool isWeaponLocked = (currentQIdx < MainQuestManager.UNLOCK_IDX_WEAPON);
        if (menuButtons.Length > 1) menuButtons[1].interactable = !isWeaponLocked;
        if (weaponLock) weaponLock.SetActive(isWeaponLocked);

        // 현재 보고 있는 탭이 잠겼으면 강제 이동
        if (currentMenuIndex == 0 && isCharLocked) OnMenuTabClicked(defaultMenuIndex);
        if (currentMenuIndex == 1 && isWeaponLocked) OnMenuTabClicked(defaultMenuIndex);
    }

    public async UniTask FadeIn(float duration = 0.5f)
    {
        if (fadeWorldCanvasGroup == null)
        {
            Debug.LogWarning("FadeWorldCanvasGroup is not assigned in BattleUIManager.");
            return;
        }
        fadeWorldCanvasGroup.gameObject.SetActive(true);
        fadeWorldCanvasGroup.alpha = 0f;
        await fadeWorldCanvasGroup.DOFade(1f, duration).SetUpdate(true).AsyncWaitForCompletion();
    }

    public async UniTask FadeOut(float duration = 0.5f)
    {
        if (fadeWorldCanvasGroup == null)
        {
            return;
        }
        await fadeWorldCanvasGroup.DOFade(0f, duration).SetUpdate(true).AsyncWaitForCompletion();
        fadeWorldCanvasGroup.gameObject.SetActive(false);
    }

    private void InitializeMenus()
    {
        if (menus == null || _menuRects == null) return;

        for (int i = 0; i < menus.Length; i++)
        {
            menus[i].alpha = 0;
            menus[i].blocksRaycasts = false;
            _menuRects[i].anchoredPosition = new Vector2(0, menuHideYPos);
            _menuRects[i].gameObject.SetActive(false);

            menuButtons[i].interactable = true;
            menuButtons[i].transform.localPosition = Vector3.zero;
            menuButtons[i].transform.localScale = Vector3.one;
        }

        currentMenuIndex = defaultMenuIndex;
        if (currentMenuIndex >= 0 && currentMenuIndex < menus.Length)
        {
            CanvasGroup menu = menus[currentMenuIndex];
            menu.alpha = 1;
            menu.blocksRaycasts = true;
            _menuRects[currentMenuIndex].anchoredPosition = Vector2.zero;
            _menuRects[currentMenuIndex].gameObject.SetActive(true);

            SelectButtonVisual(currentMenuIndex, false);
        }

        UpdateFormationSlotsVisibility(currentMenuIndex);
    }

    public void OnMenuTabClicked(int index)
    {
        if (index < 0 || index >= menus.Length) return;

        // [토글 로직] 이미 선택된 탭을 다시 누르면 닫기
        // 버튼이 interactable = true 상태여야 이 조건문이 실행됩니다.
        if (currentMenuIndex == index)
        {
            CloseMenu(currentMenuIndex);
            DeselectButtonVisual(currentMenuIndex);

            currentMenuIndex = -1; // 선택 해제
            UpdateFormationSlotsVisibility(-1);
            return;
        }

        if (currentMenuIndex != -1)
        {
            CloseMenu(currentMenuIndex);
            DeselectButtonVisual(currentMenuIndex);
        }

        OpenMenu(index);
        SelectButtonVisual(index, true);

        currentMenuIndex = index;
        UpdateFormationSlotsVisibility(currentMenuIndex);
    }

    private void UpdateFormationSlotsVisibility(int activeIndex)
    {
        if (formationSlotsGroup == null) return;
        bool show = (activeIndex == 0 || activeIndex == 1);

        formationSlotsGroup.DOKill();
        formationSlotsGroup.DOFade(show ? 1f : 0f, animDuration).SetEase(Ease.OutQuad);
        formationSlotsGroup.blocksRaycasts = show;
    }

    private void CloseMenu(int index)
    {
        CanvasGroup menu = menus[index];
        RectTransform rect = _menuRects[index];

        menu.blocksRaycasts = false;
        menu.GetComponent<IMenu>()?.OnMenuClose();
        menu.DOFade(0, animDuration).SetEase(Ease.InQuad);
        rect.DOAnchorPosY(menuHideYPos, animDuration).SetEase(Ease.InQuad).onComplete += () =>
        {
            rect.gameObject.SetActive(false);
        };
    }

    private void OpenMenu(int index)
    {
        CanvasGroup menu = menus[index];
        RectTransform rect = _menuRects[index];
        menu.DOKill();
        rect.DOKill();

        menu.blocksRaycasts = true;
        rect.gameObject.SetActive(true);
        menu.GetComponent<IMenu>()?.OnMenuOpen();
        menu.DOFade(1, animDuration).SetEase(Ease.OutQuad);
        rect.DOAnchorPosY(0, animDuration).SetEase(Ease.OutQuad);
    }

    // [수정됨] 버튼 비활성화(interactable = false) 코드 제거
    private void SelectButtonVisual(int index, bool animate)
    {
        Button button = menuButtons[index];

        // [중요] 버튼을 비활성화하면 다시 클릭해서 닫을 수 없으므로 이 줄을 삭제했습니다.
        // button.interactable = false; 

        DOTween.Kill(button.transform);

        if (animate)
        {
            button.transform.DOShakeScale(0.2f, 0.5f, 5, 90, true, ShakeRandomnessMode.Harmonic);
            button.transform.DOLocalMoveY(btnSelectMoveY, 0.2f).SetEase(Ease.OutQuad);
        }
        else
        {
            Vector3 pos = button.transform.localPosition;
            pos.y = btnSelectMoveY;
            button.transform.localPosition = pos;
        }
    }

    // [수정됨] 대칭성을 위해 interactable 관련 코드 정리
    private void DeselectButtonVisual(int index)
    {
        Button button = menuButtons[index];
        // button.interactable = true; // 원래 true였으므로 굳이 안 해도 되지만, 명시적으로 둬도 상관없습니다.

        DOTween.Kill(button.transform);

        button.transform.DOScale(Vector3.one, 0.2f);
        button.transform.DOLocalMoveY(0.0f, 0.2f).SetEase(Ease.OutQuad);
    }

    public void UpdateStageInfo(int stage, int wave)
    {
        if (StageInfoText != null)
            StageInfoText.text = string.Format(LocalizationUtils.Get("STAGE_WAVE_FORMAT"), stage, wave);

        if (WaveFillImage != null && StageController.Instance != null)
        {
            // 1. 게이지 변경 로직
            int maxWave = StageController.Instance.MaxWavePerStage;
            float targetProgress = (float)wave / maxWave;

            WaveFillImage.DOKill();

            if (wave == 1)
                WaveFillImage.fillAmount = 0f; // 1웨이브(스테이지 시작)라면 0부터 시작

            WaveFillImage.DOFillAmount(targetProgress, 0.5f).SetEase(Ease.OutQuad);

            // 2. 색상 변경 로직
            Color targetColor;

            if (wave == maxWave) // 마지막 웨이브(보스)인지 확인
                ColorUtility.TryParseHtmlString("#FF4040", out targetColor);
            else
                ColorUtility.TryParseHtmlString("#53B029", out targetColor);

            WaveFillImage.DOColor(targetColor, 1f);
        }
    }

    public HPBar CreateHPBar(BaseCharacter target)
    {
        GameObject go = ObjectPool.Instance.SpawnFromPool("HPBar", Vector3.zero, Quaternion.identity);
        if (go == null) return null;
        HPBar bar = go.GetComponent<HPBar>();
        bar.Initialize(target, CanvasRect);
        _activeHPBars.Add(bar);
        return bar;
    }

    public void ReturnHPBar(HPBar bar)
    {
        if (bar == null) return;
        _activeHPBars.Remove(bar);
        ObjectPool.Instance.ReturnToPool("HPBar", bar.gameObject);
    }

    public void ShowDamageText(double damage, Vector3 worldPos)
    {
        GameObject go = ObjectPool.Instance.SpawnFromPool("DamageText", Vector3.zero, Quaternion.identity);
        if (go != null)
        {
            DamageText dt = go.GetComponent<DamageText>();
            dt.Initialize(damage, worldPos, CanvasRect);
            dt.transform.SetAsLastSibling();
        }
    }

    private void LateUpdate()
    {
        for (int i = 0; i < _activeHPBars.Count; i++) _activeHPBars[i].UpdatePosition();
        UpdateBossHpUI();
    }

    private void UpdateBossHpUI()
    {
        // 보스가 없거나 죽었으면 갱신 중단
        if (_currentBoss == null || _currentBoss.IsDead) return;
        if (BossRedBar == null || BossWhiteBar == null) return;

        // 현재 체력 비율 계산
        float currentRatio = (float)(_currentBoss.CurrentHp / _currentBoss.MaxHpStat.Value);

        // [최적화] 체력 변화가 없으면 연산 건너뛰기
        if (Mathf.Approximately(BossRedBar.fillAmount, currentRatio)) return;

        // 1. Red Bar: 즉시 반영
        BossRedBar.fillAmount = currentRatio;

        // 2. White Bar: 연출
        BossWhiteBar.DOKill(); // 중복 실행 방지

        if (BossWhiteBar.fillAmount > currentRatio)
            BossWhiteBar.DOFillAmount(currentRatio, 0.5f).SetEase(Ease.OutQuad);
        else
            BossWhiteBar.fillAmount = currentRatio;
    }

    public void ShowBossUI(Enemy boss)
    {
        _currentBoss = boss;
        if (WavePanel) WavePanel.SetActive(false);
        if (BossPanel) BossPanel.SetActive(true);
        if (BossNameText) BossNameText.text = LocalizationUtils.Get(boss.Data.enemyName);
    }

    public void HideBossUI()
    {
        _currentBoss = null;
        if (BossPanel) BossPanel.SetActive(false);
        if (WavePanel) WavePanel.SetActive(true);
    }

    // 재화 부족 팝업 유틸리티
    public void ShowResourceShortagePopup(string resourceName, string category = "Diamond", Action moveCallback = null)
    {
        CommonPopupUI.Instance.ShowNotice(LocalizationUtils.Get("TITLE_NOTICE"), string.Format(LocalizationUtils.Get("MSG_RESOURCE_SHORTAGE_FORMAT"), resourceName), () =>
        {
            moveCallback.Invoke();
            OpenShopMenu(category);
        }, null);
    }

    // 상점 메뉴 열기 (3번 인덱스가 뽑기/상점이라고 가정: 주석 참고 [0:캐릭터, 1:무기, 2:업그레이드, 3:뽑기(상점)])
    public void OpenShopMenu(string category = "Diamond")
    {
        ShopUI.Instance.OnClickCategory(category);
        OnMenuTabClicked(4);
    }

#if UNITY_EDITOR
    [ContextMenu("Reset Menus")]
    public void ResetMenusEditor() => InitializeMenus();
#endif
}