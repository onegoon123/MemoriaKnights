using UnityEngine;
using DG.Tweening;

namespace ui
{
    /// <summary>
    /// UI 애니메이션 타입
    /// </summary>
    public enum UIAnimationType
    {
        FadeIn,
        FadeOut,
        Slide,
        ScaleIn,
        ScaleOut
    }

    /// <summary>
    /// DOTween 기반 UI 애니메이션 클래스
    /// </summary>
    public class UIAnimation
    {
        public GameObject target;
        public UIAnimationType type;
        public float duration;
        public Vector2 slideDirection; // (0, 1) 위에서 아래로 / (-1, 0) 왼쪽에서 오른쪽 등
        public float offset = 200f;

        private CanvasGroup canvasGroup;
        private RectTransform rectTransform;

        /// <summary>
        /// UI 애니메이션 실행
        /// </summary>
        /// <param name="target">타겟 UI</param>
        /// <param name="type">Fade, Slide 형식</param>
        /// <param name="duration">지속 시간</param>
        /// <param name="slideDirection">예시: Vector2.up, Vector2.left, Vector2.right, Vector2.down</param>
        /// <param name="offset">Slide일 경우 얼마나 이동할지</param>
        public UIAnimation(GameObject target, UIAnimationType type, float duration, Vector2? slideDirection = null, float offset = 200f)
        {
            this.target = target;
            this.type = type;
            this.duration = duration;
            this.slideDirection = slideDirection ?? Vector2.zero;
            this.offset = offset;

            rectTransform = target.GetComponent<RectTransform>();

            if (canvasGroup != null)
                canvasGroup = target.GetComponent<CanvasGroup>();
        }

        public void Play()
        {
            switch (type)
            {
                case UIAnimationType.FadeIn:
                    FadeIn();
                    break;
                case UIAnimationType.FadeOut:
                    FadeOut();
                    break;
                case UIAnimationType.Slide:
                    Slide();
                    break;
                case UIAnimationType.ScaleIn:
                    ScaleIn();
                    break;
                case UIAnimationType.ScaleOut:
                    ScaleOut();
                    break;
            }
        }

        private void FadeIn()
        {
            canvasGroup.alpha = 0f;
            canvasGroup.DOFade(1f, duration).SetEase(Ease.OutCubic);
        }

        private void FadeOut()
        {
            canvasGroup.alpha = 1f;
            canvasGroup.DOFade(0f, duration).SetEase(Ease.OutCubic);
        }

        private void Slide()
        {
            Vector2 startPos = rectTransform.anchoredPosition;
            Vector2 offsetPos = startPos + (slideDirection.normalized * offset);
            rectTransform.anchoredPosition = offsetPos;
            rectTransform.DOAnchorPos(startPos, duration).SetEase(Ease.OutCubic);
        }

        private void ScaleIn()
        {
            target.transform.localScale = Vector3.zero;
            target.transform.DOScale(Vector3.one, duration).SetEase(Ease.OutBack);
        }

        private void ScaleOut()
        {
            target.transform.localScale = Vector3.one;
            target.transform.DOScale(Vector3.zero, duration).SetEase(Ease.InBack);
        }
    }
}