using UnityEngine;

/// <summary>Adaptive high-fidelity rendering for Android phones.</summary>
public sealed class Depo4MobileVisualQuality : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<Depo4MobileVisualQuality>() != null) return;
        var go = new GameObject("Depo4 Mobile Visual Quality");
        DontDestroyOnLoad(go);
        go.AddComponent<Depo4MobileVisualQuality>();
    }

    private void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.streamingMipmapsActive = true;
        QualitySettings.streamingMipmapsMemoryBudget = 256f;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        QualitySettings.lodBias = 1.5f;

        int ram = SystemInfo.systemMemorySize;
        int gpu = SystemInfo.graphicsMemorySize;
        bool high = ram >= 6000 && gpu >= 2048;
        bool medium = ram >= 3500 && gpu >= 1024;
        QualitySettings.antiAliasing = high ? 4 : (medium ? 2 : 0);
        QualitySettings.shadowResolution = high ? ShadowResolution.High : ShadowResolution.Medium;
        QualitySettings.shadowDistance = high ? 45f : (medium ? 28f : 16f);
        QualitySettings.shadowCascades = high ? 2 : 0;
        QualitySettings.softParticles = high || medium;
        QualitySettings.realtimeReflectionProbes = high;
        QualitySettings.maximumLODLevel = high ? 0 : (medium ? 1 : 2);

        Debug.Log("[Depo4] Adaptive visuals ready. RAM=" + ram + "MB GPU=" + gpu +
                  "MB AA=" + QualitySettings.antiAliasing +
                  ". Native display resolution retained; 2K texture imports enabled.");
    }
}
