using AssetKits.ParticleImage;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GachaResultSlot : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private Image rarityImage;
    [SerializeField] private GameObject slotObject;
    [SerializeField] private GameObject maskObject;
    [SerializeField] private GameObject pieceObject;
    [SerializeField] private ParticleImage resultParticle;
    [SerializeField] private Color[] rarityColors;

    public void SetInfo(string id, GachaType type, bool isNewItem)
    {
        if (iconImage != null)
        {
            string path = type == GachaType.Character ? "Icon/" + id : "Weapons/" + id; ;
            Sprite sprite = Resources.Load<Sprite>(path);

            if (sprite != null)
            {
                iconImage.sprite = sprite;
                iconImage.gameObject.SetActive(true);
            }
            else
            {
                iconImage.gameObject.SetActive(false);
            }
        }

        slotObject.SetActive(false);
        maskObject.SetActive(false);
        pieceObject.SetActive(!isNewItem);

        if (type == GachaType.Character)
        {
            int rarity = DataTable.Characters[id].rarity;
            rarityImage.color = rarityColors[rarity-1];
            resultParticle.startColor = rarityColors[rarity-1];
        }
        else
        {
            int rarity = DataTable.Weapons[id].rarity;
            rarityImage.color = rarityColors[rarity-1];
            resultParticle.startColor = rarityColors[rarity-1];
        }

    }

    public void Show()
    {
        if (slotObject.activeSelf) return;
        slotObject.SetActive(true);
        maskObject.SetActive(true);
        resultParticle.Play();
        rarityImage.transform.localScale = Vector3.zero;
        rarityImage.transform.DOScale(1, 0.25f);
    }
}
