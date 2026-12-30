using System.Collections.Generic;
using UnityEngine;

public sealed class Depo4Game : MonoBehaviour
{
    private enum Phase { Ready, Horde, Boss, GameOver, Victory }
    private sealed class CharacterMotion
    {
        public GameObject root;
        public Transform leftArm, rightArm, leftLeg, rightLeg;
        public Quaternion leftArmBase, rightArmBase, leftLegBase, rightLegBase;
        public float phase;
    }

    private sealed class Target
    {
        public GameObject go;
        public int hp;
        public int lane;
        public bool boss;
        public bool box;
        public bool obstacle;
        public bool multiplier;
        public bool coinReward, weaponReward, soldierReward, soldierGate;
        public int rewardValue;
        public int weaponPickupTier;
        public float speed;
        public float hitTimer;
    }

    private readonly List<Target> targets = new List<Target>();
    private readonly List<GameObject> bullets = new List<GameObject>();
    private readonly Dictionary<GameObject, int> bulletDamage = new Dictionary<GameObject, int>();
    private int weaponTier;
    private int coinCount, score;
    private readonly List<GameObject> soldiers = new List<GameObject>();
    private readonly List<CharacterMotion> characterMotions = new List<CharacterMotion>();
    private readonly List<Transform> roadMarkings = new List<Transform>();
    private Material roadMat, soldierMat, zombieMat, bossMat, boxMat, obstacleMat, bulletMat;
    private Material laneMat, sidewalkMat, buildingMat, windowMat, lampMat, helmetMat;
    private Material skinMat, darkMat, pantsMat, armorMat, crateEdgeMat, whiteMat;
    private Material weaponMetalMat, weaponAccentMat, weaponGlowMat, goldRewardMat;
    private Material buildingTrimMat, buildingFrameMat;
    private Camera cam;
    private Depo4AdMob adMob;
    private Phase phase = Phase.Horde;
    private int wave = 1, zombiesSpawned, zombiesDefeated, soldierCount = 1, bossMaxHp, bossHp;
    private float spawnTimer, nextFireTime, wavePause, bossAttackTimer;
    private const float FireRate = 0.5f;
    private int bossAttackLane = 0;
    // 0=approach, 1=telegraph, 2=attack, 3=recovery
    private int bossAttackStage;
    private GameObject bossWarning;
    private float roadScroll;
    private int bossLane = 1;
    private Vector2 dragStart;
    private bool dragging;
    private int playerLane;
    private float playerTargetX;
    private const float DragWorldWidth = LaneWidth * 2f;
    private string startupError;
    private readonly Dictionary<GameObject, Transform> bulletTargets = new Dictionary<GameObject, Transform>();
    private string status = "BAŞLAMAK İÇİN EKRANA DOKUN";
    private const float LaneWidth = 3.2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindObjectOfType<Depo4Game>() != null) return;
        new GameObject("Depo4 Runtime").AddComponent<Depo4Game>();
    }

    private void Start()
    {
        try
        {
            // A paused global time scale would freeze every spawn and movement timer.
            // Force gameplay back to a running state when the scene boots.
            Time.timeScale = 1f;
            playerLane = 0;
            playerTargetX = 0f;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            adMob = GetComponent<Depo4AdMob>();
            if (adMob == null) adMob = gameObject.AddComponent<Depo4AdMob>();
            CreateMaterials();
            CreateWorld();
            RefreshSoldiers();
            phase = Phase.Ready;
            status = "BAŞLAMAK İÇİN EKRANA DOKUN";
            Debug.Log("[Depo4] Ready. First screen touch starts the game.");
        }
        catch (System.Exception ex)
        {
            startupError = ex.GetType().Name + ": " + ex.Message;
            Debug.LogError("[Depo4] Startup failed: " + ex);
        }
    }

    private void Update()
    {
        // Recover if another scene component accidentally left the game paused.
        if (Time.timeScale <= 0f) Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(startupError) || phase == Phase.GameOver || phase == Phase.Victory) return;

        // The first tap anywhere starts the invasion immediately.
        if (phase == Phase.Ready)
        {
            bool pressed = Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began;
            pressed |= Input.GetMouseButtonDown(0);
            if (pressed)
            {
                dragStart = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
                dragging = true;
                BeginWave();
            }
            return;
        }

        HandleInput();
        UpdateSquadMovement();
        AnimateCharacters();
        roadScroll += Time.deltaTime * 7f;
        UpdateRoad();
        UpdateTargets();
        UpdateBullets();
        if (phase == Phase.Horde) UpdateHorde();
        else if (phase == Phase.Boss) UpdateBoss();
        // Time.time-based automatic fire keeps a steady cadence independent of frame rate.
        if (Time.time >= nextFireTime)
        {
            FireAtTarget();
            nextFireTime = Time.time + FireRate;
        }
    }

    private void CreateMaterials()
    {
        roadMat = MakeMat(new Color(0.56f, 0.55f, 0.51f));
        roadMat.mainTexture = CreateGrainTexture(160, 160, new Color(0.57f, 0.56f, 0.52f), 0.20f, 17);
        roadMat.mainTextureScale = new Vector2(5f, 24f);
        if (roadMat.HasProperty("_Smoothness")) roadMat.SetFloat("_Smoothness", 0.08f);
        // Muted tactical palette: avoid toy-like saturated primary colors.
        soldierMat = MakeMat(new Color(0.19f, 0.29f, 0.27f));
        zombieMat = MakeMat(new Color(0.31f, 0.39f, 0.32f));
        bossMat = MakeMat(new Color(0.25f, 0.12f, 0.13f));
        boxMat = MakeMat(new Color(0.20f, 0.31f, 0.34f));
        obstacleMat = MakeMat(new Color(0.48f, 0.30f, 0.16f));
        bulletMat = MakeMat(new Color(0.92f, 0.76f, 0.36f));
        laneMat = MakeMat(new Color(0.88f, 0.9f, 0.92f));
        sidewalkMat = MakeMat(new Color(0.3f, 0.34f, 0.39f));
        buildingMat = MakeMat(new Color(0.78f, 0.76f, 0.70f));
        buildingMat.mainTexture = CreateGrainTexture(128, 128, new Color(0.78f, 0.76f, 0.70f), 0.10f, 43);
        if (buildingMat.HasProperty("_Smoothness")) buildingMat.SetFloat("_Smoothness", 0.16f);
        buildingTrimMat = MakeMat(new Color(0.62f, 0.59f, 0.52f));
        buildingFrameMat = MakeMat(new Color(0.19f, 0.23f, 0.26f));
        windowMat = MakeMat(new Color(0.30f, 0.48f, 0.58f));
        lampMat = MakeMat(new Color(0.22f, 0.25f, 0.3f));
        helmetMat = MakeMat(new Color(0.08f, 0.32f, 0.62f));
        skinMat = MakeMat(new Color(0.82f, 0.61f, 0.43f));
        darkMat = MakeMat(new Color(0.08f, 0.1f, 0.14f));
        pantsMat = MakeMat(new Color(0.12f, 0.2f, 0.3f));
        armorMat = MakeMat(new Color(0.06f, 0.25f, 0.43f));
        crateEdgeMat = MakeMat(new Color(0.03f, 0.3f, 0.52f));
        whiteMat = MakeMat(new Color(0.92f, 0.96f, 1f));
        weaponMetalMat = MakeMat(new Color(0.12f, 0.16f, 0.21f));
        weaponAccentMat = MakeMat(new Color(0.08f, 0.55f, 0.72f));
        weaponGlowMat = MakeMat(new Color(0.2f, 0.92f, 1f));
        goldRewardMat = MakeMat(new Color(1f, 0.72f, 0.08f));
    }

    private Material MakeMat(Color c)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Hidden/InternalErrorShader");
        if (shader == null) throw new System.InvalidOperationException("Unity could not find a supported 3D shader.");
        Material m = new Material(shader);
        m.color = c;
        return m;
    }

    private void CreateWorld()
    {
        // Reuse the camera and light authored in Main.unity. Create safe fallbacks
        // only when a custom scene is missing either object.
        cam = Camera.main;
        if (cam == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cam = cameraObject.AddComponent<Camera>();
            cam.tag = "MainCamera";
        }
        cam.enabled = true;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = new Color(0.42f, 0.62f, 0.82f, 1f);
        cam.cullingMask = ~0;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 250f;
        cam.fieldOfView = 62f;
        cam.transform.position = new Vector3(0f, 11f, -17f);
        cam.transform.LookAt(new Vector3(0f, 1f, 11f));

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.48f, 0.59f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.34f, 0.39f, 0.46f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.18f, 0.22f);
        RenderSettings.ambientLight = new Color(0.52f, 0.56f, 0.62f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.48f, 0.59f, 0.69f);
        RenderSettings.fogDensity = 0.0065f;
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            Material sky = new Material(skyShader);
            sky.SetColor("_SkyTint", new Color(0.58f, 0.70f, 0.84f));
            sky.SetColor("_GroundColor", new Color(0.30f, 0.34f, 0.40f));
            sky.SetFloat("_AtmosphereThickness", 1.15f);
            RenderSettings.skybox = sky;
        }
        Light sceneLight = FindObjectOfType<Light>();
        if (sceneLight == null)
            sceneLight = new GameObject("Sun").AddComponent<Light>();
        sceneLight.type = LightType.Directional;
        sceneLight.intensity = 1.35f;
        sceneLight.shadows = LightShadows.Soft;
        sceneLight.shadowStrength = 0.82f;
        sceneLight.shadowBias = 0.045f;
        sceneLight.shadowNormalBias = 0.35f;
        sceneLight.transform.rotation = Quaternion.Euler(48f, -25f, 0f);
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.Medium;
        QualitySettings.shadowDistance = 85f;

        MakeCube("Road", new Vector3(0f, -0.25f, 15f), new Vector3(10.5f, 0.5f, 52f), roadMat);
        MakeCube("Left sidewalk", new Vector3(-6.1f, -0.08f, 15f), new Vector3(1.6f, 0.28f, 52f), sidewalkMat);
        MakeCube("Right sidewalk", new Vector3(6.1f, -0.08f, 15f), new Vector3(1.6f, 0.28f, 52f), sidewalkMat);
        MakeCube("Left road edge", new Vector3(-5.15f, 0.03f, 15f), new Vector3(0.12f, 0.08f, 52f), laneMat);
        MakeCube("Right road edge", new Vector3(5.15f, 0.03f, 15f), new Vector3(0.12f, 0.08f, 52f), laneMat);

        // Dashed lane dividers make the three playable lanes easy to read.
        for (int segment = 0; segment < 13; segment++)
        {
            float z = -8f + segment * 4.2f;
            roadMarkings.Add(MakeCube("Lane divider", new Vector3(-1.6f, 0.035f, z), new Vector3(0.07f, 0.045f, 2.1f), laneMat).transform);
            roadMarkings.Add(MakeCube("Lane divider", new Vector3(1.6f, 0.035f, z), new Vector3(0.07f, 0.045f, 2.1f), laneMat).transform);
        }

        // Existing building shells are grouped with their facade details for mobile LOD.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 7; i++)
            {
                float z = i * 7f + 1f;
                float height = 4.5f + (i % 3) * 1.6f;
                float x = side * 8.2f;
                GameObject buildingRoot = new GameObject("City building LOD group");
                GameObject shell = MakeCube("City building", new Vector3(x, height * 0.5f, z),
                    new Vector3(3.6f, height, 5.8f), buildingMat);
                shell.transform.SetParent(buildingRoot.transform, true);
                MakeFacadePiece("Facade floor band", new Vector3(x, 2.72f, z - 2.98f),
                    new Vector3(3.58f, 0.13f, 0.10f), buildingTrimMat).transform.SetParent(buildingRoot.transform, true);
                MakeFacadePiece("Facade roof cornice", new Vector3(x, height - 0.08f, z - 2.96f),
                    new Vector3(3.72f, 0.18f, 0.16f), buildingTrimMat).transform.SetParent(buildingRoot.transform, true);
                MakeFacadePiece("Facade left corner trim", new Vector3(x - 1.72f, height * 0.5f, z - 2.98f),
                    new Vector3(0.12f, height - 0.15f, 0.12f), buildingTrimMat).transform.SetParent(buildingRoot.transform, true);
                MakeFacadePiece("Facade right corner trim", new Vector3(x + 1.72f, height * 0.5f, z - 2.98f),
                    new Vector3(0.12f, height - 0.15f, 0.12f), buildingTrimMat).transform.SetParent(buildingRoot.transform, true);
                for (int row = 0; row < 2; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        float windowX = x - 1.15f + col * 1.15f;
                        float windowY = 1.2f + row * 1.55f;
                        MakeFacadePiece("Window dark surround", new Vector3(windowX, windowY, z - 3.005f),
                            new Vector3(0.62f, 0.88f, 0.07f), buildingFrameMat).transform.SetParent(buildingRoot.transform, true);
                        MakeCube("Building window", new Vector3(windowX, windowY, z - 3.055f),
                            new Vector3(0.48f, 0.72f, 0.035f), windowMat).transform.SetParent(buildingRoot.transform, true);
                        MakeFacadePiece("Window upper frame", new Vector3(windowX, windowY + 0.405f, z - 3.08f),
                            new Vector3(0.62f, 0.055f, 0.045f), buildingTrimMat).transform.SetParent(buildingRoot.transform, true);
                        MakeFacadePiece("Window lower sill", new Vector3(windowX, windowY - 0.405f, z - 3.08f),
                            new Vector3(0.68f, 0.07f, 0.10f), buildingTrimMat).transform.SetParent(buildingRoot.transform, true);
                        MakeFacadePiece("Window left frame", new Vector3(windowX - 0.285f, windowY, z - 3.08f),
                            new Vector3(0.05f, 0.78f, 0.045f), buildingTrimMat).transform.SetParent(buildingRoot.transform, true);
                        MakeFacadePiece("Window right frame", new Vector3(windowX + 0.285f, windowY, z - 3.08f),
                            new Vector3(0.05f, 0.78f, 0.045f), buildingTrimMat).transform.SetParent(buildingRoot.transform, true);
                    }
                }
                ConfigureBuildingLod(buildingRoot, shell.GetComponent<Renderer>());
                if (i % 2 == 0)
                {
                    float lampX = side * 5.75f;
                    GameObject lampRoot = new GameObject("Street lamp LOD group");
                    GameObject post = MakeCube("Street lamp post", new Vector3(lampX, 2.1f, z + 2.4f),
                        new Vector3(0.12f, 4.2f, 0.12f), lampMat);
                    GameObject head = MakeCube("Street lamp head", new Vector3(lampX, 4.2f, z + 2.4f),
                        new Vector3(0.65f, 0.16f, 0.35f), windowMat);
                    post.transform.SetParent(lampRoot.transform, true);
                    head.transform.SetParent(lampRoot.transform, true);
                    ConfigureSimpleLod(lampRoot, lampMat, new Vector3(0.16f, 2.2f, 0.16f));
                }
            }
        }
        MakeCube("Far city skyline", new Vector3(0f, 3f, 48f), new Vector3(35f, 6f, 2f), buildingMat);
    }

    private Texture2D CreateGrainTexture(int width, int height, Color baseColor, float strength, int seed)
    {
        width = Mathf.Clamp(width, 16, 1024);
        height = Mathf.Clamp(height, 16, 1024);
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, true);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        texture.anisoLevel = 2;
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float broad = Mathf.PerlinNoise((x + seed) * 0.075f, (y + seed) * 0.075f) - 0.5f;
                float fine = Mathf.PerlinNoise((x + seed) * 0.31f, (y + seed) * 0.31f) - 0.5f;
                float speckle = Mathf.PerlinNoise((x + seed * 3) * 0.83f, (y - seed) * 0.83f) - 0.5f;
                float variation = (broad * 0.55f + fine * 0.30f + speckle * 0.15f) * strength;
                pixels[y * width + x] = new Color(
                    Mathf.Clamp01(baseColor.r + variation),
                    Mathf.Clamp01(baseColor.g + variation),
                    Mathf.Clamp01(baseColor.b + variation));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(true, true);
        return texture;
    }

    private GameObject MakeFacadePiece(string n, Vector3 p, Vector3 s, Material m)
    {
        GameObject piece = MakeCube(n, p, s, m);
        Collider col = piece.GetComponent<Collider>();
        if (col != null) Destroy(col);
        return piece;
    }

    private GameObject MakeCube(string n, Vector3 p, Vector3 s, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n; g.transform.position = p; g.transform.localScale = s;
        Renderer renderer = g.GetComponent<Renderer>();
        renderer.material = m;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        renderer.receiveShadows = true;
        return g;
    }

    private void ConfigureCharacterLod(GameObject root, Material proxyMaterial)
    {
        Renderer[] detailed = root.GetComponentsInChildren<Renderer>(true);
        GameObject proxy = CreatePart(root.transform, PrimitiveType.Capsule, "Distant low-poly character LOD",
            new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 1.0f, 0.42f), proxyMaterial);
        Renderer low = proxy.GetComponent<Renderer>();
        proxy.SetActive(false);
        MobileDistanceLod lod = root.AddComponent<MobileDistanceLod>();
        lod.highDetailRenderers = detailed;
        lod.lowDetailRenderers = new Renderer[] { low };
        lod.lowDetailDistance = 34f;
        lod.cullDistance = 105f;
        lod.targetCamera = cam;
    }

    private void ConfigureBuildingLod(GameObject root, Renderer shellRenderer)
    {
        List<Renderer> details = new List<Renderer>(root.GetComponentsInChildren<Renderer>(true));
        details.Remove(shellRenderer);
        MobileDistanceLod lod = root.AddComponent<MobileDistanceLod>();
        lod.highDetailRenderers = details.ToArray();
        lod.alwaysRenderers = new Renderer[] { shellRenderer };
        lod.lowDetailRenderers = new Renderer[0];
        lod.lowDetailDistance = 36f;
        lod.cullDistance = 145f;
        lod.targetCamera = cam;
    }

    private void ConfigureSimpleLod(GameObject root, Material proxyMaterial, Vector3 proxyScale)
    {
        Renderer[] detailed = root.GetComponentsInChildren<Renderer>(true);
        GameObject proxy = CreatePart(root.transform, PrimitiveType.Cube, "Distant low-poly prop LOD",
            Vector3.zero, proxyScale, proxyMaterial);
        Renderer low = proxy.GetComponent<Renderer>();
        proxy.SetActive(false);
        MobileDistanceLod lod = root.AddComponent<MobileDistanceLod>();
        lod.highDetailRenderers = detailed;
        lod.lowDetailRenderers = new Renderer[] { low };
        lod.lowDetailDistance = 32f;
        lod.cullDistance = 100f;
        lod.targetCamera = cam;
    }

    private void UpdateRoad()
    {
        // Keep the road and buildings still; scroll the dashed lane markings
        // toward the camera to make forward movement immediately visible.
        float scrollSpeed = 7f;
        const float loopLength = 54.6f;
        for (int i = 0; i < roadMarkings.Count; i++)
        {
            Transform marking = roadMarkings[i];
            if (marking == null) continue;
            Vector3 p = marking.position;
            p.z -= scrollSpeed * Time.deltaTime;
            if (p.z < -10f) p.z += loopLength;
            marking.position = p;
        }
    }

    private void RefreshSoldiers()
    {
        foreach (var s in soldiers) if (s != null) Destroy(s);
        soldiers.Clear();
        characterMotions.RemoveAll(m => m == null || m.root == null || m.root.name == "Friendly soldier");
        int shown = Mathf.Min(soldierCount, 21);
        for (int i = 0; i < shown; i++)
        {
            float x = playerLane * LaneWidth + ((i % 5) - 2) * 0.58f;
            float z = -0.25f - (i / 5) * 0.78f;
            GameObject soldier = CreateHumanoid("Friendly soldier", soldierMat, skinMat,
                helmetMat, pantsMat, true, false);
            soldier.transform.position = new Vector3(x, 0f, z);
            soldiers.Add(soldier);
        }
    }

    private GameObject CreatePart(Transform parent, PrimitiveType type, string partName,
        Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return part;
    }

    private GameObject CreateHumanoid(string objectName, Material uniform, Material skin,
        Material helmet, Material trousers, bool friendly, bool giant)
    {
        GameObject root = new GameObject(objectName);
        float size = giant ? 1.85f : 1f;
        root.transform.localScale = Vector3.one * size;

        CreatePart(root.transform, PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.12f, 0f),
            new Vector3(0.66f, 0.76f, 0.42f), uniform);
        CreatePart(root.transform, PrimitiveType.Cube, "Chest armor", new Vector3(0f, 1.25f, 0.225f),
            new Vector3(0.48f, 0.48f, 0.08f), friendly ? armorMat : darkMat);
        CreatePart(root.transform, PrimitiveType.Cube, "Utility belt", new Vector3(0f, 0.82f, 0.02f),
            new Vector3(0.58f, 0.13f, 0.45f), darkMat);
        CreatePart(root.transform, PrimitiveType.Capsule, "Neck", new Vector3(0f, 1.63f, 0f),
            new Vector3(0.2f, 0.18f, 0.2f), skin);
        CreatePart(root.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.91f, 0.015f),
            new Vector3(0.48f, 0.52f, 0.43f), skin);

        Material eyeMat = darkMat;
        CreatePart(root.transform, PrimitiveType.Sphere, "Left eye", new Vector3(-0.105f, 1.96f, 0.215f),
            new Vector3(0.055f, 0.07f, 0.035f), eyeMat);
        CreatePart(root.transform, PrimitiveType.Sphere, "Right eye", new Vector3(0.105f, 1.96f, 0.215f),
            new Vector3(0.055f, 0.07f, 0.035f), eyeMat);

        if (friendly)
        {
            CreatePart(root.transform, PrimitiveType.Sphere, "Combat helmet", new Vector3(0f, 2.16f, 0f),
                new Vector3(0.54f, 0.22f, 0.48f), helmet);
            CreatePart(root.transform, PrimitiveType.Cube, "Helmet front plate", new Vector3(0f, 2.12f, 0.22f),
                new Vector3(0.22f, 0.09f, 0.035f), whiteMat);
        }
        else
        {
            CreatePart(root.transform, PrimitiveType.Sphere, "Hair", new Vector3(0f, 2.13f, -0.035f),
                new Vector3(0.49f, 0.2f, 0.45f), darkMat);
        }

        GameObject leftArm = CreatePart(root.transform, PrimitiveType.Capsule, "Left arm",
            new Vector3(-0.48f, 1.12f, 0.02f), new Vector3(0.22f, 0.48f, 0.23f), uniform);
        GameObject rightArm = CreatePart(root.transform, PrimitiveType.Capsule, "Right arm",
            new Vector3(0.48f, 1.12f, 0.02f), new Vector3(0.22f, 0.48f, 0.23f), uniform);
        CreatePart(root.transform, PrimitiveType.Sphere, "Left hand", new Vector3(-0.49f, 0.78f, 0.12f),
            new Vector3(0.2f, 0.2f, 0.2f), skin);
        CreatePart(root.transform, PrimitiveType.Sphere, "Right hand", new Vector3(0.49f, 0.78f, 0.12f),
            new Vector3(0.2f, 0.2f, 0.2f), skin);

        GameObject leftLeg = CreatePart(root.transform, PrimitiveType.Capsule, "Left leg",
            new Vector3(-0.2f, 0.43f, 0f), new Vector3(0.25f, 0.52f, 0.27f), trousers);
        GameObject rightLeg = CreatePart(root.transform, PrimitiveType.Capsule, "Right leg",
            new Vector3(0.2f, 0.43f, 0f), new Vector3(0.25f, 0.52f, 0.27f), trousers);
        CreatePart(root.transform, PrimitiveType.Cube, "Left boot", new Vector3(-0.2f, 0.12f, 0.1f),
            new Vector3(0.28f, 0.2f, 0.42f), darkMat);
        CreatePart(root.transform, PrimitiveType.Cube, "Right boot", new Vector3(0.2f, 0.12f, 0.1f),
            new Vector3(0.28f, 0.2f, 0.42f), darkMat);

        if (friendly)
        {
            CreatePart(root.transform, PrimitiveType.Cube, "Radio pack", new Vector3(0f, 1.25f, -0.27f),
                new Vector3(0.36f, 0.42f, 0.16f), darkMat);
            // Detailed weapon skin changes with each unlocked tier.
            CreatePart(root.transform, PrimitiveType.Cube, "Rifle receiver", new Vector3(0.43f, 1.08f, 0.37f),
                new Vector3(0.17f, 0.16f, 0.68f), weaponMetalMat);
            CreatePart(root.transform, PrimitiveType.Cylinder, "Rifle barrel", new Vector3(0.43f, 1.1f, 0.79f),
                new Vector3(0.055f, 0.28f, 0.055f), weaponMetalMat).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePart(root.transform, PrimitiveType.Cube, "Rifle sight", new Vector3(0.43f, 1.21f, 0.35f),
                new Vector3(0.09f, 0.08f, 0.16f), weaponGlowMat);
            CreatePart(root.transform, PrimitiveType.Cube, "Rifle grip", new Vector3(0.43f, 0.91f, 0.25f),
                new Vector3(0.11f, 0.22f, 0.16f), weaponAccentMat);
            CreatePart(root.transform, PrimitiveType.Cube, "Chest tactical panel", new Vector3(0f, 1.28f, 0.28f),
                new Vector3(0.3f, 0.13f, 0.035f), weaponAccentMat);
            CreatePart(root.transform, PrimitiveType.Cube, "Left shoulder armor", new Vector3(-0.48f, 1.38f, 0.02f),
                new Vector3(0.29f, 0.2f, 0.3f), armorMat);
            CreatePart(root.transform, PrimitiveType.Cube, "Right shoulder armor", new Vector3(0.48f, 1.38f, 0.02f),
                new Vector3(0.29f, 0.2f, 0.3f), armorMat);
            CreatePart(root.transform, PrimitiveType.Cube, "Left knee pad", new Vector3(-0.2f, 0.48f, 0.16f),
                new Vector3(0.22f, 0.17f, 0.09f), weaponAccentMat);
            CreatePart(root.transform, PrimitiveType.Cube, "Right knee pad", new Vector3(0.2f, 0.48f, 0.16f),
                new Vector3(0.22f, 0.17f, 0.09f), weaponAccentMat);
            if (weaponTier >= 1)
            {
                CreatePart(root.transform, PrimitiveType.Cube, "Dual barrel weapon module",
                    new Vector3(0.43f, 1.08f, 0.66f), new Vector3(0.24f, 0.13f, 0.42f), weaponAccentMat);
                CreatePart(root.transform, PrimitiveType.Cylinder, "Upper rapid barrel",
                    new Vector3(0.36f, 1.1f, 0.88f), new Vector3(0.045f, 0.22f, 0.045f), weaponMetalMat)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                CreatePart(root.transform, PrimitiveType.Cylinder, "Lower rapid barrel",
                    new Vector3(0.5f, 1.1f, 0.88f), new Vector3(0.045f, 0.22f, 0.045f), weaponMetalMat)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            if (weaponTier >= 2)
            {
                CreatePart(root.transform, PrimitiveType.Cylinder, "Heavy launcher tube",
                    new Vector3(0.43f, 1.18f, 0.58f), new Vector3(0.16f, 0.36f, 0.16f), weaponMetalMat)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                CreatePart(root.transform, PrimitiveType.Cube, "Launcher gold trim",
                    new Vector3(0.43f, 1.3f, 0.56f), new Vector3(0.3f, 0.07f, 0.22f), weaponAccentMat);
                CreatePart(root.transform, PrimitiveType.Cube, "Back ammunition pack",
                    new Vector3(0f, 1.27f, -0.39f), new Vector3(0.46f, 0.48f, 0.22f), weaponMetalMat);
            }
            if (weaponTier >= 3)
            {
                CreatePart(root.transform, PrimitiveType.Cylinder, "Twin explosive launcher left",
                    new Vector3(0.27f, 1.2f, 0.72f), new Vector3(0.13f, 0.34f, 0.13f), weaponGlowMat)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                CreatePart(root.transform, PrimitiveType.Cylinder, "Twin explosive launcher right",
                    new Vector3(0.59f, 1.2f, 0.72f), new Vector3(0.13f, 0.34f, 0.13f), weaponGlowMat)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }
        else
        {
            CreatePart(root.transform, PrimitiveType.Cube, "Shoulder pad left", new Vector3(-0.5f, 1.4f, 0f),
                new Vector3(0.32f, 0.2f, 0.3f), bossMat);
            CreatePart(root.transform, PrimitiveType.Cube, "Shoulder pad right", new Vector3(0.5f, 1.4f, 0f),
                new Vector3(0.32f, 0.2f, 0.3f), bossMat);
        }

        ConfigureCharacterLod(root, uniform);

        CharacterMotion motion = new CharacterMotion();
        motion.root = root;
        motion.leftArm = leftArm.transform;
        motion.rightArm = rightArm.transform;
        motion.leftLeg = leftLeg.transform;
        motion.rightLeg = rightLeg.transform;
        motion.leftArmBase = motion.leftArm.localRotation;
        motion.rightArmBase = motion.rightArm.localRotation;
        motion.leftLegBase = motion.leftLeg.localRotation;
        motion.rightLegBase = motion.rightLeg.localRotation;
        motion.phase = Random.Range(0f, 6.28f);
        characterMotions.Add(motion);
        return root;
    }

    private void AnimateCharacters()
    {
        for (int i = characterMotions.Count - 1; i >= 0; i--)
        {
            CharacterMotion motion = characterMotions[i];
            if (motion == null || motion.root == null)
            {
                characterMotions.RemoveAt(i);
                continue;
            }
            float swing = Mathf.Sin(Time.time * 7f + motion.phase) * 28f;
            if (motion.root.name == "Giant friendly-style boss")
            {
                float armPose = bossAttackStage == 1 ? -72f : (bossAttackStage == 2 ? 58f : 0f);
                motion.leftArm.localRotation = motion.leftArmBase * Quaternion.Euler(armPose, 0f, -24f);
                motion.rightArm.localRotation = motion.rightArmBase * Quaternion.Euler(armPose, 0f, 24f);
                motion.leftLeg.localRotation = motion.leftLegBase * Quaternion.Euler(bossAttackStage == 2 ? -24f : 0f, 0f, 0f);
                motion.rightLeg.localRotation = motion.rightLegBase * Quaternion.Euler(bossAttackStage == 2 ? 24f : 0f, 0f, 0f);
            }
            else
            {
                motion.leftArm.localRotation = motion.leftArmBase * Quaternion.Euler(swing, 0f, -12f);
                motion.rightArm.localRotation = motion.rightArmBase * Quaternion.Euler(-swing, 0f, 12f);
                motion.leftLeg.localRotation = motion.leftLegBase * Quaternion.Euler(-swing, 0f, 0f);
                motion.rightLeg.localRotation = motion.rightLegBase * Quaternion.Euler(swing, 0f, 0f);
            }

            // Add a small running bounce to soldiers and enemies without
            // disturbing the boss movement controller.
            if (motion.root.name != "Giant friendly-style boss")
            {
                Vector3 rootPosition = motion.root.transform.position;
                rootPosition.y = Mathf.Abs(Mathf.Sin(Time.time * 14f + motion.phase)) * 0.09f;
                motion.root.transform.position = rootPosition;
            }
        }
    }

    private void BeginWave()
    {
        phase = Phase.Horde;
        wavePause = 0f;
        RefreshSoldiers();
        zombiesSpawned = 0;
        zombiesDefeated = 0;
        spawnTimer = 0.65f;
        status = "İSTİLA BAŞLADI - DALGA " + wave;

        // Make the invasion visibly start immediately instead of waiting for
        // the first repeating spawn timer. The three lanes are populated at once.
        SpawnZombie(-1);
        SpawnZombie(0);
        SpawnZombie(1);
        zombiesSpawned = 3;
        Debug.Log("[Depo4] Invasion wave " + wave + " started; first three enemies spawned.");
    }

    private void UpdateHorde()
    {
        spawnTimer -= Time.deltaTime;
        int count = 12 + wave * 5;
        if (zombiesSpawned < count && spawnTimer <= 0f)
        {
            int burst = wave >= 4 ? 3 : (wave >= 2 ? 2 : 1);
            for (int n = 0; n < burst && zombiesSpawned < count; n++)
            {
                int lane = Random.Range(-1, 2);
                SpawnZombie(lane);
                zombiesSpawned++;
            }
            spawnTimer = Mathf.Max(0.30f, 1.2f - wave * 0.09f);
            if (zombiesSpawned % 8 == 0) SpawnSupplyBox(Random.Range(-1, 2), zombiesSpawned % 16 == 0);
            // Walk-through reinforcement gates add soldiers on contact.
            if (zombiesSpawned % 6 == 0) SpawnSoldierGate(Random.Range(-1, 2), zombiesSpawned % 12 == 0 ? 5 : 2);
            if (zombiesSpawned % 6 == 0)
            {
                int rewardLane = Random.Range(-1, 2);
                if ((zombiesSpawned / 6) % 2 == 0) SpawnCoinReward(rewardLane);
                else SpawnWeaponReward(rewardLane, Mathf.Clamp(weaponTier + 1, 1, 3));
            }
            if (zombiesSpawned % 10 == 0)
            {
                int upgradeTier = wave >= 3 ? 2 : (wave >= 2 ? 1 : 1);
                if (zombiesSpawned >= count - 2) upgradeTier = Mathf.Min(3, upgradeTier + 1);
                SpawnObstacle(Random.Range(-1, 2), upgradeTier);
            }
        }
        if (zombiesDefeated >= count && targets.Find(t => !t.boss && !t.box) == null)
        {
            wavePause += Time.deltaTime;
            if (wavePause > 1.5f) { wavePause = 0f; BeginBoss(); }
        }
    }

    private void SpawnZombie(int lane)
    {
        GameObject z = CreateHumanoid("Hostile infected", zombieMat, skinMat,
            darkMat, darkMat, false, false);
        z.transform.position = new Vector3(lane * LaneWidth, 0f, 18f);
        targets.Add(new Target { go = z, hp = 1, lane = lane, speed = 4.2f + wave * 0.15f });
    }

    private void SpawnSupplyBox(int lane, bool doubleBonus)
    {
        GameObject box = new GameObject(doubleBonus ? "Blue 2x soldier supply crate" : "Blue +1 soldier supply crate");
        box.transform.position = new Vector3(lane * LaneWidth, 0.68f, 20f);
        CreatePart(box.transform, PrimitiveType.Cube, "Crate body", Vector3.zero,
            new Vector3(1.12f, 1.12f, 1.12f), boxMat);
        CreatePart(box.transform, PrimitiveType.Cube, "Front metal band", new Vector3(0f, 0f, 0.57f),
            new Vector3(1.18f, 0.13f, 0.08f), crateEdgeMat);
        CreatePart(box.transform, PrimitiveType.Cube, "Vertical metal band", new Vector3(0f, 0f, 0.58f),
            new Vector3(0.13f, 1.18f, 0.08f), crateEdgeMat);
        CreatePart(box.transform, PrimitiveType.Cube, "Supply plus sign vertical", new Vector3(0f, 0f, 0.64f),
            new Vector3(0.16f, 0.62f, 0.05f), whiteMat);
        CreatePart(box.transform, PrimitiveType.Cube, "Supply plus sign horizontal", new Vector3(0f, 0f, 0.65f),
            new Vector3(0.62f, 0.16f, 0.05f), whiteMat);
        if (doubleBonus)
            CreatePart(box.transform, PrimitiveType.Cube, "Double bonus badge", new Vector3(0f, 0.38f, 0.67f),
                new Vector3(0.38f, 0.18f, 0.05f), windowMat);
        ConfigureSimpleLod(box, boxMat, Vector3.one * 0.85f);
        targets.Add(new Target { go = box, hp = 5, lane = lane, speed = 2.8f, box = true, multiplier = doubleBonus });
    }

    private void SpawnSoldierGate(int lane, int bonus)
    {
        GameObject gate = new GameObject("Soldier reinforcement gate +" + bonus);
        gate.transform.position = new Vector3(lane * LaneWidth, 0f, 23f);
        Material gateMaterial = MakeMat(new Color(0.12f, 0.72f, 0.48f));
        Material signMaterial = MakeMat(new Color(0.035f, 0.18f, 0.15f));
        CreatePart(gate.transform, PrimitiveType.Cube, "Left gate post", new Vector3(-1.05f, 1.05f, 0f), new Vector3(0.18f, 2.1f, 0.18f), gateMaterial);
        CreatePart(gate.transform, PrimitiveType.Cube, "Right gate post", new Vector3(1.05f, 1.05f, 0f), new Vector3(0.18f, 2.1f, 0.18f), gateMaterial);
        CreatePart(gate.transform, PrimitiveType.Cube, "Gate top beam", new Vector3(0f, 2.08f, 0f), new Vector3(2.25f, 0.18f, 0.18f), gateMaterial);
        CreatePart(gate.transform, PrimitiveType.Cube, "Gate bonus sign", new Vector3(0f, 1.55f, -0.02f), new Vector3(0.92f, 0.48f, 0.12f), signMaterial);
        targets.Add(new Target { go = gate, hp = 1, lane = lane, speed = 4.2f, soldierGate = true, rewardValue = bonus });
    }

    private void SpawnCoinReward(int lane)
    {
        GameObject reward = new GameObject("Gold coin reward");
        reward.transform.position = new Vector3(lane * LaneWidth, 1.05f, 21f);
        Material gold = MakeMat(new Color(1f, 0.72f, 0.08f));
        GameObject coin = CreatePart(reward.transform, PrimitiveType.Cylinder, "Large visible gold coin",
            Vector3.zero, new Vector3(0.72f, 0.12f, 0.72f), gold);
        coin.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreatePart(reward.transform, PrimitiveType.Cylinder, "Coin center emboss",
            new Vector3(0f, 0f, -0.07f), new Vector3(0.38f, 0.035f, 0.38f), whiteMat)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        targets.Add(new Target { go = reward, lane = lane, speed = 3.2f, coinReward = true, rewardValue = 10 });
    }

    private void SpawnWeaponReward(int lane, int tier)
    {
        GameObject reward = new GameObject("Weapon pickup reward");
        reward.transform.position = new Vector3(lane * LaneWidth, 0.9f, 21f);
        CreatePart(reward.transform, PrimitiveType.Cube, "Weapon pickup body",
            Vector3.zero, new Vector3(0.82f, 0.24f, 0.42f), weaponMetalMat);
        CreatePart(reward.transform, PrimitiveType.Cube, "Weapon barrel",
            new Vector3(0f, 0.08f, 0.36f), new Vector3(0.16f, 0.14f, 0.55f), weaponAccentMat);
        CreatePart(reward.transform, PrimitiveType.Cube, "Weapon glowing pickup marker",
            new Vector3(0f, 0.23f, 0f), new Vector3(0.42f, 0.08f, 0.28f), weaponGlowMat);
        targets.Add(new Target { go = reward, lane = lane, speed = 3.1f, weaponReward = true, weaponPickupTier = tier });
    }

    private void SpawnSoldierReward(int lane)
    {
        GameObject reward = new GameObject("Extra soldier reward");
        reward.transform.position = new Vector3(lane * LaneWidth, 0.8f, 21f);
        CreatePart(reward.transform, PrimitiveType.Capsule, "Mini reinforcement soldier",
            Vector3.zero, new Vector3(0.48f, 0.58f, 0.42f), soldierMat);
        CreatePart(reward.transform, PrimitiveType.Sphere, "Reinforcement gold marker",
            new Vector3(0f, 0.72f, 0f), Vector3.one * 0.22f, goldRewardMat);
        targets.Add(new Target { go = reward, lane = lane, speed = 3.1f, soldierReward = true });
    }

    private void SpawnObstacle(int lane, int upgradeTier)
    {
        GameObject obstacle = new GameObject("Orange and white road barricade");
        obstacle.transform.position = new Vector3(lane * LaneWidth, 0f, 22f);
        CreatePart(obstacle.transform, PrimitiveType.Cube, "Barrier cross beam",
            new Vector3(0f, 0.9f, 0f), new Vector3(2.15f, 0.34f, 0.4f), obstacleMat);
        CreatePart(obstacle.transform, PrimitiveType.Cube, "Reflective stripe left",
            new Vector3(-0.55f, 0.9f, 0.215f), new Vector3(0.25f, 0.36f, 0.04f), whiteMat);
        CreatePart(obstacle.transform, PrimitiveType.Cube, "Reflective stripe right",
            new Vector3(0.55f, 0.9f, 0.215f), new Vector3(0.25f, 0.36f, 0.04f), whiteMat);
        CreatePart(obstacle.transform, PrimitiveType.Cube, "Left barrier leg",
            new Vector3(-0.72f, 0.38f, 0f), new Vector3(0.24f, 0.82f, 0.3f), darkMat);
        CreatePart(obstacle.transform, PrimitiveType.Cube, "Right barrier leg",
            new Vector3(0.72f, 0.38f, 0f), new Vector3(0.24f, 0.82f, 0.3f), darkMat);
        CreatePart(obstacle.transform, PrimitiveType.Cube, "Warning beacon",
            new Vector3(0f, 1.18f, 0f), new Vector3(0.24f, 0.18f, 0.24f), windowMat);
        // A visible weapon pickup sits on the barricade; breaking it unlocks the upgrade.
        Material pickupMat = upgradeTier >= 3 ? MakeMat(new Color(1f, 0.28f, 0.12f)) :
            (upgradeTier == 2 ? MakeMat(new Color(0.95f, 0.72f, 0.12f)) : MakeMat(new Color(0.2f, 0.95f, 0.9f)));
        // A miniature, readable gun model is mounted above the barricade as the pickup.
        CreatePart(obstacle.transform, PrimitiveType.Cube, "Weapon pickup receiver",
            new Vector3(0f, 1.52f, 0.05f), new Vector3(0.48f, 0.2f, 0.62f), weaponMetalMat);
        CreatePart(obstacle.transform, PrimitiveType.Cylinder, "Weapon pickup barrel",
            new Vector3(0f, 1.54f, 0.48f), new Vector3(0.09f, 0.3f, 0.09f), weaponMetalMat)
            .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreatePart(obstacle.transform, PrimitiveType.Cube, "Weapon pickup energy stripe",
            new Vector3(0f, 1.66f, 0.06f), new Vector3(0.38f, 0.055f, 0.42f), pickupMat);
        if (upgradeTier >= 2)
        {
            CreatePart(obstacle.transform, PrimitiveType.Cylinder, "Weapon pickup launcher tube",
                new Vector3(0f, 1.58f, 0.18f), new Vector3(0.17f, 0.28f, 0.17f), pickupMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        if (upgradeTier >= 3)
        {
            CreatePart(obstacle.transform, PrimitiveType.Cylinder, "Weapon pickup side tube left",
                new Vector3(-0.22f, 1.56f, 0.22f), new Vector3(0.1f, 0.24f, 0.1f), pickupMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePart(obstacle.transform, PrimitiveType.Cylinder, "Weapon pickup side tube right",
                new Vector3(0.22f, 1.56f, 0.22f), new Vector3(0.1f, 0.24f, 0.1f), pickupMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        // Barricades have five hit points and break after five direct shots.
        ConfigureSimpleLod(obstacle, obstacleMat, new Vector3(1.2f, 0.65f, 0.3f));
        targets.Add(new Target { go = obstacle, hp = 5, lane = lane, speed = 3.1f, obstacle = true, weaponPickupTier = upgradeTier });
    }

    private void BeginBoss()
    {
        phase = Phase.Boss;
        bossMaxHp = wave * 1000;
        bossHp = bossMaxHp;
        bossLane = 0;
        bossAttackLane = 0;
        bossAttackStage = 0;
        bossAttackTimer = 1.2f;
        if (bossWarning != null) Destroy(bossWarning);
        GameObject b = CreateHumanoid("Giant friendly-style boss", bossMat, skinMat,
            bossMat, darkMat, false, true);
        b.transform.position = new Vector3(0f, 0f, 23f);
        targets.Add(new Target { go = b, hp = bossHp, lane = bossLane, speed = 1.35f, boss = true });
        bossWarning = MakeCube("Boss attack lane warning", new Vector3(0f, 0.045f, 1.25f),
            new Vector3(2.55f, 0.06f, 1.8f), obstacleMat);
        Collider warningCollider = bossWarning.GetComponent<Collider>();
        if (warningCollider != null) Destroy(warningCollider);
        bossWarning.SetActive(false);
        status = "BÖLÜM SONU CANAVARI GELİYOR!";
    }

    private void UpdateBoss()
    {
        Target boss = targets.Find(t => t.boss);
        if (boss == null || boss.go == null) return;
        Vector3 p = boss.go.transform.position;
        float dt = Time.deltaTime;

        // The boss advances once, then remains anchored at the arena line.
        if (bossAttackStage == 0)
        {
            p.z = Mathf.MoveTowards(p.z, 13.5f, 2.8f * dt);
            if (p.z <= 13.55f)
            {
                p.z = 13.5f;
                bossAttackStage = 1;
                bossAttackTimer = 0.9f;
                bossAttackLane = Random.Range(-1, 2);
                status = "CANAVAR SALDIRI HAZIRLIĞINDA!";
            }
        }
        else if (bossAttackStage == 1)
        {
            bossAttackTimer -= dt;
            if (bossWarning != null)
            {
                bossWarning.transform.position = new Vector3(bossAttackLane * LaneWidth, 0.045f, 1.25f);
                if (!bossWarning.activeSelf) bossWarning.SetActive(true);
            }
            if (bossAttackTimer <= 0f)
            {
                bossAttackStage = 2;
                bossAttackTimer = 0.42f;
                status = "SALDIRI HATTI! ŞERİT DEĞİŞTİR!";
            }
        }
        else if (bossAttackStage == 2)
        {
            bossAttackTimer -= dt;
            if (bossAttackTimer <= 0f)
            {
                if (playerLane == bossAttackLane && soldierCount > 0)
                {
                    LoseSoldier();
                    status = "CANAVAR VURUŞU! 1 ASKER KAYBEDİLDİ";
                }
                else status = "SALDIRIDAN MANEVRAYLA KAÇTIN!";
                if (bossWarning != null) bossWarning.SetActive(false);
                bossAttackStage = 3;
                bossAttackTimer = 1.05f;
            }
        }
        else
        {
            bossAttackTimer -= dt;
            if (bossAttackTimer <= 0f)
            {
                bossAttackLane = Random.Range(-1, 2);
                bossAttackStage = 1;
                bossAttackTimer = 0.9f;
                status = "CANAVAR YENİDEN SALDIRI HAZIRLIYOR!";
            }
        }

        // Boss remains fixed at the same battlefield position after its approach.
        p.x = 0f;
        p.z = bossAttackStage == 0 ? p.z : 13.5f;
        p.y = 0f;
        boss.go.transform.position = p;
        boss.go.transform.rotation = Quaternion.Euler(0f, bossAttackLane * 9f, 0f);
        boss.lane = 0;
    }

    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) ChangeLane(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) ChangeLane(1);

        // Dragging across the screen changes lanes continuously while the finger is held.
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                dragging = true;
                dragStart = touch.position;
            }
            else if (dragging && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary))
            {
                ApplyDragMovement(touch.position);
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                if (dragging) ApplyDragMovement(touch.position);
                dragging = false;
            }
            return;
        }

        if (Input.GetMouseButtonDown(0)) { dragging = true; dragStart = Input.mousePosition; }
        if (Input.GetMouseButton(0) && dragging) ApplyDragMovement(Input.mousePosition);
        if (Input.GetMouseButtonUp(0)) dragging = false;
    }

    private void ApplyDragMovement(Vector2 pointerPosition)
    {
        // Finger movement is converted to world-space movement. The full screen
        // width maps to the complete playable horizontal range.
        float dx = pointerPosition.x - dragStart.x;
        float screenWidth = Mathf.Max(1f, Screen.width);
        playerTargetX = Mathf.Clamp(
            playerTargetX + dx * (DragWorldWidth / screenWidth),
            -LaneWidth, LaneWidth);

        // Keep lane-based boss attack logic synchronized with the squad's position.
        playerLane = Mathf.Clamp(Mathf.RoundToInt(playerTargetX / LaneWidth), -1, 1);
        dragStart = pointerPosition;
    }

    private void ChangeLane(int direction)
    {
        playerLane = Mathf.Clamp(playerLane + direction, -1, 1);
        playerTargetX = playerLane * LaneWidth;
    }

    private void UpdateSquadMovement()
    {
        // Move the whole living squad smoothly; no Rigidbody is required because
        // these soldiers are runtime-generated characters, not physics vehicles.
        float follow = 1f - Mathf.Exp(-12f * Time.deltaTime);
        for (int i = 0; i < soldiers.Count; i++)
        {
            if (soldiers[i] == null) continue;
            Vector3 p = soldiers[i].transform.position;
            float offset = ((i % 5) - 2) * 0.58f;
            float formationX = Mathf.Clamp(playerTargetX + offset, -4.5f, 4.5f);
            p.x = Mathf.Lerp(p.x, formationX, follow);
            soldiers[i].transform.position = p;
        }
    }

    private void UpdateTargets()
    {
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            Target t = targets[i];
            if (t.go == null) { targets.RemoveAt(i); continue; }
            if (t.boss) continue;
            Vector3 targetPosition = t.go.transform.position;
            targetPosition.z -= t.speed * Time.deltaTime;

            // Only zombies actively steer toward the soldier's current lane.
            // Boxes and barriers keep their own lane so the player can dodge them.
            if (!t.box && !t.obstacle && !t.coinReward && !t.weaponReward && !t.soldierReward)
            {
                // Enemies home toward the actual living squad center, never toward projectiles.
                float squadX = GetSquadCenterX();
                targetPosition.x = Mathf.MoveTowards(targetPosition.x, squadX, 5.2f * Time.deltaTime);
                t.lane = Mathf.RoundToInt(targetPosition.x / LaneWidth);
            }
            t.go.transform.position = targetPosition;

            if (targetPosition.z <= 1.1f)
            {
                bool reward = t.coinReward || t.weaponReward || t.soldierReward || t.soldierGate;
                bool sameLaneCollision = Mathf.Abs(targetPosition.x - GetSquadCenterX()) <= (reward ? 1.8f : 1.35f);
                if (sameLaneCollision && reward)
                {
                    if (t.coinReward) { coinCount += t.rewardValue; score += t.rewardValue; status = "+" + t.rewardValue + " ALTIN"; }
                    else if (t.weaponReward) { weaponTier = Mathf.Max(weaponTier, t.weaponPickupTier); status = "SİLAH GÜÇLENDİ! SEVİYE " + weaponTier; }
                    else if (t.soldierGate) { soldierCount += t.rewardValue; status = "TAKVİYE KAPISI: +" + t.rewardValue + " ASKER"; }
                    else { soldierCount++; status = "EKSTRA ASKER KAZANDIN!"; }
                    if (t.soldierReward || t.soldierGate) RefreshSoldiers();
                    if (t.weaponReward) RefreshSoldiers();
                }
                else if (sameLaneCollision && (t.obstacle || (!t.box && !reward && t.hp < 999999)))
                {
                    LoseSoldier();
                    if (!t.obstacle) zombiesDefeated++;
                    status = t.obstacle ? "ENGELE ÇARPTIN - 1 ASKER KAYBEDİLDİ" : "CANAVAR ÇARPMASI - 1 ASKER KAYBEDİLDİ";
                }
                Destroy(t.go); targets.RemoveAt(i);
            }
        }
    }

    private float GetSquadCenterX()
    {
        float total = 0f;
        int count = 0;
        for (int i = 0; i < soldiers.Count; i++)
        {
            if (soldiers[i] == null) continue;
            total += soldiers[i].transform.position.x;
            count++;
        }
        return count > 0 ? total / count : playerLane * LaneWidth;
    }

    private void FireAtTarget()
    {
        // Every living soldier fires from their own rifle position.
        for (int s = 0; s < soldiers.Count; s++)
        {
            GameObject soldier = soldiers[s];
            if (soldier == null) continue;
            int shots = weaponTier >= 2 ? 2 : 1;
            for (int i = 0; i < shots; i++)
            {
                float side = shots == 2 ? (i == 0 ? -0.16f : 0.16f) : 0f;
                GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bullet.name = "Soldier rifle projectile";
                bullet.transform.position = soldier.transform.position + new Vector3(side, 1.1f, 0.82f);
                bullet.transform.localScale = Vector3.one * (weaponTier >= 2 ? 0.25f : 0.16f);
                bullet.GetComponent<Renderer>().material = weaponTier >= 2 ? obstacleMat : bulletMat;
                bullets.Add(bullet);
                bulletDamage[bullet] = weaponTier >= 2 ? 2 : 1;
            }
        }
    }

    private System.Collections.IEnumerator HitAfterDelay(Target target, GameObject bullet, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (bullet != null) { bullets.Remove(bullet); bulletTargets.Remove(bullet); Destroy(bullet); }
        if (target == null || target.go == null || !targets.Contains(target)) yield break;
        ApplyTargetHit(target);
    }

    private void UpdateBullets()
    {
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            GameObject bullet = bullets[i];
            if (bullet == null) { bullets.RemoveAt(i); continue; }
            bullet.transform.position += Vector3.forward * (55f * Time.deltaTime);
            bullet.transform.Rotate(Vector3.up, 540f * Time.deltaTime, Space.Self);
            bool hit = false;
            for (int j = targets.Count - 1; j >= 0; j--)
            {
                Target target = targets[j];
                int bulletLane = Mathf.RoundToInt(bullet.transform.position.x / LaneWidth);
                if (target.go == null || target.hp >= 999999) continue;
                if (!target.boss && target.lane != bulletLane) continue;
                if (target.boss && Mathf.Abs(target.go.transform.position.x - bullet.transform.position.x) > 4.8f) continue;
                if (Mathf.Abs(target.go.transform.position.z - bullet.transform.position.z) <= 0.85f)
                {
                    int damage = bulletDamage.ContainsKey(bullet) ? bulletDamage[bullet] : 1;
                    if (!target.boss && !target.box && !target.obstacle)
                        ApplyTargetHit(target); // One bullet always defeats exactly one zombie.
                    else
                        for (int d = 0; d < damage && targets.Contains(target); d++) ApplyTargetHit(target);
                    // One projectile resolves against one target only; no splash damage.
                    hit = true;
                    break;
                }
            }
            if (hit || bullet.transform.position.z > 26f)
            {
                bullets.RemoveAt(i);
                bulletDamage.Remove(bullet);
                Destroy(bullet);
            }
        }
    }

    private void ApplyTargetHit(Target target)
    {
        if (target == null || target.go == null || !targets.Contains(target)) return;
        target.hp--;
        if (target.boss) bossHp = target.hp;
        if (target.box)
        {
            // Reinforcements are granted once, only when the crate is destroyed.
            status = "TAKVİYE KASASI VURULDU";
        }
        if (target.obstacle && target.hp > 0)
        {
            target.go.transform.localScale *= 0.94f;
            status = "ENGEL HASAR ALDI: " + target.hp + " CAN";
        }
        if (target.hp <= 0)
        {
            if (target.box)
            {
                soldierCount += target.multiplier ? 2 : 1;
                RefreshSoldiers();
                status = "TAKVİYE KASASI AÇILDI: +" + (target.multiplier ? 2 : 1) + " ASKER";
            }
            else if (target.obstacle)
            {
                status = "SİLAH YÜKSELTİLDİ! SEVİYE " + target.weaponPickupTier;
                weaponTier = Mathf.Max(weaponTier, target.weaponPickupTier);
                RefreshSoldiers();
            }
            else if (target.boss) { wave++; status = "BOSS YENİLDİ"; }
            else zombiesDefeated++;
            targets.Remove(target);
            if (!target.boss && !target.box && !target.obstacle)
                StartCoroutine(PlayZombieDefeat(target.go));
            else
                Destroy(target.go);
            if (target.boss) { phase = Phase.Horde; BeginWave(); }
        }
    }

    private System.Collections.IEnumerator PlayZombieDefeat(GameObject zombie)
    {
        if (zombie == null) yield break;
        Renderer[] renderers = zombie.GetComponentsInChildren<Renderer>();
        Color[] startColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) startColors[i] = renderers[i].material.color;

        Vector3 startScale = zombie.transform.localScale;
        const float duration = 0.22f;
        float elapsed = 0f;
        while (elapsed < duration && zombie != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            zombie.transform.localScale = Vector3.Lerp(startScale, startScale * 0.08f, t);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = startColors[i];
                c.a = 1f - t;
                renderers[i].material.color = c;
            }
            yield return null;
        }
        if (zombie != null) Destroy(zombie);
    }

    private void LoseSoldier()
    {
        if (soldierCount <= 0) return;
        soldierCount--;
        RefreshSoldiers();
        if (soldierCount <= 0) { phase = Phase.GameOver; status = "TAKIM YENİLDİ"; adMob?.ShowGameOverAd(); }
    }

    private void OnGUI()
    {
        if (!string.IsNullOrEmpty(startupError))
        {
            GUIStyle errorStyle = new GUIStyle(GUI.skin.label);
            errorStyle.fontSize = Mathf.Max(16, Screen.width / 24);
            errorStyle.normal.textColor = Color.white;
            errorStyle.wordWrap = true;
            GUI.Box(new Rect(12f, 12f, Screen.width - 24f, Screen.height - 24f), GUIContent.none);
            GUI.Label(new Rect(24f, 28f, Screen.width - 48f, Screen.height - 56f),
                "OYUN BAŞLATILAMADI\n\n" + startupError + "\n\nUnity Console'a hata kaydedildi.", errorStyle);
            return;
        }
        // The opening presentation uses the live 3D scene as its backdrop.
        // It is drawn with IMGUI so it does not require extra packages or scene objects.
        float scale = Mathf.Clamp(Screen.width / 420f, 0.78f, 1.35f);
        float margin = 12f * scale;
        float top = 10f * scale;
        float contentWidth = Screen.width - margin * 2f;

        if (phase == Phase.Ready)
        {
            Color previousColor = GUI.color;
            GUI.color = new Color(0.025f, 0.055f, 0.09f, 0.78f);
            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), GUIContent.none);
            GUI.color = previousColor;

            float panelWidth = Mathf.Min(Screen.width - 28f * scale, 390f * scale);
            float panelHeight = 390f * scale;
            float panelX = (Screen.width - panelWidth) * 0.5f;
            float panelY = (Screen.height - panelHeight) * 0.5f;
            GUI.color = new Color(0.035f, 0.075f, 0.12f, 0.94f);
            GUI.Box(new Rect(panelX, panelY, panelWidth, panelHeight), GUIContent.none);
            GUI.color = previousColor;

            GUIStyle gameTitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(31f * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            gameTitle.normal.textColor = new Color(0.95f, 0.98f, 1f);
            GUIStyle subtitle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(16f * scale),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            subtitle.normal.textColor = new Color(0.68f, 0.85f, 0.96f);
            GUIStyle instructions = new GUIStyle(subtitle)
            {
                fontSize = Mathf.RoundToInt(15f * scale),
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(panelX + 12f * scale, panelY + 38f * scale,
                panelWidth - 24f * scale, 92f * scale), "ZOMBIE DEFENSE\nLAST STAND", gameTitle);
            GUI.Label(new Rect(panelX + 18f * scale, panelY + 132f * scale,
                panelWidth - 36f * scale, 42f * scale),
                "ŞEHRİ SAVUN. TAKIMINI KORU.", subtitle);
            GUI.Label(new Rect(panelX + 20f * scale, panelY + 190f * scale,
                panelWidth - 40f * scale, 92f * scale),
                "Parmağını sağa-sola sürükleyerek\nas­kerlerini yönlendir. Askerlerin otomatik ateş eder.\nAltınları ve güçlendirmeleri topla.", instructions);
            GUIStyle startStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(21f * scale),
                fontStyle = FontStyle.Bold
            };
            float startWidth = panelWidth - 48f * scale;
            float startHeight = 62f * scale;
            if (GUI.Button(new Rect(panelX + 24f * scale,
                    panelY + panelHeight - 86f * scale, startWidth, startHeight),
                    "OYUNA BAŞLA", startStyle))
            {
                BeginWave();
            }
            return;
        }

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(23f * scale),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        GUIStyle infoStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(17f * scale),
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.RoundToInt(17f * scale),
            fontStyle = FontStyle.Bold
        };

        GUI.Box(new Rect(margin * 0.5f, top * 0.5f, Screen.width - margin, 92f * scale), GUIContent.none);
        GUI.Label(new Rect(margin, top, contentWidth, 38f * scale), status, titleStyle);
        GUI.Label(new Rect(margin, top + 42f * scale, contentWidth, 32f * scale),
            "TAKIM: " + soldierCount + "    ALTIN: " + coinCount + "    PUAN: " + score + "    BÖLÜM: " + wave, infoStyle);

        if (phase == Phase.Ready)
        {
            GUIStyle readyStyle = new GUIStyle(titleStyle)
            {
                fontSize = Mathf.RoundToInt(25f * scale),
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(margin, Screen.height * 0.52f, contentWidth, 100f * scale),
                "BAŞLAMAK İÇİN\nEKRANA DOKUN", readyStyle);
            return;
        }

        if (phase == Phase.Boss || phase == Phase.Horde)
        {
            if (phase == Phase.Boss)
                GUI.Label(new Rect(margin, top + 78f * scale, contentWidth, 42f * scale),
                    "DEV YARATIK CANI: " + bossHp + " / " + bossMaxHp, infoStyle);
            float controlWidth = Mathf.Min(132f * scale, (contentWidth - 18f * scale) * 0.5f);
            float controlY = Screen.height - 76f * scale;
            if (GUI.Button(new Rect(margin, controlY, controlWidth, 58f * scale), "SOL"))
                ChangeLane(-1);
            if (GUI.Button(new Rect(Screen.width - margin - controlWidth, controlY,
                    controlWidth, 58f * scale), "SAĞ"))
                ChangeLane(1);
        }

        if (phase == Phase.GameOver)
        {
            float buttonWidth = Mathf.Min(260f * scale, contentWidth);
            float buttonHeight = 54f * scale;
            float centerY = Screen.height * 0.5f;
            GUI.Label(new Rect(margin, centerY - 72f * scale, contentWidth, 58f * scale),
                "OYUN BİTTİ", titleStyle);
            if (GUI.Button(new Rect((Screen.width - buttonWidth) * 0.5f,
                    centerY + 2f * scale, buttonWidth, buttonHeight), "YENİDEN BAŞLAT", buttonStyle))
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }
}