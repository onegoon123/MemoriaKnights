using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class HPBar : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Image _whiteBar; // 배경(감소 연출용)
    [SerializeField] private Image _redBar;   // 전경(실제 체력)
    [SerializeField] private RectTransform _rectTransform;

    [Header("Settings")]
    [SerializeField] private Vector3 _offset = new Vector3(0, 2.0f, 0); // 머리 위 오프셋
    [SerializeField] private float _reduceDuration = 0.5f; // 연출 시간

    private BaseCharacter _target;
    private RectTransform _canvasRect;
    private Camera _mainCamera;

    public void Initialize(BaseCharacter target, RectTransform canvasRect)
    {
        _target = target;
        _canvasRect = canvasRect;
        _mainCamera = Camera.main;

        if (_target != null)
        {
            // 초기화 시 게이지 100% 설정 (연출 없이 즉시 적용)
            float ratio = GetHpRatio();
            _redBar.fillAmount = ratio;
            _whiteBar.fillAmount = ratio;
        }

        UpdatePosition();
    }

    // 매니저 등에서 매 프레임 호출
    public void UpdatePosition()
    {
        if (_target == null || _mainCamera == null) return;

        // 1. 위치 동기화 (World -> UI)
        Vector2 viewportPos = _mainCamera.WorldToViewportPoint(_target.transform.position + _offset);
        Vector2 screenPos = new Vector2(
            ((viewportPos.x * _canvasRect.sizeDelta.x) - (_canvasRect.sizeDelta.x * 0.5f)),
            ((viewportPos.y * _canvasRect.sizeDelta.y) - (_canvasRect.sizeDelta.y * 0.5f))
        );
        _rectTransform.anchoredPosition = screenPos;

        // 2. 체력 UI 갱신
        UpdateHpState();
    }

    private void UpdateHpState()
    {
        float currentRatio = GetHpRatio();

        // 불필요한 연산 방지 (값 변화가 없으면 리턴)
        if (Mathf.Approximately(_redBar.fillAmount, currentRatio)) return;

        _redBar.fillAmount = currentRatio;

        // 트윈 충돌 방지
        DOTween.Kill(_whiteBar);

        if (_whiteBar.fillAmount > currentRatio)
        {
            // 데미지: WhiteBar가 서서히 감소
            _whiteBar.DOFillAmount(currentRatio, _reduceDuration)
                     .SetEase(Ease.OutQuad);
        }
        else
        {
            // 회복: 즉시 갱신
            _whiteBar.fillAmount = currentRatio;
        }
    }

    private float GetHpRatio()
    {
        // 0으로 나누기 방지 및 0~1 클램핑
        if (_target.MaxHpStat.Value <= 0) return 0f;
        return Mathf.Clamp01((float)(_target.CurrentHp / _target.MaxHpStat.Value));
    }
}