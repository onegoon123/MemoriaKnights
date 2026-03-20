using UnityEngine;
using UnityEngine.UI;

public class ProfileIconSlot : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject selectObj;
    [SerializeField] private GameObject lockObj;
    [SerializeField] private Button btn;

    public string IconId { get; private set; }

    public void Setup(string iconId, bool isUnlocked, bool isSelected, System.Action<string> onClick)
    {
        IconId = iconId;
        
        string path = (iconId == "Default") ? "Icon/DefaultProfile" : $"Icon/{iconId}";
        iconImage.sprite = Resources.Load<Sprite>(path);

        lockObj.SetActive(!isUnlocked);
        selectObj.SetActive(isSelected);
        btn.interactable = isUnlocked;

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => onClick?.Invoke(IconId));
    }

    public void SetSelected(bool isSelected) => selectObj.SetActive(isSelected);
}