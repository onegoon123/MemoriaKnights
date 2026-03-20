using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Utils;

public class ModelListItem : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private GameObject costObject;
    [SerializeField] private Button selectButton;

    private ChatModelData data;
    private System.Action<string> onSelectCallback;

    public void Setup(ChatModelData data, System.Action<string> onSelect)
    {
        this.data = data;
        this.onSelectCallback = onSelect;

        // UI Update
        if (nameText != null) nameText.text = LocalizationUtils.Get(data.modelName);
        if (infoText != null) infoText.text = LocalizationUtils.Get("AIModel", data.modelInfo);
        if (costText != null)
        {
            if (data.energyCost == 0)
            {
                costText.text = LocalizationUtils.Get("MSG_DAILY_FREE_10");
                costObject.SetActive(false);
            }
            else
                costText.text = $"{data.energyCost}";
        }

        // Button Listener
        selectButton.onClick.RemoveAllListeners();
        selectButton.onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        onSelectCallback?.Invoke(data.modelID);
    }
}
