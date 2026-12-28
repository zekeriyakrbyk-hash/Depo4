using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps a mobile UI inside the device safe area and adapts Canvas scaling
/// to portrait/landscape and unusually tall or short screen ratios.
/// Attach this component to a full-stretch RectTransform directly below
/// the root Canvas. Put all screen UI elements under that RectTransform.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class MobileScreenAdapter : MonoBehaviour
{
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private Vector2 portraitReference = new Vector2(1080f, 1920f);
    [SerializeField] private Vector2 landscapeReference = new Vector2(1920f, 1080f);

    private RectTransform safeAreaRect;
    private CanvasScaler canvasScaler;
    private Rect lastSafeArea;
    private int lastWidth;
    private int lastHeight;
    private bool initialized;

    private void Awake()
    {
        safeAreaRect = GetComponent<RectTransform>();

        if (targetCanvas == null)
            targetCanvas = GetComponentInParent<Canvas>();

        if (targetCanvas != null)
            canvasScaler = targetCanvas.rootCanvas.GetComponent<CanvasScaler>();

        RefreshLayout(true);
    }

    private void OnEnable()
    {
        RefreshLayout(true);
    }

    private void Update()
    {
        if (Screen.width != lastWidth ||
            Screen.height != lastHeight ||
            Screen.safeArea != lastSafeArea)
        {
            RefreshLayout(false);
        }
    }

    private void RefreshLayout(bool force)
    {
        if (safeAreaRect == null)
            safeAreaRect = GetComponent<RectTransform>();

        if (!force && initialized &&
            Screen.width == lastWidth &&
            Screen.height == lastHeight &&
            Screen.safeArea == lastSafeArea)
            return;

        ConfigureCanvasScale();
        ApplySafeArea();

        lastWidth = Screen.width;
        lastHeight = Screen.height;
        lastSafeArea = Screen.safeArea;
        initialized = true;
    }

    private void ConfigureCanvasScale()
    {
        if (canvasScaler == null && targetCanvas != null)
            canvasScaler = targetCanvas.rootCanvas.GetComponent<CanvasScaler>();

        if (canvasScaler == null)
            return;

        bool landscape = Screen.width > Screen.height;
        Vector2 reference = landscape ? landscapeReference : portraitReference;
        float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float referenceAspect = reference.x / reference.y;

        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = reference;
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        // Match the limiting dimension so short/wide and tall/narrow phones fit.
        if (Mathf.Abs(screenAspect - referenceAspect) < 0.03f)
            canvasScaler.matchWidthOrHeight = 0.5f;
        else
            canvasScaler.matchWidthOrHeight = screenAspect < referenceAspect ? 0f : 1f;
    }

    private void ApplySafeArea()
    {
        if (safeAreaRect == null)
            return;

        Rect safe = Screen.safeArea;
        float width = Mathf.Max(1f, Screen.width);
        float height = Mathf.Max(1f, Screen.height);

        safeAreaRect.anchorMin = new Vector2(safe.xMin / width, safe.yMin / height);
        safeAreaRect.anchorMax = new Vector2(safe.xMax / width, safe.yMax / height);
        safeAreaRect.offsetMin = Vector2.zero;
        safeAreaRect.offsetMax = Vector2.zero;
    }
}
