using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Extension.Number;

public class AttendanceSlot : MonoBehaviour
{
    public Image itemIcon;
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI amountText;
    public GameObject checkMark; // 수령 완료 표시 (Overlay)
    public GameObject activeHighlight; // 오늘/현재 표시 (Overlay)
    public Image bgImage; // 수령 시 배경 어둡게 처리 등

    public void Setup(int dayIndex, Managers.AttendanceReward reward, bool isClaimed, bool isToday)
    {
        dayText.text = $"Day {dayIndex + 1}";
        Number number = reward.amount;
        amountText.text = number.ToString();

        itemIcon.sprite = Resources.Load<Sprite>("Icon/" + reward.itemId);

        if (checkMark != null) checkMark.SetActive(isClaimed);
        if (activeHighlight != null) activeHighlight.SetActive(isToday && !isClaimed); // 오늘이면서 아직 안 받았을 때 강조

        // 수령했다면 배경색 변경 등
        if (bgImage != null)
        {
            bgImage.color = isClaimed ? Color.gray1 : Color.clear;
        }
    }
}
