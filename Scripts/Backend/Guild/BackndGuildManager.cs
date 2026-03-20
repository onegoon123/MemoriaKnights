using UnityEngine;
using BackEnd;
using LitJson;
using System;
using System.Collections.Generic;

public class BackndGuildManager : MonoBehaviour
{
    public static BackndGuildManager Instance { get; private set; }
    public JsonData MyGuildInfo { get; private set; }
    public bool HasGuild => MyGuildInfo != null;
    public string MyPosition { get; private set; } = "member";
    public string MyUserInDate => Backend.UserInDate;

    private void Awake() => Instance = this;

    // --- 1. 내 정보 및 기본 기능 ---
    public void GetMyGuildInfo(Action onComplete = null)
    {
        Backend.Guild.GetMyGuildInfoV3(cb =>
        {
            MyGuildInfo = null;
            MyPosition = "member";

            if (cb.IsSuccess())
            {
                try
                {
                    var json = cb.GetFlattenJSON(); // Flatten 필수
                    if (json != null && json.Keys.Contains("guild"))
                    {
                        MyGuildInfo = json["guild"];
                        UpdateMyPosition();
                        if (BackndChatManager.Instance) BackndChatManager.Instance.JoinGuildChannel();
                    }
                }
                catch (Exception e) { Debug.LogWarning($"Parsing Error: {e.Message}"); }
            }
            onComplete?.Invoke();
        });
    }

    private void UpdateMyPosition()
    {
        try
        {
            if (MyGuildInfo == null || !MyGuildInfo.Keys.Contains("masterInDate")) return;

            string masterInDate = MyGuildInfo["masterInDate"].ToString();
            if (MyUserInDate == masterInDate) { MyPosition = "master"; return; }

            bool isVice = false;
            if (MyGuildInfo.Keys.Contains("viceMasterList") && MyGuildInfo["viceMasterList"].IsArray)
            {
                foreach (JsonData vice in MyGuildInfo["viceMasterList"])
                    if (vice["inDate"].ToString() == MyUserInDate) { isVice = true; break; }
            }
            MyPosition = isVice ? "viceMaster" : "member";
        }
        catch { MyPosition = "member"; }
    }

    public void CreateGuild(string name, int goods, Action onSuccess, Action<string> onFail)
    {
        Backend.Guild.CreateGuildV3(name, goods, cb =>
        {
            if (cb.IsSuccess()) GetMyGuildInfo(onSuccess);
            else onFail?.Invoke(cb.GetMessage());
        });
    }

    public void WithdrawGuild() => Backend.Guild.WithdrawGuildV3(cb => { if (cb.IsSuccess()) GetMyGuildInfo(); });

    // --- 2. 조회 기능 ---
    public void GetGuildList(Action<JsonData> onResult)
        => Backend.Guild.GetGuildListV3(20, cb => { if (cb.IsSuccess()) onResult?.Invoke(cb.FlattenRows()); });

    public void GetGuildMemberList(string guildInDate, Action<JsonData> onResult)
        => Backend.Guild.GetGuildMemberListV3(guildInDate, 100, cb => { if (cb.IsSuccess()) onResult?.Invoke(cb.FlattenRows()); });

    public void RequestJoinGuild(string guildInDate)
        => Backend.Guild.ApplyGuildV3(guildInDate, cb =>
        {
            if (!cb.IsSuccess())
                CommonPopupUI.Instance.ShowConfirm("안내", $"길드 가입에 실패했습니다. {cb.GetMessage()}");
            else if (cb.IsSuccess())
                CommonPopupUI.Instance.ShowConfirm("안내", $"길드 요청을 보냈습니다.");
        });

    // --- 3. 관리자 액션 (콜백 포함) ---
    public void DelegateMaster(string target, Action onSucc) => ActionV3(Backend.Guild.NominateMasterV3, target, onSucc, true);
    public void AppointViceMaster(string target, Action onSucc) => ActionV3(Backend.Guild.NominateViceMasterV3, target, onSucc, true);
    public void ReleaseViceMaster(string target, Action onSucc) => ActionV3(Backend.Guild.ReleaseViceMasterV3, target, onSucc, true);
    public void ExpelMember(string target, Action onSucc) => ActionV3(Backend.Guild.ExpelMemberV3, target, onSucc, false);

    // --- 4. 가입 관리 ---
    public void GetJoinRequestList(Action<JsonData> onResult)
        => Backend.Guild.GetApplicantsV3(cb => { if (cb.IsSuccess()) onResult?.Invoke(cb.FlattenRows()); });

    public void CheckJoinRequestCount(Action<int> onCount)
    {
        if (MyPosition == "member") { onCount?.Invoke(0); return; }
        Backend.Guild.GetApplicantsV3(cb => onCount?.Invoke(cb.IsSuccess() ? cb.FlattenRows().Count : 0));
    }

    public void AcceptJoinRequest(string target, Action onSucc) => ActionV3(Backend.Guild.ApproveApplicantV3, target, onSucc, false);
    public void RejectJoinRequest(string target, Action onSucc) => ActionV3(Backend.Guild.RejectApplicantV3, target, onSucc, false);

    // 내부 헬퍼
    private void ActionV3(Action<string, Backend.BackendCallback> func, string arg, Action onSucc, bool refreshInfo)
    {
        func(arg, cb => {
            if (cb.IsSuccess())
            {
                if (refreshInfo) GetMyGuildInfo(onSucc);
                else onSucc?.Invoke();
            }
        });
    }
}