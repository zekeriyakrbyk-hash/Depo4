using UnityEngine;

/// <summary>Two-level distance LOD for procedurally assembled mobile game assets.</summary>
public sealed class MobileDistanceLod : MonoBehaviour
{
    public Renderer[] highDetailRenderers;
    public Renderer[] lowDetailRenderers;
    public Renderer[] alwaysRenderers;
    public Camera targetCamera;
    public float lowDetailDistance = 34f;
    public float cullDistance = 105f;

    private bool lastHigh = true;
    private bool lastLow;
    private bool lastVisible = true;

    private void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        ApplyState(true, false);
    }

    private void LateUpdate()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null) return;
        float distance = Vector3.Distance(targetCamera.transform.position, transform.position);
        bool visible = distance <= cullDistance;
        bool high = visible && distance <= lowDetailDistance;
        bool low = visible && !high;
        if (high != lastHigh || low != lastLow || visible != lastVisible)
            ApplyState(high, low);
    }

    private void ApplyState(bool high, bool low)
    {
        SetRenderers(highDetailRenderers, high);
        SetRenderers(lowDetailRenderers, low);
        SetRenderers(alwaysRenderers, high || low);
        lastHigh = high;
        lastLow = low;
        lastVisible = high || low;
    }

    private static void SetRenderers(Renderer[] renderers, bool enabledState)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].enabled = enabledState;
    }
}
