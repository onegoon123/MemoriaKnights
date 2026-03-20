using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class GuildListItem : MonoBehaviour
{
    public TextMeshProUGUI nameText, countText;
    public Button joinBtn;

    public void SetData(string name, int count, string inDate, Action<string> onJoin)
    {
        nameText.text = name;
        countText.text = $"{count}명";
        joinBtn.onClick.RemoveAllListeners();
        joinBtn.onClick.AddListener(() => onJoin?.Invoke(inDate));
    }
}