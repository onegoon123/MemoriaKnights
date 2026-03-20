using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Utils;

public class GachaProbabilitySlot : MonoBehaviour
{
    [SerializeField] private Image characterImage;
    [SerializeField] private Image rarityImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI rarityText;
    [SerializeField] private TextMeshProUGUI percentText;

    [SerializeField] private Color[] rarityColors;

    public void SetInfo(GachaProbabilityItem item, GachaType type)
    {
        if (nameText != null) nameText.text = LocalizationUtils.Get(item.name);
        if (rarityText != null) rarityText.text = item.rarity.ToString();
        if (rarityImage != null) rarityImage.color = rarityColors[item.rarity-1];
        if (percentText != null) percentText.text = $"{item.percent}%";

        if (characterImage != null)
        {
            // Try loading sprite by Character ID first
            
            Sprite sprite = Resources.Load<Sprite>((type == GachaType.Character ? "Icon/" : "Weapons/") + item.id);
            
            // If not found, you might want to try by Name (optional, uncomment if needed)
            // if (sprite == null) sprite = Resources.Load<Sprite>(item.characterName);

            if (sprite != null)
            {
                characterImage.sprite = sprite;
                characterImage.gameObject.SetActive(true);
            }
            else
            {
                // Hide image if not found, or set a default sprite
                characterImage.gameObject.SetActive(false);
                // Debug.LogWarning($"Sprite not found for CharacterID: {item.characterID}");
            }
        }
    }
}
