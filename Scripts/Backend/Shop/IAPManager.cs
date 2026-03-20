using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using System.Linq;
using BackEnd;
using LitJson;

using TMPro;

public class IAPManager : IStoreListener
{
    private static IAPManager _instance;
    public static IAPManager Instance
    {
        get
        {
            if (_instance == null) _instance = new IAPManager();
            return _instance;
        }
    }

    public static bool IsInitialized { get; private set; }
    private static IStoreController m_StoreController;
    private static IExtensionProvider m_StoreExtensionProvider;
    private static List<Product> _cachedProducts = new List<Product>();

    public static void Initialize()
    {
        if (IsInitialized) return;

        var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

        if (DataTable.Shop != null)
        {
            foreach (var shopData in DataTable.Shop)
            {
                if (shopData.costType.Equals("IAP") == false) continue;

                if (shopData.shopId.Equals("adcancel"))
                    builder.AddProduct(shopData.shopId, ProductType.NonConsumable);
                else
                    builder.AddProduct(shopData.shopId, ProductType.Consumable);
            }
        }

        UnityPurchasing.Initialize(Instance, builder);
    }

    // IStoreListener Implementation
    public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
    {
        Debug.Log("IAP Initialized");
        m_StoreController = controller;
        m_StoreExtensionProvider = extensions;
        _cachedProducts = controller.products.all.ToList();
        IsInitialized = true;

        foreach (var product in _cachedProducts)
        {
            Debug.Log($"Product: {product.definition.id}, Price: {product.metadata.localizedPriceString}");
        }

        CheckAdRemoveOwnership();
    }

    public void OnInitializeFailed(InitializationFailureReason error)
    {
        Debug.LogError($"IAP Initialization Failed: {error}");
    }

    public void OnInitializeFailed(InitializationFailureReason error, string message)
    {
        Debug.LogError($"IAP Initialization Failed: {error}, Message: {message}");
    }

    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
    {
        Debug.Log($"Processing Purchase: {args.purchasedProduct.definition.id}");

        var product = args.purchasedProduct;
        string productId = product.definition.id;

        if (DataTable.Shop.Contains(productId))
        {
            ShopChartData shopData = DataTable.Shop[productId];

            if (productId.Equals("adcancel"))
            {
                // [Security] 영수증 검증
                ValidateReceipt(product, (isValid) =>
                {
                    if (isValid)
                    {
                        if (BackendGameData.userData != null) BackendGameData.userData.isAdRemove = true;
                        Debug.Log("[IAP] 광고 제거 구매 검증 성공. isAdRemove = true");
                    }
                    else
                    {
                        Debug.LogError("[IAP] 광고 제거 영수증 검증 실패.");
                    }
                });
                return PurchaseProcessingResult.Complete;
            }
            else
            {
                BackendShop.GiveReward(shopData.itemId, shopData.itemNum);
                Debug.Log($"[IAP] {shopData.itemNum} {shopData.itemId} 지급 완료.");

                BackendGameData.Instance.GameDataUpdate((success, msg) =>
                {
                    if (success) Debug.Log("[IAP] Data saved.");
                    else Debug.LogError($"[IAP] UserData Save Failed: {msg}");
                });
            }
        }
        else
        {
            Debug.LogWarning($"[IAP] 정의되지 않은 상품: {productId}");
        }

        return PurchaseProcessingResult.Complete;
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
    {
        Debug.LogError($"Purchase Failed: {product.definition.id}, Reason: {failureReason}");
    }

    // Public Methods
    public static void Purchase(string productId)
    {
        if (IsInitialized && m_StoreController != null)
        {
            Product product = m_StoreController.products.WithID(productId);
            if (product != null && product.availableToPurchase)
            {
                Debug.Log($"Initiating purchase for {productId}");
                m_StoreController.InitiatePurchase(product);
            }
            else
            {
                Debug.LogError("Product not found or not available");
            }
        }
        else
        {
            Debug.LogError("IAP Not Initialized");
        }
    }

    public static string GetProductPrice(string productId)
    {
        if (m_StoreController == null) return "-";
        var product = m_StoreController.products.WithID(productId);
        return product != null ? product.metadata.localizedPriceString : "-";
    }

    // [Check Ownership]
    // callback: true = 소유 확인, false = 미소유, null = 검증 불필요(영수증 없음/조건 미충족)
    public static void CheckAdRemoveOwnership(Action<bool?> callback = null)
    {
        if (BackendGameData.userData == null || m_StoreController == null)
        {
            callback?.Invoke(null); // 검증 불가
            return;
        }

        var product = m_StoreController.products.WithID("adcancel");

        // 5.x 대응: receipt 문자열 확인 (hasReceipt는 deprecated)
        if (product != null && !string.IsNullOrEmpty(product.receipt))
        {
            ValidateReceipt(product, (isValid) =>
            {
                if (isValid)
                {
                    BackendGameData.userData.isAdRemove = true;
                    Debug.Log("[IAP] 광고 제거 소유 확인 (검증 성공)");
                }
                else
                {
                    BackendGameData.userData.isAdRemove = false;
                }
                callback?.Invoke(isValid);
            });
        }
        else
        {
            // 영수증 없음 = 미구매
            callback?.Invoke(null);
        }
    }

    // [Receipt Validation]
    private static void ValidateReceipt(Product product, System.Action<bool> onComplete)
    {
        if (Application.isEditor)
        {
            Debug.Log("[IAP] 에디터 환경: 검증 Pass");
            onComplete?.Invoke(true);
            return;
        }

        try
        {
            // Unity IAP Receipt Parsing
            JsonData receiptJson = JsonMapper.ToObject(product.receipt);
            string store = receiptJson["Store"].ToString();
            string payload = receiptJson["Payload"].ToString();

            // Android
            if (store.Equals("GooglePlay"))
            {
                JsonData payloadJson = JsonMapper.ToObject(payload);
                string jsonStr = payloadJson["json"].ToString();
                string signature = payloadJson["signature"].ToString();

                Backend.Receipt.IsValidateGooglePurchase(jsonStr, signature, "AdSkipVerification", bro =>
                {
                    if (bro.IsSuccess())
                    {
                        onComplete?.Invoke(true);
                    }
                    else
                    {
                        // [Fix] 이미 사용된 영수증(409)도 유효한 구매로 인정 (재접속/재설치 시)
                        // ErrorCode: ForbiddedError, StatusCode: 409, Message: "already used verification information"
                        string statusCode = bro.GetStatusCode();
                        if (statusCode == "409")
                        {
                            Debug.Log("[IAP] 이미 검증된 영수증입니다. (소유권 인정)");
                            onComplete?.Invoke(true);
                        }
                        else
                        {
                            Debug.LogError($"[IAP] Google Receipt Error: {bro}");
                            onComplete?.Invoke(false);
                        }
                    }
                });
            }
            // iOS
            else if (store.Equals("AppleAppStore"))
            {
                Backend.Receipt.IsValidateApplePurchase(payload, "AdSkipVerification", bro =>
               {
                   if (bro.IsSuccess())
                   {
                       onComplete?.Invoke(true);
                   }
                   else
                   {
                       string statusCode = bro.GetStatusCode();
                       if (statusCode == "409")
                       {
                           Debug.Log("[IAP] 이미 검증된 영수증입니다. (소유권 인정)");
                           onComplete?.Invoke(true);
                       }
                       else
                       {
                           Debug.LogError($"[IAP] Apple Receipt Error: {bro}");
                           onComplete?.Invoke(false);
                       }
                   }
               });
            }
            else
            {
                Debug.LogWarning($"[IAP] 미지원 스토어 영수증: {store}");
                onComplete?.Invoke(false);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Receipt parsing failed: {e.Message}. Trying raw payload...");
            onComplete?.Invoke(false);
        }
    }
}