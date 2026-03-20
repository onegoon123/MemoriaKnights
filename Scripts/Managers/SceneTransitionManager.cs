using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;
using System;
using System.Collections;

namespace Managers
{
    public class SceneTransitionManager : MonoBehaviour
    {
        private static SceneTransitionManager _instance;
        public static SceneTransitionManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("SceneTransitionManager");
                    _instance = go.AddComponent<SceneTransitionManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        [SerializeField] private CanvasGroup fadeCanvasGroup;
        [SerializeField] private Image fadeImage;
        [SerializeField] private float fadeDuration = 0.5f;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeCanvas();

            // Auto Fade In on Start
            fadeCanvasGroup.alpha = 1;
            fadeCanvasGroup.DOFade(0f, fadeDuration).SetEase(Ease.InOutQuad).OnComplete(() => {
                fadeCanvasGroup.blocksRaycasts = false;
            });
        }

        private void InitializeCanvas()
        {
            if (fadeCanvasGroup != null) return;

            // Create Canvas GameObject
            GameObject canvasGO = new GameObject("TransitionCanvas");
            canvasGO.transform.SetParent(transform);
            
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999; // Ensure it's on top

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);

            canvasGO.AddComponent<GraphicRaycaster>();
            
            fadeCanvasGroup = canvasGO.AddComponent<CanvasGroup>();
            fadeCanvasGroup.alpha = 1f; // Start black
            fadeCanvasGroup.interactable = false;
            fadeCanvasGroup.blocksRaycasts = true; // Block input while fading in

            // Create Image GameObject
            GameObject imageGO = new GameObject("FadeImage");
            imageGO.transform.SetParent(canvasGO.transform, false);
            
            fadeImage = imageGO.AddComponent<Image>();
            fadeImage.color = Color.black;
            
            RectTransform rect = imageGO.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            // Ensure instance exists
            var _ = Instance;
        }

        public static void LoadScene(string sceneName)
        {
            Instance.StartCoroutine(Instance.LoadSceneRoutine(sceneName));
        }

        public static void LoadScene(int sceneBuildIndex)
        {
            Instance.StartCoroutine(Instance.LoadSceneRoutine(sceneBuildIndex));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            fadeCanvasGroup.blocksRaycasts = true;
            
            // Fade Out
            yield return fadeCanvasGroup.DOFade(1f, fadeDuration).WaitForCompletion();

            // Load Scene
            yield return SceneManager.LoadSceneAsync(sceneName);

            // Fade In
            yield return fadeCanvasGroup.DOFade(0f, fadeDuration).WaitForCompletion();

            fadeCanvasGroup.blocksRaycasts = false;
        }

        private IEnumerator LoadSceneRoutine(int sceneBuildIndex)
        {
            fadeCanvasGroup.blocksRaycasts = true;

            // Fade Out
            yield return fadeCanvasGroup.DOFade(1f, fadeDuration).WaitForCompletion();

            // Load Scene
            yield return SceneManager.LoadSceneAsync(sceneBuildIndex);

            // Fade In
            yield return fadeCanvasGroup.DOFade(0f, fadeDuration).WaitForCompletion();

            fadeCanvasGroup.blocksRaycasts = false;
        }
        public void FadeIn(float duration, Action onComplete = null)
        {
            if (fadeCanvasGroup == null) return;
            
            fadeCanvasGroup.blocksRaycasts = true;
            fadeCanvasGroup.DOFade(1f, duration).SetEase(Ease.OutQuad).OnComplete(() =>
            {
                onComplete?.Invoke();
            });
        }

        public void FadeOut(float duration, Action onComplete = null)
        {
            if (fadeCanvasGroup == null) return;

            fadeCanvasGroup.DOFade(0f, duration).SetEase(Ease.OutQuad).OnComplete(() =>
            {
                fadeCanvasGroup.blocksRaycasts = false;
                onComplete?.Invoke();
            });
        }
    }
}
