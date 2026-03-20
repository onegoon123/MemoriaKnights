using UnityEngine;

public class MobileKeyboardAdapter : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("If true, it will move the RectTransform up.")]
    public bool moveUp = true;
    public float smoothTime = 0.1f;
    [Tooltip("Extra offset from the top of the keyboard.")]
    public float keyboardOffset = 0f;

    [Header("Debug / Editor Testing")]
    [SerializeField] private bool testInEditor = false;
    [SerializeField][Range(0, 1000)] private float testKeyboardHeight = 0f;

    private RectTransform rectTransform;
    private float originalY;
    private Canvas parentCanvas;
    private float currentVelocity;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
    }

    void OnEnable()
    {
        // Capture original position when enabled, if not already captured or if needed to reset
        // It's safer to capture here assuming the UI starts in the correct "down" position.
        if (rectTransform != null)
        {
            originalY = rectTransform.anchoredPosition.y;
        }
    }

    void Update()
    {
        if (!moveUp || rectTransform == null) return;

        float keyboardHeight = GetKeyboardHeight();
        float targetY = originalY;

        if (keyboardHeight > 0)
        {
            // Convert keyboard pixel height to Canvas units
            if (parentCanvas != null && parentCanvas.scaleFactor > 0.001f)
            {
                keyboardHeight /= parentCanvas.scaleFactor;
            }

            // Target Y is original position + keyboard height + offset
            targetY = originalY + keyboardHeight + keyboardOffset;
        }

        // Smooth movement
        Vector2 pos = rectTransform.anchoredPosition;
        if (Mathf.Abs(pos.y - targetY) > 0.5f)
        {
            float newY = Mathf.SmoothDamp(pos.y, targetY, ref currentVelocity, smoothTime);
            rectTransform.anchoredPosition = new Vector2(pos.x, newY);
        }
        else if (Mathf.Abs(pos.y - targetY) > 0.01f)
        {
            rectTransform.anchoredPosition = new Vector2(pos.x, targetY);
        }
    }
    private int baselineHeight = 0;
    private float GetKeyboardHeight()
    {
#if UNITY_EDITOR
        if (testInEditor)
        {
            return testKeyboardHeight;
        }
        return 0f;
#elif UNITY_ANDROID
        // Native Android Logic
        try
        {
            using (AndroidJavaClass unityClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject unityPlayer = unityClass.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaObject view = unityPlayer.Call<AndroidJavaObject>("getWindow").Call<AndroidJavaObject>("getDecorView");
                AndroidJavaObject rect = new AndroidJavaObject("android.graphics.Rect");
                view.Call("getWindowVisibleDisplayFrame", rect);
                
                int visibleHeight = rect.Call<int>("height");
                int displayHeight = view.Call<int>("getHeight"); // Fallback for baseline

                // If keyboard is NOT visible, we update the baseline height.
                // This represents the "available screen space" when no keyboard is present.
                if (!TouchScreenKeyboard.visible) 
                {
                    // Update baseline if it changed (e.g. orientation change, or initial set)
                    // We take the larger value to handle transient states safely
                    if (visibleHeight > baselineHeight)
                    {
                        baselineHeight = visibleHeight;
                    }
                    return 0f;
                }

                // If visible, the keyboard height is the difference between 
                // the "Normal" available space (baseline) and "Current" available space.
                if (baselineHeight == 0) baselineHeight = displayHeight; // Safe fallback

                int keyboardHeight = baselineHeight - visibleHeight;

                // Noise filter
                if (keyboardHeight > 100) 
                {
                    return keyboardHeight;
                }
                return 0f;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to get keyboard height: {e.Message}");
            // Fallback
            if (TouchScreenKeyboard.visible) return TouchScreenKeyboard.area.height;
            return 0f;
        }
#elif UNITY_IOS
        if (TouchScreenKeyboard.visible)
        {
            return TouchScreenKeyboard.area.height;
        }
        return 0f;
#else
        return 0f;
#endif
    }
}
