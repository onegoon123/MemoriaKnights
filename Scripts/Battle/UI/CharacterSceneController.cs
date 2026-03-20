using UnityEngine;
using System.Collections.Generic;
using BackEnd; // Backend 타입을 지원하기 위해 필요하지만, 현재는 대부분 문자열 키를 사용

public class CharacterSceneController : MonoBehaviour
{
    public static CharacterSceneController Instance { get; private set; }

    [Header("UI 그룹")]
    public Transform characterListContent; // 스크롤 뷰 컨텐츠
    public GameObject characterSlotPrefab;
    public UI_CharacterDetail detailPopup;
    public UI_LevelUpPopup levelUpPopup;

    [Header("편성")]
    public UI_FormationSlot[] formationSlots;

    [Header("무기 UI")]
    public Transform weaponListContent;
    public GameObject weaponSlotPrefab;
    public UI_WeaponDetail weaponDetailPopup;

    private bool _isWeaponEquipMode = false;
    private string _selectedWeaponForEquip; // 문자열 ID

    private List<UI_WeaponSlot> _weaponSlots = new List<UI_WeaponSlot>();

    // 장착 모드 상태
    private bool _isEquipMode = false;
    private string _selectedHeroForEquip; // 문자열 ID

    private List<UI_CharacterSlot> _listSlots = new List<UI_CharacterSlot>();

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        BackendGameData.AddUserDataInitializedEvent(InitializeScene);
    }

    private void InitializeScene()
    {
        // 팝업 초기화
        detailPopup.Init(this);
        levelUpPopup.Init(this);
        weaponDetailPopup.Init(this);

        for (int i = 0; i < formationSlots.Length; i++)
        {
            formationSlots[i].slotIndex = i;
            formationSlots[i].Setup(this);
        }

        RefreshAll();
    }

    int characterCount = -1;

    // 캐릭터 목록 새로고침
    public void RefreshList()
    {
        // 차트가 로드되었는지 확인
        if (DataTable.Characters == null) DataTable.Initialize();

        // 시도 후 다시 확인
        if (DataTable.Characters == null)
        {
            Debug.LogError("DataTable.Characters 초기화 실패. 목록을 생성할 수 없습니다.");
            return;
        }

        // 차트의 모든 사용 가능한 캐릭터 반복
        
        List<string> keys = new List<string>(DataTable.Characters.Keys);
        keys.Sort((a, b) =>
        {
            bool hasA = BackendGameData.userData.characters.ContainsKey(a);
            bool hasB = BackendGameData.userData.characters.ContainsKey(b);
            
            if (hasA && !hasB) return -1;
            if (!hasA && hasB) return 1;
            return string.Compare(a, b);
        });

        // 최적화: 목록이 변경되었는지 확인 (개수 또는 순서)
        bool needRebuild = false;
        if (_listSlots.Count != keys.Count)
        {
            needRebuild = true;
        }
        else if (BackendGameData.userData.characters.Count != characterCount)
        {
            needRebuild = true;
        }

        if (!needRebuild)
        {
            // 변경 사항이 없으면 내용만 갱신
            foreach (var slot in _listSlots)
            {
                slot.Refresh();
            }
            return;
        }

        // 변경 사항이 있으면 재생성
        foreach (Transform t in characterListContent) Destroy(t.gameObject);
        _listSlots.Clear();

        foreach (var key in keys)
        {
            GameObject go = Instantiate(characterSlotPrefab, characterListContent);
            UI_CharacterSlot slot = go.GetComponent<UI_CharacterSlot>();
            slot.Setup(key, this); // ID 전달
            _listSlots.Add(slot);
        }
        characterCount = BackendGameData.userData.characters.Count;
    }

    int weaponCount = -1;
    // 무기 목록 새로고침
    public bool RefreshWeaponList()
    {
        if (DataTable.Weapons == null) DataTable.Initialize();

        if (DataTable.Weapons == null)
        {
            Debug.LogError("DataTable.Weapons 초기화 실패. 목록을 생성할 수 없습니다.");
            return false;
        }

        List<string> keys = new List<string>(DataTable.Weapons.Keys);
        keys.Sort((a, b) =>
        {
            bool hasA = BackendGameData.userData.weapons.ContainsKey(a);
            bool hasB = BackendGameData.userData.weapons.ContainsKey(b);

            if (hasA && !hasB) return -1;
            if (!hasA && hasB) return 1;

            int rairA = DataTable.Weapons[a].rarity;
            int rairB = DataTable.Weapons[b].rarity;
            if (rairA > rairB) return -1;
            if (rairA < rairB) return 1;

            return string.Compare(a, b);
        });

        // 최적화: 목록이 변경되었는지 확인
        bool needRebuild = false;
        
        if (_weaponSlots.Count != keys.Count)
        {
            needRebuild = true;
        }
        else if (BackendGameData.userData.weapons.Count != weaponCount)
        {
            needRebuild = true;
        }

        if (!needRebuild)
        {
            foreach (var slot in _weaponSlots)
            {
                slot.Refresh();
            }
            return false;
        }

        foreach (Transform t in weaponListContent) Destroy(t.gameObject);
        _weaponSlots.Clear();

        foreach (var key in keys)
        {
            GameObject go = Instantiate(weaponSlotPrefab, weaponListContent);
            UI_WeaponSlot slot = go.GetComponent<UI_WeaponSlot>();
            slot.Setup(key, this); // ID 전달
            _weaponSlots.Add(slot);
        }
        weaponCount = BackendGameData.userData.weapons.Count;

        return true;
    }

    public void RefreshFormation()
    {
        //편성 슬롯 새로고침
        foreach (var slot in formationSlots)
        {
            slot.Refresh();
        }
    }

    public void RefreshAll()
    {
        RefreshList();
        RefreshWeaponList();
        RefreshFormation();
    }

    // --- 상호작용 메서드 ---

    public void OpenDetailPopup(string heroId)
    {
        if (_isEquipMode)
        {
            CancelEquipMode();
        }

        detailPopup.Open(heroId);
    }

    public void OpenLevelUpPopup(string heroId, bool isLevelUp, System.Action onClose = null)
    {
        levelUpPopup.Open(heroId, isLevelUp, onClose);
    }
    public void OpenLevelUpPopup(string weaponId, System.Action onClose = null)
    {
        levelUpPopup.Open(weaponId, onClose);
    }

    public void EnterEquipMode(string heroId)
    {
        _isEquipMode = true;
        _selectedHeroForEquip = heroId;

        foreach (var slot in formationSlots)
            slot.PlayEquipModeAnim(true, false);
    }

    public void CancelEquipMode()
    {
        _isEquipMode = false;
        _isWeaponEquipMode = false;
        _selectedHeroForEquip = null;

        foreach (var slot in formationSlots)
            slot.PlayEquipModeAnim(false, false);
    }

    public void OnFormationSlotClick(int slotIndex)
    {
        string currentHeroInSlot = BackendGameData.userData.formation[slotIndex];

        // 1. 무기 장착 모드
        if (_isWeaponEquipMode)
        {
            if (!currentHeroInSlot.Equals("None"))
            {
                // 영웅에게 무기 장착
                if (BackendGameData.userData.characters.ContainsKey(currentHeroInSlot))
                {
                    // 이전 소유자에서 장착 해제
                    foreach (var key in BackendGameData.userData.characters.Keys)
                    {
                        if (BackendGameData.userData.characters[key].weapon.Equals(_selectedWeaponForEquip))
                        {
                            BackendGameData.userData.characters[key].weapon = "None";
                            RefreshHeroStats(key); // 이전 소유자 스탯 갱신
                            break;
                        }
                    }

                    // 새 무기 할당
                    BackendGameData.userData.characters[currentHeroInSlot].weapon = _selectedWeaponForEquip;
                    RefreshHeroStats(currentHeroInSlot); // 새 소유자 스탯 갱신
                }

                CancelEquipMode();
                RefreshAll();
            }
            return;
        }

        // 2. 영웅 장착 모드
        if (_isEquipMode)
        {
            CharacterUIManager.Instance.EquipHero(slotIndex, _selectedHeroForEquip);
            if (BackendGameData.userData != null)
                BackendGameData.userData.formation[slotIndex] = _selectedHeroForEquip;

            CancelEquipMode();
            RefreshAll();

            WaveManager.Instance.MoveToStage(StageController.Instance.CurrentStage);
        }
        else
        {
            // 일반 클릭
            if (!currentHeroInSlot.Equals("None"))
            {
                // 장착된 영웅의 상세 정보 열기
                OpenDetailPopup(currentHeroInSlot);
            }
        }
    }

    // --- 무기 장착 로직 ---
    public void EnterWeaponEquipMode(string weaponId)
    {
        _isWeaponEquipMode = true;
        _selectedWeaponForEquip = weaponId;

        foreach (var slot in formationSlots)
            slot.PlayEquipModeAnim(true, true);
    }

    public void OpenWeaponDetail(string weaponId)
    {
        if (_isWeaponEquipMode || _isEquipMode) CancelEquipMode();
        weaponDetailPopup.Open(weaponId);
    }

    public void OnUnequipHero(int slotIndex)
    {
        string heroName = BackendGameData.userData.formation[slotIndex];
        if (heroName.Equals("None")) return;

        CharacterUIManager.Instance.UnequipHero(heroName);
        if (BackendGameData.userData != null)
            BackendGameData.userData.formation[slotIndex] = "None";

        RefreshAll();
        WaveManager.Instance.MoveToStage(StageController.Instance.CurrentStage);
    }

    // 활성화된 영웅의 스탯을 갱신 (전투 중 장착 반영)
    private void RefreshHeroStats(string heroId)
    {
        if (BattleManager.Instance == null) return;

        foreach (var hero in BattleManager.Instance.ActiveHeroes)
        {
            if (hero.HeroId == heroId)
            {
                hero.RefreshStats();
                return;
            }
        }
    }
}