using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Drawing;
using Extension.Number;
using Utils;

public class UI_CharacterDetail : MonoBehaviour
{
    public static UI_CharacterDetail Instance { get; private set; }

    [Header("Animation Targets")] // 애니메이션 타겟
    public Transform mainPanel;
    private Image _bgImage;

    [Header("Info")] // 정보
    public Image characterImg;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI typeInfoText;
    public TextMeshProUGUI descriptionText;

    [Header("Stats")] // 스탯
    public TextMeshProUGUI statTotalText;
    public TextMeshProUGUI synergyText;
    public TextMeshProUGUI affinityText;
    public TextMeshProUGUI affinityBonusText;

    [Header("Buttons")] // 버튼
    public Button btnPromote;
    public Button btnLevelUp;
    public Button btnEquip;
    public Button btnClose;
    public Button btnChat;
    public TextMeshProUGUI equipBtnText;
    public TextMeshProUGUI lvlUpResourceText;
    public GameObject promoteNotificationBadge; // 승급 알림 배지 (Inspector 할당)

    [Header("CharacterChat")]
    public CharacterChatSystem chatSystem;

    private CharacterSceneController _controller;

    private string _heroId;

    private void Awake()
    {
        Instance = this;
    }

    public void Init(CharacterSceneController controller)
    {
        _controller = controller;
        _bgImage = GetComponent<Image>();

        btnClose.onClick.AddListener(Close);
    }

    public void Open(string heroId) // HeroData에서 변경됨
    {
        _heroId = heroId;
        // 1. 백엔드 데이터 가져오기
        CharacterData save = null;
        if (BackendGameData.userData.characters.ContainsKey(heroId))
        {
            save = BackendGameData.userData.characters[heroId];
        }

        // 2. 정적 데이터 가져오기
        CharacterChartData chartData = DataTable.Characters[heroId];

        // 3. UI 업데이트
        // 아이콘 로드
        Sprite iconSprite = Resources.Load<Sprite>($"Portrait/{heroId}");
        if (iconSprite != null) characterImg.sprite = iconSprite;

        nameText.text = LocalizationUtils.Get(chartData.name);
        // typeInfoText.text = ... (차트에서 속성 타입을 매핑하거나 데이터에서 제거된 경우 정적 문자열 사용 필요)
        typeInfoText.text = ""; // 나중에 추가되면 단순화하거나 차트에서 가져오기

        // 스탯 계산
        var (hp, atk, aspd) = HeroGrowthLogic.CalculateStats(heroId, save != null ? save.level : 1);
        statTotalText.text = $"{LocalizationUtils.Get("STAT_HP")} <color=white>{hp:F0}</color>     {LocalizationUtils.Get("STAT_ATK")} <color=white>{atk:F0}</color>     {LocalizationUtils.Get("STAT_ASPD")} <color=white>{aspd:F2}</color>";

        // 시너지 / 파티 버프 (제거되었거나 차트로 이동된 것으로 가정?)
        // 제공된 뷰에서 ChartData에는 파티 버프가 없습니다.
        // 파티 버프가 필수적인 경우 차트에 있어야 합니다.
        // 현재는 비활성화하거나 임시 사용.
        string statName = "";
        switch (DataTable.Characters[heroId].partyBuffType)
        {
            case "hp":
                statName = LocalizationUtils.Get("STAT_HP");
                break;
            case "atk":
                statName = LocalizationUtils.Get("STAT_ATK");
                break;
            case "atkspeed":
                statName = LocalizationUtils.Get("STAT_ASPD");
                break;
        }
        var synergy = HeroGrowthLogic.CalculateSynergy(save != null ? save.promotionLevel : 0);
        synergyText.text = $"{statName}: {synergy:F1}%";
        affinityText.gameObject.SetActive(save != null);
        // 호감도 보너스 표시
        if (save != null)
        {
            float bonusRate = save.affinity * 0.2f; // 1당 0.2%
            string bonusType = save.bonusStat switch
            {
                "Atk" => LocalizationUtils.Get("STAT_ATK"),
                "Def" => LocalizationUtils.Get("STAT_DEF"),
                "Aspd" => LocalizationUtils.Get("STAT_ASPD"),
                _ => LocalizationUtils.Get("STAT_ATK"),
            };

            affinityBonusText.text = $"{bonusType} <color=white>{bonusRate:F1}%</color>";
            affinityText.text = $"{LocalizationUtils.Get("LABEL_AFFINITY_FMT")} <color=white>{save.affinity}</color>";
        }

        // 버튼
        SetupButtons(heroId, save);

        // 애니메이션
        gameObject.SetActive(true);

        mainPanel.localScale = Vector3.zero;
        UnityEngine.Color c = _bgImage.color;
        c.a = 0f;
        _bgImage.color = c;

        _bgImage.DOFade(220f / 255f, 0.3f).SetUpdate(true);
        mainPanel.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    public void HeroUpdate()
    {
        CharacterData save = null;
        if (BackendGameData.userData.characters.ContainsKey(_heroId))
        {
            save = BackendGameData.userData.characters[_heroId];
        }

        // 스탯 계산
        var (hp, atk, aspd) = HeroGrowthLogic.CalculateStats(_heroId, save != null ? save.level : 1);
        statTotalText.text = $"{LocalizationUtils.Get("STAT_HP")} <color=white>{hp:F0}</color>     {LocalizationUtils.Get("STAT_ATK")} <color=white>{atk:F0}</color>     {LocalizationUtils.Get("STAT_ASPD")} <color=white>{aspd:F2}</color>";

        // 시너지
        string statName = "";
        switch (DataTable.Characters[_heroId].partyBuffType)
        {
            case "hp":
                statName = LocalizationUtils.Get("STAT_HP");
                break;
            case "atk":
                statName = LocalizationUtils.Get("STAT_ATK");
                break;
            case "atkspeed":
                statName = LocalizationUtils.Get("STAT_ASPD");
                break;
        }
        var synergy = HeroGrowthLogic.CalculateSynergy(save != null ? save.promotionLevel : 0);
        synergyText.text = $"{statName}: {synergy:F1}%";

        // 호감도 보너스 표시 (Update)
        if (save != null)
        {
            float bonusRate = save.affinity * 0.2f;
            string bonusType = save.bonusStat switch
            {
                "Atk" => LocalizationUtils.Get("STAT_ATK"),
                "Def" => LocalizationUtils.Get("STAT_DEF"),
                "Aspd" => LocalizationUtils.Get("STAT_ASPD"),
                _ => LocalizationUtils.Get("STAT_ATK"),
            };
            affinityBonusText.text = $"{bonusType} <color=white>{bonusRate:F1}%</color>";
            affinityText.text = $"{LocalizationUtils.Get("LABEL_AFFINITY_FMT")} <color=white>{save.affinity}</color>";

            // 승급 성공 후에도 알림 배지 상태 갱신
            if (promoteNotificationBadge != null)
            {
                int currentPiece = save.pieceAmount;
                int costPiece = HeroGrowthLogic.PromotionCost(save.promotionLevel);
                bool isMax = save.promotionLevel >= 10;
                promoteNotificationBadge.SetActive(!isMax && currentPiece >= costPiece);
            }
        }
    }

    private void SetupButtons(string heroId, CharacterData save)
    {
        // 장착 여부 확인
        bool isEquipped = CharacterUIManager.Instance.IsEquipped(heroId);

        bool isOwned = save != null;

        btnEquip.interactable = isOwned;
        btnLevelUp.interactable = isOwned;
        btnPromote.interactable = isOwned;

        equipBtnText.text = isEquipped ? LocalizationUtils.Get("BTN_UNEQUIP") : LocalizationUtils.Get("BTN_EQUIP");

        btnEquip.onClick.RemoveAllListeners();
        btnEquip.onClick.AddListener(() =>
        {
            if (isEquipped)
            {
                CharacterUIManager.Instance.UnequipHero(heroId);
                Close();
                _controller.RefreshAll();
                WaveManager.Instance.MoveToStage(StageController.Instance.CurrentStage);
            }
            else
            {
                Close();
                _controller.EnterEquipMode(heroId);
            }
        });
        // 레벨업
        btnLevelUp.onClick.RemoveAllListeners();
        btnLevelUp.onClick.AddListener(() => _controller.OpenLevelUpPopup(heroId, true, HeroUpdate));

        btnPromote.onClick.RemoveAllListeners();
        btnPromote.onClick.AddListener(() => _controller.OpenLevelUpPopup(heroId, false, HeroUpdate));

        double cost = HeroGrowthLogic.LevelUpCost(save != null ? save.level : 1);
        // 재화 확인
        string color = BackendGameData.userData.gold >= cost ? "green" : "red";
        //                                                      골드: <color={0}>{1}</color> 필요"
        lvlUpResourceText.text = string.Format(LocalizationUtils.Get("LABEL_COST_NEED"), color, (Number)cost);

        btnChat.onClick.RemoveAllListeners();
        btnChat.gameObject.SetActive(isOwned);
        btnChat.onClick.AddListener(() => chatSystem.ChatStart(heroId));

        // 승급 가능 알림 (Red Dot)
        if (promoteNotificationBadge != null)
        {
            if (save != null)
            {
                int currentPiece = save.pieceAmount;
                int costPiece = HeroGrowthLogic.PromotionCost(save.promotionLevel);

                promoteNotificationBadge.SetActive(currentPiece >= costPiece);
            }
            else
            {
                promoteNotificationBadge.SetActive(false);
            }
        }
    }

    public void Close()
    {
        _bgImage.DOFade(0f, 0.2f).SetUpdate(true);
        mainPanel.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetUpdate(true)
            .OnComplete(() => gameObject.SetActive(false));
    }
}