using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Utils;

public class UI_CharacterSlot : MonoBehaviour
{
    [Header("UI Refs")] // UI 참조
    public Image iconCharacter;
    public Image panelCharacter; // 배경 패널
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI nameText;
    public Button btn;
    public GameObject lockIcon;         // 자물쇠 아이콘
    public GameObject promotionImage;   // 승급 가능 하이라이트

    private string _heroId; // HeroData에서 변경됨
    public string HeroId => _heroId; // 최적화를 위한 Getter
    private CharacterSceneController _controller;

    public void Setup(string heroId, CharacterSceneController controller)
    {
        _heroId = heroId;
        _controller = controller;
        Refresh();
    }

    public void Refresh()
    {
        if (string.IsNullOrEmpty(_heroId)) return;
        // 차트에서 정적 데이터 가져오기
        CharacterChartData chartData = DataTable.Characters[_heroId];
        // 백엔드에서 저장 데이터 가져오기
        CharacterData data = null;
        if (BackendGameData.userData.characters.ContainsKey(_heroId))
        {
            data = BackendGameData.userData.characters[_heroId];
        }

        // 리소스에서 아이콘 로드
        Sprite iconSprite = Resources.Load<Sprite>($"Portrait/{_heroId}");
        if (iconSprite != null) iconCharacter.sprite = iconSprite;
        else Debug.LogWarning($"Failed to load icon for char: {_heroId}");

        nameText.text = LocalizationUtils.Get(chartData.name);


        if (data != null) // 보유 중 (또는 필요한 경우 기본 로직)
        {
            // userData.characters에 존재하면 보유 중이라고 가정합니다.

            SetAlpha(1f); // 255
            levelText.text = $"LV.{data.level}";

            // 승급에 필요한 조각이 모이면 promotionImage On
            int req = HeroGrowthLogic.PromotionCost(data.promotionLevel);
            promotionImage.SetActive(req <= data.pieceAmount);

            lockIcon.SetActive(false);
        }
        else
        {
            // 미보유 캐릭터인 경우
            SetAlpha(40f / 255f); // 40 
            levelText.text = "";
            promotionImage.SetActive(false);

            lockIcon.SetActive(true);
        }

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => _controller.OpenDetailPopup(_heroId));
    }

    private void SetAlpha(float alpha)
    {
        Color c = iconCharacter.color;
        c.a = alpha;
        iconCharacter.color = c;

        c = panelCharacter.color;
        c.a = alpha;
        panelCharacter.color = c;
    }
}