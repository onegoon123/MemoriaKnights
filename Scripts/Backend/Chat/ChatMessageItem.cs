using UnityEngine;
using TMPro;
using UnityEngine.UI;
using BackndChat; // MessageInfo 사용
using System.Text.RegularExpressions; // 영어 감지용
using Utils;

public class ChatMessageItem : MonoBehaviour
{
    [Header("Groups")]
    public GameObject normalGroup;  // 일반 말풍선 부모
    public GameObject noticeGroup;  // 공지(알림) 부모

    [Header("Normal UI")]
    public TextMeshProUGUI nameText;
    public Button nameTextBtn;      // 닉네임 클릭 (프로필)
    public TextMeshProUGUI msgText;
    public Button translateBtn;     // 메시지 텍스트를 감싸고 있는 버튼 (투명 버튼 권장)

    [Header("Notice UI")]
    public TextMeshProUGUI noticeText;

    // 내부 데이터 저장
    private MessageInfo _messageInfo;
    private bool _isTranslated;

    public void SetData(MessageInfo info, bool isMine, bool isNotice)
    {
        _messageInfo = info;
        _isTranslated = false; // 재사용 시 초기화

        normalGroup.SetActive(!isNotice);
        noticeGroup.SetActive(isNotice);

        if (isNotice)
        {
            // [NOTICE] 태그 제거 후 출력
            noticeText.text = info.Message.Replace(BackndChatManager.NOTICE_TAG, "");
        }
        else
        {
            nameText.text = info.GamerName;

            // 1. 영어 포함 여부 확인 (자신이 보낸 메시지도 번역이 필요하면 !isMine 조건 제거)
            bool hasEnglish = ContainsEnglish(info.Message);

            if (hasEnglish/* && !isMine*/)
            {
                // 2. 텍스트 뒤에 (번역) 꼬리표 붙이기 (노란색 등으로 강조)
                msgText.text = $"{info.Message} <size=80%><color=#FFD700>{LocalizationUtils.Get("LABEL_TRANSLATED")}</color></size>";

                // 3. 번역 버튼 활성화 및 리스너 연결
                translateBtn.interactable = true;
                translateBtn.onClick.RemoveAllListeners();
                translateBtn.onClick.AddListener(OnClickTranslate);
            }
            else
            {
                // 번역 불필요 시 원본만 표시하고 버튼 기능 끄기
                msgText.text = info.Message;
                translateBtn.interactable = false;
                translateBtn.onClick.RemoveAllListeners();
            }

            nameText.color = isMine ? Color.green : Color.white;

            // 닉네임 버튼 연결 (프로필 보기)
            if (nameTextBtn != null)
            {
                nameTextBtn.onClick.RemoveAllListeners();
                nameTextBtn.onClick.AddListener(() =>
                {
                    if (BackndFriendManager.Instance != null)
                        BackndFriendManager.Instance.OpenProfile(info.GamerName, info);
                });
            }
        }
    }

    // 번역 버튼 클릭 시 호출
    private void OnClickTranslate()
    {
        if (_isTranslated) return; // 이미 번역했으면 패스

        // 로딩 표시
        string originalText = _messageInfo.Message;
        msgText.text = LocalizationUtils.Get("MSG_TRANSLATING");

        // BackndChatManager를 통해 번역 요청 (설정에 따라 로컬/뒤끝 자동 분기)
        BackndChatManager.Instance.RequestTranslate(_messageInfo, "ko",
            (result) =>
            {
                // 성공 시 텍스트 교체
                msgText.text = result;
                _isTranslated = true;
                translateBtn.interactable = false; // 번역 후 클릭 방지 (원하면 원본보기 기능으로 변경 가능)
            },
            (error) =>
            {
                // 실패 시 원본 + 에러 메시지 복구
                msgText.text = $"{originalText} <color=red>{LocalizationUtils.Get("LABEL_FAILED")}</color>";
                Debug.LogError(error);
            }
        );
    }

    // 정규표현식으로 영어 알파벳 포함 여부 확인
    private bool ContainsEnglish(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        // [a-zA-Z] : 영어 대소문자가 하나라도 포함되어 있으면 true
        return Regex.IsMatch(text, "[a-zA-Z]");
    }
}