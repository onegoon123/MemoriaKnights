using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_WeaponSlot : MonoBehaviour
{
    [Header("UI Refs")] // UI 참조
    public Image iconWeapon;
    public TextMeshProUGUI levelText;
    public Slider fragmentSlider;
    public TextMeshProUGUI fragmentText;

    // 장착 중인 캐릭터 표시용
    public GameObject ownerPanel;
    public Image ownerIcon;
    public GameObject lockIcon; // 자물쇠 아이콘 (선택)

    public Button btn;

    [SerializeField] private Image rarityImage;
    [SerializeField] private Color[] rarityColors;

    private string _weaponId; // WeaponDataSO에서 변경됨
    public string WeaponId => _weaponId; // 최적화를 위한 Getter
    private CharacterSceneController _controller;

    public void Setup(string weaponId, CharacterSceneController controller)
    {
        _weaponId = weaponId;
        _controller = controller;
        Refresh(); // Setup 시 Refresh 호출
    }

    // UI 갱신 함수
    public void Refresh()
    {
        if (string.IsNullOrEmpty(_weaponId)) return;

        // 백엔드에서 저장 데이터 가져오기
        WeaponData save = null;
        if (BackendGameData.userData.weapons.ContainsKey(_weaponId))
        {
            save = BackendGameData.userData.weapons[_weaponId];
        }

        // 필요한 경우 차트에서 정적 데이터 가져오기 (여기서는 주로 시각적 요소)
        // var chartData = DataTable.Weapons[_weaponId];

        // UI 업데이트
        Sprite iconSprite = Resources.Load<Sprite>($"Weapons/{_weaponId}");
        if (iconSprite != null) iconWeapon.sprite = iconSprite;
        else Debug.LogWarning($"Failed to load icon for weapon: {_weaponId}");

        rarityImage.color = rarityColors[DataTable.Weapons[WeaponId].rarity - 1];

        if (save != null)
        {
            levelText.text = save.level.ToString();

            int req = HeroGrowthLogic.PromotionCost(save.level);
            fragmentSlider.maxValue = req;
            fragmentSlider.value = save.pieceAmount;
            
            string color = save.pieceAmount >= req ? "white" : "#913F3A";
            fragmentText.text = $"<color={color}>{save.pieceAmount}/{req}</color>";
            SetAlpha(1f);
            lockIcon?.SetActive(false);
        }
        else
        {
            levelText.text = "1";
            fragmentSlider.value = 0;
            fragmentText.text = "0/10";
            SetAlpha(.5f);
            lockIcon?.SetActive(true);
        }

        Debug.Log(WeaponUIManager.Instance);
        Debug.Log(_weaponId);
        Debug.Log(WeaponUIManager.Instance.GetOwner(_weaponId));
        // 소유자 표시 로직
        CharacterData owner = WeaponUIManager.Instance.GetOwner(_weaponId);
        if (owner != null)
        {
            ownerPanel.SetActive(true);
            // 맵을 순회하여 키를 찾을까요? 아니면 CharacterData에 ID를 저장할까요?
            // CharacterData는 객체 내에 자체 ID를 저장하지 않으므로 전달하거나 키를 조회해야 할 수 있습니다.
            // WeaponUIManager.GetOwner는 CharacterData를 반환합니다. 스프라이트를 로드하려면 키(HeroID)가 필요합니다.
            // 역방향 조회를 수행하거나 (string id, CharacterData data)를 반환하도록 GetOwner를 업데이트합시다.
            
            // 임시 수정: 동일한 객체 인스턴스를 찾기 위해 모든 캐릭터 순회 (참조가 일치하는 경우)
            string ownerId = null;
            foreach(var kvp in BackendGameData.userData.characters)
            {
                if(kvp.Value == owner) 
                {
                    ownerId = kvp.Key; 
                    break;
                }
            }

            if (ownerId != null)
            {
                Sprite ownerSprite = Resources.Load<Sprite>($"Icon/{ownerId}"); // 작은 아이콘을 사용할까요? 아니면 SD?
                // 동일한 경로 로직 가정
                if (ownerSprite != null) ownerIcon.sprite = ownerSprite;
            }
        }
        else
        {
            ownerPanel.SetActive(false);
        }

        // 버튼 리스너
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => _controller.OpenWeaponDetail(_weaponId));
    }

    private void SetAlpha(float alpha)
    {
        Color c = iconWeapon.color;
        c.a = alpha;
        iconWeapon.color = c;

        c = btn.image.color;
        c.a = alpha;
        btn.image.color = c;
    }
}