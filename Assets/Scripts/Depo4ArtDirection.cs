using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Runtime procedural art pass for Depo4. Adds layered tactical details,
/// richer surface materials and improved lighting without changing gameplay.
/// All geometry is generated with Unity C# primitives.
/// </summary>
public sealed class Depo4ArtDirection : MonoBehaviour
{
    private static readonly Color Olive = new Color(0.19f, 0.25f, 0.20f);
    private static readonly Color OliveDark = new Color(0.10f, 0.15f, 0.13f);
    private static readonly Color Armor = new Color(0.13f, 0.19f, 0.18f);
    private static readonly Color Metal = new Color(0.10f, 0.13f, 0.15f);
    private static readonly Color Brass = new Color(0.58f, 0.43f, 0.22f);
    private static readonly Color BossColor = new Color(0.20f, 0.12f, 0.13f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindObjectOfType<Depo4ArtDirection>() != null) return;
        new GameObject("Depo4 Procedural Art Direction").AddComponent<Depo4ArtDirection>();
    }

    private float nextCharacterScan;

    private IEnumerator Start()
    {
        // Depo4Game builds its world in Start; wait until its generated objects exist.
        yield return null;
        yield return null;
        ApplyWorldMaterials();
        AddCharacterDetails();
        ImproveLighting();
        Debug.Log("[Depo4] Procedural art pass applied.");
    }

    private void Update()
    {
        // Also dress soldiers spawned later by squad bonuses and wave transitions.
        if (Time.unscaledTime >= nextCharacterScan)
        {
            AddCharacterDetails();
            nextCharacterScan = Time.unscaledTime + 1f;
        }
    }

    private Material MakeMaterial(Color color, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        Material material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.12f);
        return material;
    }

    private Texture2D MakeSurfaceTexture(Color baseColor, int seed, bool asphalt)
    {
        const int size = 256;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, true);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Trilinear;
        texture.anisoLevel = 8;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float broad = Mathf.PerlinNoise((x + seed) * 0.035f, (y + seed) * 0.035f) - 0.5f;
                float fine = Mathf.PerlinNoise((x + seed * 3) * 0.19f, (y - seed) * 0.19f) - 0.5f;
                float grain = Mathf.PerlinNoise((x - seed) * 0.73f, (y + seed) * 0.73f) - 0.5f;
                float variation = broad * 0.15f + fine * (asphalt ? 0.18f : 0.09f) + grain * 0.06f;
                float stain = Mathf.PerlinNoise(x * 0.11f + seed, y * 0.11f + seed) > 0.76f ? 0.045f : 0f;
                pixels[y * size + x] = new Color(
                    Mathf.Clamp01(baseColor.r + variation - stain),
                    Mathf.Clamp01(baseColor.g + variation - stain),
                    Mathf.Clamp01(baseColor.b + variation - stain));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(true, true);
        return texture;
    }

    private void ApplyWorldMaterials()
    {
        Renderer[] renderers = FindObjectsOfType<Renderer>();
        Texture2D asphalt = MakeSurfaceTexture(new Color(0.16f, 0.18f, 0.17f), 31, true);
        Texture2D concrete = MakeSurfaceTexture(new Color(0.48f, 0.46f, 0.41f), 73, false);
        Material road = MakeMaterial(Color.white, 0.12f);
        road.mainTexture = asphalt;
        road.mainTextureScale = new Vector2(3.5f, 17f);
        Material wall = MakeMaterial(Color.white, 0.18f);
        wall.mainTexture = concrete;
        wall.mainTextureScale = new Vector2(2f, 2f);
        Material glass = MakeMaterial(new Color(0.12f, 0.23f, 0.29f), 0.78f);
        Material darkMetal = MakeMaterial(Metal, 0.68f);

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            string n = renderer.gameObject.name.ToLowerInvariant();
            if (n == "road")
            {
                renderer.sharedMaterial = road;
            }
            else if (n.Contains("city building"))
            {
                renderer.sharedMaterial = wall;
            }
            else if (n.Contains("building window"))
            {
                renderer.sharedMaterial = glass;
            }
            else if (n.Contains("street lamp") || n.Contains("road edge"))
            {
                renderer.sharedMaterial = darkMetal;
            }
        }
    }

    private void AddCharacterDetails()
    {
        GameObject[] roots = FindObjectsOfType<GameObject>();
        foreach (GameObject root in roots)
        {
            if (root == null) continue;
            string n = root.name;
            if (n == "Friendly soldier" && root.transform.childCount > 0 &&
                root.transform.Find("ArtPass Tactical Harness") == null)
            {
                RecolorCharacter(root.transform, true);
                AddSoldierKit(root.transform);
            }
            else if (n == "Giant friendly-style boss" && root.transform.childCount > 0 &&
                root.transform.Find("ArtPass Boss Chest Plate") == null)
            {
                RecolorCharacter(root.transform, false);
                AddBossArmor(root.transform);
            }
        }
    }


    private void RecolorCharacter(Transform root, bool friendly)
    {
        Material uniform = MakeMaterial(friendly ? Olive : BossColor, 0.28f);
        Material armor = MakeMaterial(friendly ? Armor : new Color(0.13f, 0.10f, 0.12f), 0.42f);
        Material helmet = MakeMaterial(friendly ? new Color(0.16f, 0.22f, 0.17f) : new Color(0.16f, 0.12f, 0.13f), 0.32f);
        Material skin = MakeMaterial(new Color(0.56f, 0.39f, 0.29f), 0.24f);
        Material trousers = MakeMaterial(new Color(0.10f, 0.13f, 0.14f), 0.22f);
        Material metal = MakeMaterial(Metal, 0.68f);

        Renderer[] parts = root.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer part in parts)
        {
            if (part == null) continue;
            string n = part.gameObject.name.ToLowerInvariant();
            if (n.Contains("head") || n.Contains("neck") || n.Contains("hand"))
                part.sharedMaterial = skin;
            else if (n.Contains("helmet") || n.Contains("hair"))
                part.sharedMaterial = helmet;
            else if (n.Contains("leg") || n.Contains("boot"))
                part.sharedMaterial = trousers;
            else if (n.Contains("rifle") || n.Contains("barrel") || n.Contains("sight") || n.Contains("grip"))
                part.sharedMaterial = metal;
            else if (n.Contains("armor") || n.Contains("shoulder") || n.Contains("knee") || n.Contains("chest"))
                part.sharedMaterial = armor;
            else if (n.Contains("torso") || n.Contains("arm"))
                part.sharedMaterial = uniform;
        }
    }

    private void AddSoldierKit(Transform root)
    {
        if (root.Find("ArtPass Tactical Harness") != null) return;
        Material fabric = MakeMaterial(OliveDark, 0.24f);
        Material armor = MakeMaterial(Armor, 0.34f);
        Material metal = MakeMaterial(Metal, 0.72f);
        Material brass = MakeMaterial(Brass, 0.58f);

        Part(root, PrimitiveType.Cube, "ArtPass Tactical Harness", new Vector3(0f, 1.23f, 0.265f),
            new Vector3(0.34f, 0.58f, 0.055f), fabric);
        Part(root, PrimitiveType.Cube, "ArtPass Left Chest Strap", new Vector3(-0.12f, 1.28f, 0.31f),
            new Vector3(0.055f, 0.55f, 0.035f), armor).transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        Part(root, PrimitiveType.Cube, "ArtPass Right Chest Strap", new Vector3(0.12f, 1.28f, 0.31f),
            new Vector3(0.055f, 0.55f, 0.035f), armor).transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(root, PrimitiveType.Cube, "ArtPass Utility Pouch", new Vector3(side * 0.25f, 0.86f, 0.27f),
                new Vector3(0.17f, 0.22f, 0.13f), fabric);
            Part(root, PrimitiveType.Cube, "ArtPass Pouch Buckle", new Vector3(side * 0.25f, 0.91f, 0.345f),
                new Vector3(0.07f, 0.045f, 0.018f), brass);
            Part(root, PrimitiveType.Sphere, "ArtPass Shoulder Plate", new Vector3(side * 0.49f, 1.39f, 0.015f),
                new Vector3(0.31f, 0.23f, 0.31f), armor);
            Part(root, PrimitiveType.Cube, "ArtPass Knee Guard", new Vector3(side * 0.2f, 0.48f, 0.19f),
                new Vector3(0.22f, 0.18f, 0.055f), metal);
        }
        Part(root, PrimitiveType.Cylinder, "ArtPass Radio Antenna", new Vector3(-0.18f, 1.62f, -0.28f),
            new Vector3(0.018f, 0.22f, 0.018f), metal);
        Part(root, PrimitiveType.Cube, "ArtPass Belt Buckle", new Vector3(0f, 0.82f, 0.255f),
            new Vector3(0.12f, 0.09f, 0.035f), brass);
    }

    private void AddBossArmor(Transform root)
    {
        if (root.Find("ArtPass Boss Chest Plate") != null) return;
        Material armor = MakeMaterial(BossColor, 0.38f);
        Material edge = MakeMaterial(new Color(0.38f, 0.24f, 0.17f), 0.62f);
        Part(root, PrimitiveType.Capsule, "ArtPass Boss Chest Plate", new Vector3(0f, 1.25f, 0.27f),
            new Vector3(0.72f, 0.66f, 0.12f), armor);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(root, PrimitiveType.Sphere, "ArtPass Boss Shoulder Armor", new Vector3(side * 0.56f, 1.42f, 0.02f),
                new Vector3(0.48f, 0.34f, 0.43f), armor);
            Part(root, PrimitiveType.Cube, "ArtPass Boss Armor Ridge", new Vector3(side * 0.31f, 1.38f, 0.36f),
                new Vector3(0.12f, 0.42f, 0.055f), edge);
        }
        Part(root, PrimitiveType.Cube, "ArtPass Boss Belt", new Vector3(0f, 0.82f, 0.05f),
            new Vector3(0.78f, 0.16f, 0.48f), edge);
    }

    private GameObject Part(Transform parent, PrimitiveType type, string partName,
        Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Renderer renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return part;
    }

    private void ImproveLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.43f, 0.53f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.31f, 0.34f, 0.33f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.14f, 0.13f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.48f, 0.55f, 0.58f);
        RenderSettings.fogDensity = 0.0045f;
        Light[] lights = FindObjectsOfType<Light>();
        foreach (Light light in lights)
        {
            if (light.type != LightType.Directional) continue;
            light.color = new Color(1f, 0.91f, 0.78f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.86f;
        }
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.Medium;
        QualitySettings.shadowDistance = 55f;
        QualitySettings.antiAliasing = Mathf.Max(QualitySettings.antiAliasing, 2);
    }
}
