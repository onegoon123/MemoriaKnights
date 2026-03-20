using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BackEnd;
using LitJson;
using System;
using Utils;

public class BackendCoupon : MonoBehaviour
{
    public void ShowCouponPopup()
    {
        CommonPopupUI.Instance.ShowInput(
            LocalizationUtils.Get("TITLE_COUPON_INPUT"),
            "",
            string.Empty,
            (couponNumber) =>
            {
                if (string.IsNullOrEmpty(couponNumber)) return;
                UseCoupon(couponNumber);
            }
        );
    }

    private void UseCoupon(string couponNumber)
    {
        Debug.Log($"쿠폰 사용 시도: {couponNumber}");

        Backend.Coupon.UseCoupon(couponNumber, bro =>
        {
            if (bro.IsSuccess())
            {
                Debug.Log("쿠폰 사용 성공");

                JsonData json = bro.GetFlattenJSON();
                // 쿠폰 보상 처리
                if (json.ContainsKey("itemObject") && json["itemObject"].Count > 0)
                {
                    SaveCouponToLocal(json["itemObject"]);
                }

                // 데이터 저장 및 갱신
                BackendGameData.Instance.UpdateUserData();

                // 결과 알림
                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_NOTICE"), LocalizationUtils.Get("MSG_COUPON_REWARD_CLAIMED"), () => { });
            }
            else
            {
                Debug.LogError($"쿠폰 사용 실패: {bro}");

                string msg = bro.GetMessage();
                // 에러 메시지 가공이 필요하다면 여기서 처리

                CommonPopupUI.Instance.ShowConfirm(LocalizationUtils.Get("TITLE_ERROR"), LocalizationUtils.Get("MSG_COUPON_USE_FAIL"), () => { });
            }
        });
    }

    private void SaveCouponToLocal(JsonData items)
    {
        if (items == null || items.Count <= 0) return;

        foreach (JsonData itemJson in items)
        {
            if (itemJson.ContainsKey("item") && itemJson["item"].ContainsKey("itemId"))
            {
                string itemId = itemJson["item"]["itemId"].ToString();
                int itemCount = int.Parse(itemJson["itemCount"].ToString());

                if (itemId == "Gold")
                {
                    BackendGameData.userData.gold += itemCount;
                    Debug.Log($"골드 획득: {itemCount}");
                }
                else if (itemId == "Diamond")
                {
                    BackendGameData.userData.diamond += itemCount;
                    Debug.Log($"다이아 획득: {itemCount}");
                }
                else if (itemId == "ChatEnergy")
                {
                    ChatEnergyManager.AddEnergy(itemCount, (s, b) => { if (s) BackendGameData.userData.chatEnergy = b; });
                    Debug.Log($"챗 에너지 획득: {itemCount}");
                }
                else
                {
                    // 기타 아이템 처리
                    Debug.Log($"기타 아이템 획득: {itemId} ({itemCount})");
                    // Inventory.Add(itemId, itemCount);
                }
            }
            else
            {
                Debug.LogWarning("알 수 없는 쿠폰 아이템 형식입니다.");
            }
        }
    }
}
