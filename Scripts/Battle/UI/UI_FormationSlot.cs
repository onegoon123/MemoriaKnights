using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening; // DOTween 필수
using Utils;

public class UI_FormationSlot : MonoBehaviour
{
    public int slotIndex;
    public Image characterSD;
    public GameObject weaponObject;
    public Image weaponIcon;
    public TextMeshProUGUI lvText;
    public TextMeshProUGUI nameText;
    public GameObject emptyStateObj; // 빈 슬롯일 때 표시 (+)
    public GameObject lockObj;
    public GameObject downArrowObj;

    private Button _btn;
    private Vector3 _arrowInitialPos;
    private bool _isLocked;
    private CharacterSceneController _controller;

    private void Awake()
    {
        _btn = GetComponent<Button>();
        _btn.onClick.AddListener(OnClick);
        
        if (downArrowObj != null)
        {
            _arrowInitialPos = downArrowObj.transform.localPosition;
            downArrowObj.SetActive(false); // 시작할 땐 꺼둠
        }
    }

    private void Start()
    {
        if (MainQuestManager.Instance != null)
        {
            MainQuestManager.Instance.OnMainQuestUpdated += RefreshLockState;
        }
        
        // 초기화 시 한 번 실행
        RefreshLockState();
    }

    public void Setup(CharacterSceneController controller)
    {
        _controller = controller;
    }

    private void RefreshLockState()
    {
        if (BackendGameData.userData == null) return;

        int currentQIdx = BackendGameData.userData.mainQuestIndex; 
        _isLocked = false;

        // 잠금 조건 체크
        if (slotIndex == 1 && currentQIdx < MainQuestManager.UNLOCK_IDX_CHAR) _isLocked = true;
        else if (slotIndex == 2 && currentQIdx < MainQuestManager.UNLOCK_IDX_WEAPON) _isLocked = true;
        else if (slotIndex == 3 && currentQIdx < MainQuestManager.UNLOCK_IDX_SLOT4) _isLocked = true;

        // 잠금 UI 처리
        if (_isLocked)
        {
            if (lockObj) lockObj.SetActive(true);
            characterSD.gameObject.SetActive(false);
            weaponObject.SetActive(false);
            nameText.text = "잠김";
            lvText.text = "";
            if (_btn) _btn.interactable = false;
            if (downArrowObj) downArrowObj.SetActive(false);
            characterSD.gameObject.SetActive(false);
            weaponObject.SetActive(false);
            nameText.text = LocalizationUtils.Get("LABEL_EMPTY");
            lvText.text = "";
        }
        else
        {
            if (lockObj) lockObj.SetActive(false);
            if (_btn) _btn.interactable = true;
            
            // 잠금이 풀렸다면 데이터도 제대로 다시 그려줘야 함 (이름, 이미지 등)
            Refresh(); 
        }
    }
    
    public void Refresh()
    {
        string heroName = BackendGameData.userData.formation[slotIndex];
        
        if (heroName.Equals("None"))
        {
            // 빈 슬롯
            //emptyStateObj?.SetActive(true);
            //filledStateObj?.SetActive(false);
            characterSD.gameObject.SetActive(false);
            weaponObject.SetActive(false);
            nameText.text = LocalizationUtils.Get("LABEL_EMPTY");
            lvText.text = "";
        }
        else
        {
            // 채워진 슬롯
            //emptyStateObj?.SetActive(false);
            //filledStateObj?.SetActive(true);
            characterSD.gameObject.SetActive(true);

            // 캐릭터 데이터
            if (DataTable.Characters.ContainsKey(heroName))
            {
                var chartData = DataTable.Characters[heroName];
                // 스프라이트 로드
                Sprite charSprite = Resources.Load<Sprite>($"Battle/{heroName}");
                if (charSprite != null) characterSD.sprite = charSprite;
                else Debug.Log($"Battle/{heroName} 이미지가 존재하지 않습니다.");
                nameText.text = LocalizationUtils.Get(chartData.name);

                // 저장 데이터 가져오기
                if (BackendGameData.userData.characters.ContainsKey(heroName))
                {
                    var save = BackendGameData.userData.characters[heroName];
                    lvText.text = $"Lv.{save.level}";

                    // 무기 표시
                    if (!save.weapon.Equals("None"))
                    {
                        weaponObject.SetActive(true);
                        Sprite wpSprite = Resources.Load<Sprite>($"Weapons/{save.weapon}");
                        if (wpSprite != null) weaponIcon.sprite = wpSprite;
                    }
                    else
                    {
                        weaponObject.SetActive(false);
                    }
                }
                else
                {
                    // 편성에 있다면 이론적으로 보유 중이어야 함
                    lvText.text = "Lv.1";
                    weaponObject.SetActive(false);
                }
            }
        }
    }

    // 장착 대기 모드 애니메이션
    public void PlayEquipModeAnim(bool isPlaying, bool isWeaponMode = false)
    {
        transform.DOKill(); // 기존 트윈 제거
        if (isPlaying)
        {
            // 1. 슬롯 스케일 애니메이션
            transform.DOScale(1.1f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutQuad);
            
            // 2. 화살표 애니메이션
            // 조건: 화살표 있음 && 빈 슬롯임 && 무기 모드가 아님(캐릭터 편성 모드임)
            string heroName = BackendGameData.userData.formation[slotIndex];
            bool isEmpty = heroName.Equals("None");

            if (downArrowObj != null)
            {
                if (isEmpty && !isWeaponMode && !_isLocked)
                {
                    downArrowObj.SetActive(true);
                    downArrowObj.transform.DOKill();
                    downArrowObj.transform.localPosition = _arrowInitialPos; // 위치 리셋
                    downArrowObj.transform.DOLocalMoveY(-30f, 0.5f)
                                .SetRelative(true)
                                .SetLoops(-1, LoopType.Yoyo)
                                .SetEase(Ease.InOutQuad);
                }
                else
                {
                    downArrowObj.SetActive(false); // 조건 안 맞으면 끄기
                }
            }
        }
        else
        {
            transform.localScale = Vector3.one;
            
            if (downArrowObj != null)
            {
                downArrowObj.transform.DOKill();
                downArrowObj.SetActive(false);
            }
        }
    }

    private void OnClick()
    {
        _controller.OnFormationSlotClick(slotIndex);
    }
}