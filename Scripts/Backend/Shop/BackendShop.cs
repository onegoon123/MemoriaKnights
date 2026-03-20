using System;
using UnityEngine;
using BackEnd;
using Utils;

public class BackendShop
{
    // 로컬 재화 구매 (골드/다이아) 처리
    public static void BuyItem(string shopId)
    {
        if (!DataTable.Shop.Contains(shopId))
        {
            CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_ERROR"), LocalizationUtils.Get("MSG_PRODUCT_NOT_EXIST"));
            return;
        }

        ShopChartData item = DataTable.Shop[shopId];

        Debug.Log($"구매 시도: {item.itemId} (비용: {item.costNum} {item.costType})");

        switch (item.costType)
        {
            case "Gold":
            case "Diamond":
                ProcessCurrencyPurchase(item);
                break;
            case "IAP":
                ProcessIAPPurchase(item);
                break;
            case "AD":
                ProcessAdPurchase(item);
                break;
            default:
                Debug.LogError($"알 수 없는 재화 타입: {item.costType}");
                break;
        }
    }

    private static void ProcessCurrencyPurchase(ShopChartData item)
    {
        // 1. 재화 부족 체크
        if (item.costType == "Gold")
        {
            if (BackendGameData.userData.gold < item.costNum)
            {
                CommonPopupUI.Instance.ShowNotice(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_NOT_ENOUGH_GOLD"), () =>
                {
                    ShopUI.Instance.OnClickCategory("Gold");
                }, null);
                return;
            }

            BackendGameData.userData.gold -= item.costNum;
        }
        else if (item.costType == "Diamond")
        {
            if (BackendGameData.userData.diamond < item.costNum)
            {
                CommonPopupUI.Instance.ShowNotice(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_NOT_ENOUGH_DIAMOND"), () =>
                {
                    ShopUI.Instance.OnClickCategory("Diamond");
                }, null);
                return;
            }
            BackendGameData.userData.diamond -= item.costNum;
        }

        // 2. 보상 지급
        GiveReward(item.itemId, item.itemNum);
        BackendGameData.Instance.UpdateUserData();

        // Chat Event Log
        int priority = (item.costType == "Diamond" || item.costType == "IAP") ? 3 : 4;
        ChatState.AddEventLog($"Shop Purchase: [{LocalizationUtils.Get(item.name)}] (Cost: {item.costNum} {item.costType})", priority);
    }

    private static void ProcessIAPPurchase(ShopChartData item)
    {
        // IAPManager를 통해 구매 프로세스 시작
        IAPManager.Purchase(item.shopId);
    }

    private static void ProcessAdPurchase(ShopChartData item)
    {
        AdMobManager.ShowRewardedAd((reward) =>
        {
            // 광고 시청 완료 콜백
            Debug.Log($"광고 시청 완료. 보상 지급: {item.itemId} x {item.itemNum}");

            var bro = Backend.Utils.GetServerTime();
            if (bro.IsSuccess())
            {
                string serverTimeStr = bro.GetReturnValuetoJSON()["utcTime"].ToString();
                DateTime serverTime = DateTime.Parse(serverTimeStr);
                BackendGameData.userData.lastAdWatchDate = serverTime.ToString();
            }
            else
            {
                BackendGameData.userData.lastAdWatchDate = DateTime.Now.ToString();
            }
            GiveReward(item.itemId, item.itemNum);
            GameEvents.OnAdWatched?.Invoke();
            BackendGameData.Instance.UpdateUserData();

            // Chat Event Log
            ChatState.AddEventLog($"Ad Reward: [{LocalizationUtils.Get(item.name)}] Obtained!", 4);
        });
    }

    // 보상 지급 공통 로직
    public static void GiveReward(string itemId, double amount)
    {
        switch (itemId)
        {
            case "Gold":
                BackendGameData.userData.gold += amount;
                break;
            case "Diamond":
                BackendGameData.userData.diamond += amount;
                break;
            case "ChatEnergy":
                // [Security] 서버에서 관리
                ChatEnergyManager.AddEnergy((int)amount, (success, newBalance) =>
                {
                    if (success)
                    {
                        BackendGameData.userData.chatEnergy = newBalance; // UI 동기화
                        Debug.Log($"[ChatEnergy] 서버 추가 성공: {newBalance}");
                    }
                });
                break;
            case "ADCancel":
                BackendGameData.userData.isAdRemove = true;
                break;
            default:
                Debug.LogWarning($"아직 구현되지 않은 보상 타입: {itemId}");
                break;
        }
        CommonPopupUI.Instance.ShowItemReward(LocalizationUtils.Get("TITLE_PURCHASE_COMPLETE"), itemId, amount);
    }
}
