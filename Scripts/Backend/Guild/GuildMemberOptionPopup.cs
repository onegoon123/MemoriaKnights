using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class GuildMemberOptionPopup : MonoBehaviour
{
    public GameObject root;
    public TextMeshProUGUI title;
    public Button btnDelegate, btnAppointVice, btnReleaseVice, btnExpel, btnClose;

    public void Init() => btnClose.onClick.AddListener(Close);

    public void Open(string targetNick, string targetInDate, string targetPos, string myPos, Action onComplete)
    {
        root.SetActive(true);
        title.text = $"{targetNick} 관리";

        // 버튼 초기화
        btnDelegate.gameObject.SetActive(false);
        btnAppointVice.gameObject.SetActive(false);
        btnReleaseVice.gameObject.SetActive(false);
        btnExpel.gameObject.SetActive(false);

        // 권한 로직
        void Act(Action method) { method(); Close(); onComplete?.Invoke(); }

        // 리스너 재연결
        btnDelegate.onClick.RemoveAllListeners();
        btnDelegate.onClick.AddListener(() => BackndGuildManager.Instance.DelegateMaster(targetInDate, () => Act(() => { })));

        btnAppointVice.onClick.RemoveAllListeners();
        btnAppointVice.onClick.AddListener(() => BackndGuildManager.Instance.AppointViceMaster(targetInDate, () => Act(() => { })));

        btnReleaseVice.onClick.RemoveAllListeners();
        btnReleaseVice.onClick.AddListener(() => BackndGuildManager.Instance.ReleaseViceMaster(targetInDate, () => Act(() => { })));

        btnExpel.onClick.RemoveAllListeners();
        btnExpel.onClick.AddListener(() => BackndGuildManager.Instance.ExpelMember(targetInDate, () => Act(() => { })));

        // 버튼 활성화 규칙
        if (myPos == "master")
        {
            if (targetPos == "member")
            {
                btnDelegate.gameObject.SetActive(true);
                btnAppointVice.gameObject.SetActive(true);
                btnExpel.gameObject.SetActive(true);
            }
            else if (targetPos == "viceMaster")
            {
                btnDelegate.gameObject.SetActive(true);
                btnReleaseVice.gameObject.SetActive(true);
                btnExpel.gameObject.SetActive(true);
            }
        }
        else if (myPos == "viceMaster" && targetPos == "member")
        {
            btnExpel.gameObject.SetActive(true);
        }
    }

    public void Close() => root.SetActive(false);
}