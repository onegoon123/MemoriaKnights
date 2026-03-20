using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Utils;

public class LeaderboardItem : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI txtRank;
    [SerializeField] private TextMeshProUGUI txtNickname;
    [SerializeField] private TextMeshProUGUI txtScore;
    [SerializeField] private Image bgImage;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color myColor = new Color(0.8f, 1f, 0.8f);

    public void SetData(LeaderboardData data)
    {
        if (data == null) return;

        if (txtRank != null) txtRank.text = $"{data.rank}";
        if (txtNickname != null) txtNickname.text = data.nickname;
        if (txtScore != null) txtScore.text = LocalizationUtils.Get("STAGE_FORMAT", data.score);

        if (BackEnd.Backend.UserNickName == data.nickname)
        {
            if (bgImage != null) bgImage.color = myColor;
        }
        else
        {
            if (bgImage != null) bgImage.color = normalColor;
        }
    }
}
