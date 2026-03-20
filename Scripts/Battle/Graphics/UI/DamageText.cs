using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using TMPro;
using UnityEngine;

public class DamageText : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _text; // UI용 TMP
    [SerializeField] private RectTransform _rectTransform;
    [SerializeField] private float _floatSpeed = 100f; // 위로 뜨는 속도 (픽셀 단위)
    [SerializeField] private float _fadeDuration = 1.0f;

    private RectTransform _canvasRect; // 좌표 계산용
    private CancellationTokenSource _cts;

    private void OnEnable()
    {
        if (_cts != null) _cts.Dispose();
        _cts = new CancellationTokenSource();
    }

    private void OnDisable()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }
    }

    // 초기화: 데미지와 "월드 좌표"를 받음
    public void Initialize(double damage, Vector3 worldPos, RectTransform canvasRect)
    {
        _canvasRect = canvasRect;
        _text.text = Math.Round(damage).ToString();
        _text.alpha = 1f;

        // 1. 월드 좌표 -> 스크린(캔버스) 좌표로 변환
        SetStartPosition(worldPos);

        if (_cts != null) AnimateFloating(_cts.Token).Forget();
    }

    private void SetStartPosition(Vector3 worldPos)
    {
        // 머리 위 조금 위쪽으로 보정 (+1.5f)
        Vector2 viewportPos = Camera.main.WorldToViewportPoint(worldPos + Vector3.up * 1.5f);

        // 뷰포트(0~1) -> 캔버스 앵커 포지션 변환 공식
        Vector2 screenPos = new Vector2(
            ((viewportPos.x * _canvasRect.sizeDelta.x) - (_canvasRect.sizeDelta.x * 0.5f)),
            ((viewportPos.y * _canvasRect.sizeDelta.y) - (_canvasRect.sizeDelta.y * 0.5f))
        );

        _rectTransform.anchoredPosition = screenPos;
    }

    private async UniTaskVoid AnimateFloating(CancellationToken token)
    {
        float timer = 0f;

        // 토큰이 취소 요청되면(오브젝트 꺼짐/파괴) 즉시 종료
        while (timer < _fadeDuration && !token.IsCancellationRequested)
        {
            timer += Time.deltaTime;
            float progress = timer / _fadeDuration;

            _rectTransform.anchoredPosition += new Vector2(0, _floatSpeed * Time.deltaTime);
            _text.alpha = Mathf.Lerp(1f, 0f, progress);

            // [중요] 대기 중에도 토큰 감시
            await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: token);
        }

        // 작업이 정상 종료되었을 때만 반납
        if (!token.IsCancellationRequested && ObjectPool.Instance != null)
        {
            ObjectPool.Instance.ReturnToPool("DamageText", gameObject);
        }
    }
}