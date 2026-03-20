using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraResolutionHandler : MonoBehaviour
{
    /// <summary>
    /// 해상도 대응 카메라 사이즈 설정 (Standard Camera 버전)
    /// </summary>
    [Header("카메라 설정")]
    [SerializeField] private Camera _camera;

    [Header("기준 해상도 (기획 해상도)")]
    [SerializeField] float targetWidth = 1080f;
    [SerializeField] float targetHeight = 1920f;

    [Header("스프라이트 설정 (PPU)")]
    [SerializeField] float pixelsPerUnit = 100f;

    private void Start()
    {
        AdjustCameraSize();
    }

#if UNITY_EDITOR
    private void Update()
    {
        // 에디터에서 게임 뷰 해상도를 바꿀 때 실시간 반영을 위해 유지
        AdjustCameraSize();
    }
#endif

    void AdjustCameraSize()
    {
        if (_camera == null) return;

        // 현재 화면 비율
        float screenAspect = (float)Screen.width / Screen.height;
        // 기준 화면 비율
        float targetAspect = targetWidth / targetHeight;

        // 1. 기본적으로 세로(Height)를 기준으로 사이즈 계산
        // 공식: (TargetHeight / 2) / PPU
        float constantSize = (targetHeight / 2f) / pixelsPerUnit;

        // 2. 화면이 기준보다 좁을 경우 (예: 아이패드, 세로 모드 등)
        // 가로가 잘리지 않도록 카메라를 더 멀리(Size 증가) 뺍니다.
        if (screenAspect < targetAspect)
        {
            constantSize = (targetWidth / screenAspect / 2f) / pixelsPerUnit;
        }

        // 유니티 기본 카메라 사이즈 적용
        _camera.orthographicSize = constantSize;
    }
}