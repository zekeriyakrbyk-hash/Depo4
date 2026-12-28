using System.Collections.Generic;
using UnityEngine;

public sealed class Depo4Game : MonoBehaviour
{
    private enum Phase { Horde, Boss, GameOver, Victory }
    private sealed class Target
    {
        public GameObject go;
        public int hp;
        public int lane;
        public bool boss;
        public bool box;
        public bool obstacle;
        public bool multiplier;
        public float speed;
        public float hitTimer;
    }

    private readonly List<Target> targets = new List<Target>();
    private readonly List<GameObject> bullets = new List<GameObject>();
    private readonly List<GameObject> soldiers = new List<GameObject>();
    private Material roadMat, soldierMat, zombieMat, bossMat, boxMat, obstacleMat, bulletMat, laneMat, sidewalkMat, buildingMat, windowMat, lampMat, helmetMat;
    private Camera cam;
    private Phase phase = Phase.Horde;
    private int wave = 1, zombiesSpawned, zombiesDefeated, soldierCount = 1, bossMaxHp, bossHp;
    private float spawnTimer, fireTimer, wavePause, bossAttackTimer, bossAttackLane;
    private float roadScroll;
    private int bossLane = 1;
    private Vector2 dragStart;
    private bool dragging;
    private string status = "ZOMBİ İSTİLASI";
    private const float LaneWidth = 3.2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (FindObjectOfType<Depo4Game>() != null) return;
        new GameObject("Depo4 Runtime").AddComponent<Depo4Game>();
    }

    private void Start()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Screen.autorotateToPortrait = true;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        Application.targetFrameRate = 60;
        CreateMaterials();
        CreateWorld();
        RefreshSoldiers();
        BeginWave();
    }

    private void Update()
    {
        if (phase == Phase.GameOver || phase == Phase.Victory) return;
        HandleInput();
        roadScroll += Time.deltaTime * 7f;
        UpdateRoad();
        UpdateTargets();
        UpdateBullets();
        if (phase == Phase.Horde) UpdateHorde();
        else if (phase == Phase.Boss) UpdateBoss();
        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f) { FireAtTarget(); fireTimer = 0.22f; }
    }

    private void CreateMaterials()
    {
        roadMat = MakeMat(new Color(0.12f, 0.15f, 0.18f));
        soldierMat = MakeMat(new Color(0.12f, 0.55f, 0.95f));
        zombieMat = MakeMat(new Color(0.25f, 0.72f, 0.32f));
        bossMat = MakeMat(new Color(0.42f, 0.22f, 0.62f));
        boxMat = MakeMat(new Color(0.08f, 0.72f, 1f));
        obstacleMat = MakeMat(new Color(0.95f, 0.45f, 0.12f));
        bulletMat = MakeMat(new Color(1f, 0.85f, 0.2f));
        laneMat = MakeMat(new Color(0.88f, 0.9f, 0.92f));
        sidewalkMat = MakeMat(new Color(0.3f, 0.34f, 0.39f));
        buildingMat = MakeMat(new Color(0.18f, 0.23f, 0.31f));
        windowMat = MakeMat(new Color(0.95f, 0.72f, 0.3f));
        lampMat = MakeMat(new Color(0.22f, 0.25f, 0.3f));
        helmetMat = MakeMat(new Color(0.08f, 0.32f, 0.62f));
    }

    private Material MakeMat(Color c)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Sprites/Default");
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
        cam.transform.position = new Vector3(0f, 9f, -12f);
        cam.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
        cam.fieldOfView = 58f;

        RenderSettings.ambientLight = new Color(0.65f, 0.68f, 0.72f);
        Light sceneLight = FindObjectOfType<Light>();
        if (sceneLight == null)
            sceneLight = new GameObject("Sun").AddComponent<Light>();
        sceneLight.type = LightType.Directional;
        sceneLight.intensity = 1.25f;
        sceneLight.transform.rotation = Quaternion.Euler(48f, -25f, 0f);

        MakeCube("Road", new Vector3(0f, -0.25f, 15f), new Vector3(10.5f, 0.5f, 52f), roadMat);
        MakeCube("Left sidewalk", new Vector3(-6.1f, -0.08f, 15f), new Vector3(1.6f, 0.28f, 52f), sidewalkMat);
        MakeCube("Right sidewalk", new Vector3(6.1f, -0.08f, 15f), new Vector3(1.6f, 0.28f, 52f), sidewalkMat);
        MakeCube("Left road edge", new Vector3(-5.15f, 0.03f, 15f), new Vector3(0.12f, 0.08f, 52f), laneMat);
        MakeCube("Right road edge", new Vector3(5.15f, 0.03f, 15f), new Vector3(0.12f, 0.08f, 52f), laneMat);

        // Dashed lane dividers make the three playable lanes easy to read.
        for (int segment = 0; segment < 13; segment++)
        {
            float z = -8f + segment * 4.2f;
            MakeCube("Lane divider", new Vector3(-1.6f, 0.035f, z), new Vector3(0.07f, 0.045f, 2.1f), laneMat);
            MakeCube("Lane divider", new Vector3(1.6f, 0.035f, z), new Vector3(0.07f, 0.045f, 2.1f), laneMat);
        }

        // Low-poly city blocks with warm lit windows and street lamps.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 7; i++)
            {
                float z = i * 7f + 1f;
                float height = 4.5f + (i % 3) * 1.6f;
                float x = side * 8.2f;
                MakeCube("City building", new Vector3(x, height * 0.5f, z),
                    new Vector3(3.6f, height, 5.8f), buildingMat);
                for (int row = 0; row < 2; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        MakeCube("Building window", new Vector3(x - 1.15f + col * 1.15f,
                            1.2f + row * 1.55f, z - 2.94f),
                            new Vector3(0.48f, 0.72f, 0.06f), windowMat);
                    }
                }

                if (i % 2 == 0)
                {
                    float lampX = side * 5.75f;
                    MakeCube("Street lamp post", new Vector3(lampX, 2.1f, z + 2.4f),
                        new Vector3(0.12f, 4.2f, 0.12f), lampMat);
                    MakeCube("Street lamp head", new Vector3(lampX, 4.2f, z + 2.4f),
                        new Vector3(0.65f, 0.16f, 0.35f), windowMat);
                }
            }
        }
        MakeCube("Far city skyline", new Vector3(0f, 3f, 48f), new Vector3(35f, 6f, 2f), buildingMat);
    }

    private GameObject MakeCube(string n, Vector3 p, Vector3 s, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n; g.transform.position = p; g.transform.localScale = s;
        g.GetComponent<Renderer>().material = m;
        return g;
    }

    private void UpdateRoad()
    {
        GameObject road = GameObject.Find("Road");
        if (road != null)
        {
            // Lane markings remain visible; subtle movement communicates forward motion.
            road.transform.position = new Vector3(0f, -0.25f, 15f - (roadScroll % 7f) * 0.015f);
        }
    }

    private void RefreshSoldiers()
    {
        foreach (var s in soldiers) if (s != null) Destroy(s);
        soldiers.Clear();
        int shown = Mathf.Min(soldierCount, 21);
        for (int i = 0; i < shown; i++)
        {
            float x = ((i % 5) - 2) * 0.42f;
            float z = -0.25f - (i / 5) * 0.42f;
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Friendly soldier";
            body.transform.position = new Vector3(x, 0.85f, z);
            body.transform.localScale = new Vector3(0.42f, 0.75f, 0.42f);
            body.GetComponent<Renderer>().material = soldierMat;

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Soldier head";
            head.transform.position = new Vector3(x, 1.72f, z + 0.02f);
            head.transform.localScale = new Vector3(0.32f, 0.34f, 0.32f);
            head.GetComponent<Renderer>().material = windowMat;

            GameObject helmet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            helmet.name = "Soldier helmet";
            helmet.transform.position = new Vector3(x, 1.88f, z + 0.02f);
            helmet.transform.localScale = new Vector3(0.36f, 0.16f, 0.36f);
            helmet.GetComponent<Renderer>().material = helmetMat;

            GameObject rifle = MakeCube("Rifle", new Vector3(x + 0.28f, 1.05f, z + 0.25f),
                new Vector3(0.12f, 0.12f, 0.62f), obstacleMat);
            soldiers.Add(body); soldiers.Add(head); soldiers.Add(helmet); soldiers.Add(rifle);
        }
    }

    private void BeginWave()
    {
        phase = Phase.Horde;
        RefreshSoldiers();
        zombiesSpawned = 0; zombiesDefeated = 0;
        spawnTimer = 0.5f;
        status = "İSTİLA " + wave;
    }

    private void UpdateHorde()
    {
        spawnTimer -= Time.deltaTime;
        int count = 8 + wave * 3;
        if (zombiesSpawned < count && spawnTimer <= 0f)
        {
            SpawnZombie(Random.Range(-1, 2));
            zombiesSpawned++;
            spawnTimer = Mathf.Max(0.42f, 1.35f - wave * 0.08f);
            if (zombiesSpawned % 4 == 0) SpawnSupplyBox(Random.Range(-1, 2), zombiesSpawned % 8 == 0);
            if (zombiesSpawned % 5 == 0) SpawnObstacle(Random.Range(-1, 2));
        }
        if (zombiesDefeated >= count && targets.Find(t => !t.boss && !t.box) == null)
        {
            wavePause += Time.deltaTime;
            if (wavePause > 1.5f) { wavePause = 0f; BeginBoss(); }
        }
    }

    private void SpawnZombie(int lane)
    {
        GameObject z = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        z.name = "Zombie";
        z.transform.position = new Vector3(lane * LaneWidth, 0.85f, 25f);
        z.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);
        z.GetComponent<Renderer>().material = zombieMat;
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Zombie head";
        head.transform.SetParent(z.transform, false);
        head.transform.localPosition = new Vector3(0f, 0.92f, 0f);
        head.transform.localScale = new Vector3(0.58f, 0.58f, 0.58f);
        head.GetComponent<Renderer>().material = zombieMat;
        targets.Add(new Target { go = z, hp = 3 + wave, lane = lane, speed = 2.6f + wave * 0.12f });
    }

    private void SpawnSupplyBox(int lane, bool doubleBonus)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = doubleBonus ? "Blue 2x soldier crate" : "Blue +1 soldier crate";
        b.transform.position = new Vector3(lane * LaneWidth, 0.7f, 25f);
        b.transform.localScale = new Vector3(1.05f, 1.05f, 1.05f);
        b.GetComponent<Renderer>().material = boxMat;
        targets.Add(new Target { go = b, hp = 5, lane = lane, speed = 2.8f, box = true, multiplier = doubleBonus });
    }

    private void SpawnObstacle(int lane)
    {
        GameObject o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name = "Road obstacle";
        o.transform.position = new Vector3(lane * LaneWidth, 0.65f, 27f);
        o.transform.localScale = new Vector3(1.8f, 1.3f, 1.1f);
        o.GetComponent<Renderer>().material = obstacleMat;
        GameObject stripe = MakeCube("Obstacle warning stripe",
            new Vector3(lane * LaneWidth, 1.08f, 27f - 0.58f),
            new Vector3(1.55f, 0.16f, 0.08f), windowMat);
        stripe.transform.SetParent(o.transform, true);
        targets.Add(new Target { go = o, hp = 999999, lane = lane, speed = 3.1f, obstacle = true });
    }

    private void BeginBoss()
    {
        phase = Phase.Boss;
        bossMaxHp = wave * 1000;
        bossHp = bossMaxHp;
        bossLane = 1;
        bossAttackTimer = 2f;
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        b.name = "Giant boss";
        b.transform.position = new Vector3(0f, 1.8f, 25f);
        b.transform.localScale = new Vector3(3.2f, 2.2f, 2.7f);
        b.GetComponent<Renderer>().material = bossMat;
        targets.Add(new Target { go = b, hp = bossHp, lane = 0, speed = 1.35f, boss = true });
        status = "DEV YARATIK";
    }

    private void UpdateBoss()
    {
        bossAttackTimer -= Time.deltaTime;
        Target boss = targets.Find(t => t.boss);
        if (boss == null) return;
        if (bossAttackTimer <= 0f)
        {
            bossAttackLane = Random.Range(-1, 2);
            bossAttackTimer = 2.3f;
            status = "SALDIRI! ŞERİT DEĞİŞTİR";
        }
        boss.go.transform.position = Vector3.MoveTowards(boss.go.transform.position,
            new Vector3(bossAttackLane * LaneWidth, 1.8f, 1.5f), Time.deltaTime * 5.5f);
        for (int i = 0; i < soldiers.Count; i++)
        {
            if (soldiers[i] == null) continue;
            Vector3 p = soldiers[i].transform.position;
            float offset = (i % 2 == 0) ? 0f : 0.28f;
            p.x = Mathf.Lerp(p.x, bossLane * LaneWidth + offset, Time.deltaTime * 8f);
            soldiers[i].transform.position = p;
        }
        if (boss.go.transform.position.z <= 1.7f)
        {
            if (bossLane == Mathf.RoundToInt(bossAttackLane))
                LoseSoldier();
            boss.go.transform.position = new Vector3(0f, 1.8f, 25f);
        }
    }

    private void HandleInput()
    {
        if (phase != Phase.Boss) return;
        if (Input.GetMouseButtonDown(0)) { dragging = true; dragStart = Input.mousePosition; }
        if (Input.GetMouseButton(0) && dragging)
        {
            float dx = Input.mousePosition.x - dragStart.x;
            if (Mathf.Abs(dx) > 35f)
            {
                bossLane = Mathf.Clamp(bossLane + (dx > 0 ? 1 : -1), -1, 1);
                dragStart = Input.mousePosition;
            }
        }
        if (Input.GetMouseButtonUp(0)) dragging = false;
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Moved)
                bossLane = Mathf.Clamp(bossLane + (t.deltaPosition.x > 0 ? 1 : -1), -1, 1);
        }
    }

    private void UpdateTargets()
    {
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            Target t = targets[i];
            if (t.go == null) { targets.RemoveAt(i); continue; }
            if (t.boss) continue;
            t.go.transform.position += Vector3.back * t.speed * Time.deltaTime;
            if (t.go.transform.position.z <= 1.1f)
            {
                if (t.obstacle) LoseSoldier();
                else if (!t.box && t.hp < 999999) { LoseSoldier(); zombiesDefeated++; }
                Destroy(t.go); targets.RemoveAt(i);
            }
        }
    }

    private void FireAtTarget()
    {
        Target target = null;
        float best = 999f;
        foreach (Target t in targets)
        {
            if (t.go == null || t.hp >= 999999) continue;
            float d = t.go.transform.position.z;
            if (d > 0f && d < best) { best = d; target = t; }
        }
        if (target == null) return;
        GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bullet.name = "Player bullet";
        bullet.transform.position = new Vector3(target.go.transform.position.x, 1.1f, -0.1f);
        bullet.transform.localScale = Vector3.one * 0.18f;
        bullet.GetComponent<Renderer>().material = bulletMat;
        bullets.Add(bullet);
        bullet.SendMessage("SetTarget", target.go, SendMessageOptions.DontRequireReceiver);
        // Resolve hits in a deterministic short travel time.
        StartCoroutine(HitAfterDelay(target, bullet, 0.28f));
    }

    private System.Collections.IEnumerator HitAfterDelay(Target target, GameObject bullet, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (bullet != null) { bullets.Remove(bullet); Destroy(bullet); }
        if (target == null || target.go == null || !targets.Contains(target)) yield break;
        target.hp--;
        if (target.boss) bossHp = target.hp;
        if (target.hp <= 0)
        {
            if (target.box) soldierCount = target.multiplier ? Mathf.Max(2, soldierCount * 2) : soldierCount + 1;
            else if (target.boss) { wave++; status = "YARATIK YENİLDİ"; }
            else zombiesDefeated++;
            targets.Remove(target);
            Destroy(target.go);
            if (target.box) RefreshSoldiers();
            if (target.boss) { phase = Phase.Horde; BeginWave(); }
        }
    }

    private void UpdateBullets() { }

    private void LoseSoldier()
    {
        if (soldierCount <= 0) return;
        soldierCount--;
        RefreshSoldiers();
        if (soldierCount <= 0) { phase = Phase.GameOver; status = "TAKIM YENİLDİ"; }
    }

    private void OnGUI()
    {
        // This project currently draws its HUD with IMGUI (OnGUI), not a Canvas.
        // Use a width-based scale and safe margins so portrait phone screens do not overlap.
        float scale = Mathf.Clamp(Screen.width / 420f, 0.78f, 1.35f);
        float margin = 12f * scale;
        float top = 10f * scale;
        float contentWidth = Screen.width - margin * 2f;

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
            "TAKIM: " + soldierCount + "    BÖLÜM: " + wave + "    ETKİSİZ: " + zombiesDefeated, infoStyle);

        if (phase == Phase.Boss)
        {
            GUI.Label(new Rect(margin, top + 78f * scale, contentWidth, 42f * scale),
                "DEV YARATIK CANI: " + bossHp + " / " + bossMaxHp, infoStyle);
            float controlWidth = Mathf.Min(132f * scale, (contentWidth - 18f * scale) * 0.5f);
            float controlY = Screen.height - 68f * scale;
            if (GUI.Button(new Rect(margin, controlY, controlWidth, 52f * scale), "SOL"))
                bossLane = Mathf.Max(-1, bossLane - 1);
            if (GUI.Button(new Rect(Screen.width - margin - controlWidth, controlY,
                    controlWidth, 52f * scale), "SAĞ"))
                bossLane = Mathf.Min(1, bossLane + 1);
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