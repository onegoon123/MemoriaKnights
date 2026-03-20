using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Threading.Tasks;
using System;

public class ShopUI : MonoBehaviour, IMenu
{
    public static ShopUI Instance;

    [Header("UI References")]
    [SerializeField] private GameObject windowRoot;
    [SerializeField] private Transform contentParent;
    [SerializeField] private ShopItem shopItemPrefab;

    private List<ShopItem> _spawnedItems = new List<ShopItem>();

    [NonSerialized]
    public string category = "Diamond";

    private void Awake()
    {
        Instance = this;
        windowRoot.SetActive(false);
    }

    private void Start()
    {
        GameEvents.OnAdWatched += OnAdWatched;
    }

    private void OnDestroy()
    {
        GameEvents.OnAdWatched -= OnAdWatched;
    }

    private void OnAdWatched()
    {
        // 광고 시청 후 상점 목록 갱신 (이미 생성된 아이템들 다시 그리기)
        GenerateShopItems(true);
    }

    private void GenerateShopItems(bool force = false)
    {
        // 이미 생성되었고 강제 갱신이 아니면 최적화를 위해 스킵
        if (!force && _spawnedItems.Count > 0)
        {
            // 갱신이 필요하다면 별도 로직 추가 (예: 아이템 상태 업데이트)
            return;
        }

        // 기존 아이템 제거 (혹시 모르니 방어 코드)
        foreach (var item in _spawnedItems)
        {
            if (item != null) Destroy(item.gameObject);
        }
        _spawnedItems.Clear();

        if (DataTable.Shop == null) return;

        foreach (var data in DataTable.Shop)
        {
            if (data.shopId.Equals("adcancel") && BackendGameData.userData.isAdRemove)
                continue;

            // [Change] 광고 상품도 일단 생성하고, 표시 단계(OnClickCategory)에서 필터링
            // if (data.costType.Equals("AD")) ...

            ShopItem newItem = Instantiate(shopItemPrefab, contentParent);
            newItem.Setup(data);
            _spawnedItems.Add(newItem);
        }

        // 기본적으로 첫 번째 카테고리나 전체를 보여줌
        OnClickCategory(category);
    }

    public void OnClickCategory(string category)
    {
        this.category = category;

        foreach (var item in _spawnedItems)
        {
            if (item == null) continue;

            // 1. 카테고리 체크
            bool isCategoryMatch = category.Equals("All") || item.Data.category.Equals(category);

            // 2. 광고 상품 가용성 체크 (매번 갱신)
            bool isAdAvailable = true;
            if (item.Data.costType.Equals("AD"))
            {
                isAdAvailable = AdMobManager.CheckAdAvailability();
            }

            if (isCategoryMatch && isAdAvailable)
            {
                item.gameObject.SetActive(true);
            }
            else
            {
                item.gameObject.SetActive(false);
            }
        }
    }

    public async void OnMenuOpen()
    {
        // 데이터가 아직 로드 안됐으면 로드 후 그리기 (DataTable 확인)
        if (DataTable.Shop == null || DataTable.Shop.Count == 0)
        {
            Debug.Log("Shop 데이터 초기화 시도...");
            DataTable.Initialize();
        }

        if (IAPManager.IsInitialized == false) IAPManager.Initialize();
        if (AdMobManager.IsRewardedInitialized == false) await AdMobManager.InitializeRewarded();

        GenerateShopItems();

        // [Add] 상점을 열 때마다 가시성 갱신 (광고 쿨타임 해제 등 반영)
        OnClickCategory(category);

        // 메뉴 열릴 때 마다 상태 갱신이 필요하면 여기서 처리
        // 예: UI Refresh
    }

    public void OnMenuClose()
    {
    }
}
