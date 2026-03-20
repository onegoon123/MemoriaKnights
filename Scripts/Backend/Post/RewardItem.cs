using Extension.Number;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RewardItem : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI countText;

    public void SetItem(string itemId, int amount)
    {
        iconImage.sprite = Resources.Load<Sprite>($"Icon/{itemId}");
        Number number = amount;
        countText.text = number.ToString();
    }

    public void SetItem(string itemId, double amount)
    {
        iconImage.sprite = Resources.Load<Sprite>($"Icon/{itemId}");
        Number number = amount;
        countText.text = number.ToString();
    }
}
