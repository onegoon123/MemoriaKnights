using UnityEngine;
using TMPro;
using Extension.Number;

public class CurrencyUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private TextMeshProUGUI diamondText;
    [SerializeField] private TextMeshProUGUI chatEnergyText;

    private void Start()
    {
        // 이벤트 등록
        BackendGameData.AddUserDataInitializedEvent(HandleUserDataInitialized);
    }

    private void OnDestroy()
    {
        if (BackendGameData.userData != null)
        {
            BackendGameData.userData.OnGoldChange -= UpdateGold;
            BackendGameData.userData.OnDiamondChange -= UpdateDiamond;
            BackendGameData.userData.OnChatEnergyChange -= UpdateChatEnergy;
        }
    }

    private void HandleUserDataInitialized()
    {
        RegisterUserDataEvents();
        UpdateUI(BackendGameData.userData.gold, BackendGameData.userData.diamond, BackendGameData.userData.chatEnergy);
    }

    private void RegisterUserDataEvents()
    {
        // 기존 이벤트 제거 및 새 이벤트 등록
        if (goldText != null)
        {
            BackendGameData.userData.OnGoldChange -= UpdateGold;
            BackendGameData.userData.OnGoldChange += UpdateGold;
        }
        if (diamondText != null)
        {
            BackendGameData.userData.OnDiamondChange -= UpdateDiamond;
            BackendGameData.userData.OnDiamondChange += UpdateDiamond;
        }
        if (chatEnergyText != null)
        {
            BackendGameData.userData.OnChatEnergyChange -= UpdateChatEnergy;
            BackendGameData.userData.OnChatEnergyChange += UpdateChatEnergy;
        }
    }

    private void UpdateUI(double gold, double diamond, int chatEnergy)
    {
        UpdateGold(gold);
        UpdateDiamond(diamond);
        UpdateChatEnergy(chatEnergy);
    }

    private void UpdateGold(double gold)
    {
        if (goldText != null)
        {
            Number num = gold;
            goldText.text = num.ToString();
        }
    }

    private void UpdateDiamond(double diamond)
    {
        if (diamondText != null)
        {
            Number num = diamond;
            diamondText.text = num.ToString();
        }
    }

    private void UpdateChatEnergy(int energy)
    {
        if (chatEnergyText != null)
        {
            chatEnergyText.text = energy.ToString();
        }
    }
}
