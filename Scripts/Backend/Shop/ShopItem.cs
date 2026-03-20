using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Extension.Number;
using Utils;

public class ShopItem : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private Image itemImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Image costImage;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private Button buyButton;

    public ShopChartData Data { get; private set; }
    private string shopId;

    public void Setup(ShopChartData data)
    {
        Data = data;
        shopId = data.shopId;


        // 아이템 표시
        Sprite itemSprite = Resources.Load<Sprite>("Icon/" + data.itemId);
        if (itemSprite != null) itemImage.sprite = itemSprite;
        else itemImage.gameObject.SetActive(false);

        // 상품 이름 표시
        nameText.text = LocalizationUtils.Get(data.name);

        // 비용 표시
        if (data.costType == "IAP")
        {
            string price = IAPManager.GetProductPrice(data.shopId);
            costText.text = price;
            costImage.gameObject.SetActive(false);
        }
        else if (data.costType == "AD")
        {
            costText.text = "";
            costImage.gameObject.SetActive(false);
        }
        else
        {
            // Gold / Diamond
            Number number = data.costNum;
            costText.text = number.ToString();
            Sprite costSprite = Resources.Load<Sprite>("Icon/" + data.costType);
            if (costSprite != null) costImage.sprite = costSprite;
            costImage.gameObject.SetActive(true);
        }

        buyButton.onClick.RemoveAllListeners();
        buyButton.onClick.AddListener(OnBuyClick);
    }

    private void OnBuyClick()
    {
        BackendShop.BuyItem(shopId);
    }
}
