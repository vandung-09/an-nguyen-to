using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static BuildKit;

public static class Level2Builder
{
    public const string ScenePath = "Assets/Scenes/Level2.unity";
    const string Template = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

    struct Room
    {
        public string id, title;
        public RectInt r;
        public RectInt zone;
        public bool cave;
        public Room(string id, string title, int x, int y, int w, int h, bool cave = true, int viewBelow = 0)
        {
            this.id = id; this.title = title; r = new RectInt(x, y, w, h); this.cave = cave;
            zone = new RectInt(x, y - viewBelow, w, h + viewBelow);
        }
    }

    static readonly Room[] Rooms =
    {
        new Room("A", "Miệng hang", 0, 30, 40, 16),
        new Room("SA", "Hốc rễ bí mật", 40, 35, 14, 8),
        new Room("A2", "Giếng rễ", 16, 4, 20, 26),
        new Room("A3", "Hành lang đá lăn", 36, 4, 46, 14, viewBelow: 2),
        new Room("AC", "Hầm rễ", 62, -10, 22, 12),
        new Room("J", "Ngã ba", 82, 0, 30, 15),
        new Room("K0", "Bậc rễ", 98, -32, 10, 32),
        new Room("K1", "Hầm Đá", 56, -32, 42, 14),
        new Room("K2", "Phòng pha lê", 18, -36, 38, 24, viewBelow: 3),
        new Room("KS", "Hốc đá bí mật", 2, -24, 16, 10),
        new Room("K3", "Lòng đất", 24, -60, 44, 22, viewBelow: 4),
        new Room("B1", "Đường rễ", 112, 0, 50, 18, viewBelow: 3),
        new Room("B2", "Khe sâu", 162, -36, 22, 40),
        new Room("HB", "Hốc rễ treo", 184, -14, 16, 10),
        new Room("B3", "Phòng nghỉ", 184, -36, 14, 10),
        new Room("BA", "Đấu trường Đất", 198, -40, 36, 16),
        new Room("BX", "Điện rễ", 234, -48, 44, 22),
    };

    static readonly string[] SecretRooms = { "SA", "AC", "KS", "HB" };

    public static IEnumerable<(string id, RectInt rect)> RoomRects() => Rooms.Select(r => (r.id, r.zone));

    static readonly Color SkyColor = new Color(0.16f, 0.11f, 0.1f);
    static readonly Color TerrainTint = new Color(0.8f, 0.7f, 0.62f);

    public static bool Decorations = false;
    static readonly List<Rect> reserved = new List<Rect>();
    static void Reserve(float x0, float y0, float x1, float y1) => reserved.Add(Rect.MinMaxRect(x0 - 1f, y0 - 1f, x1 + 1f, y1 + 1f));

    static PrefabSet P;
    static Transform levelRoot;
    static readonly Dictionary<string, Transform> roomRoots = new Dictionary<string, Transform>();
    static System.Random rng;

    [MenuItem("Tools/Game/4. Dựng Màn 2 (Hang Rễ)", priority = 4)]
    public static void Build()
    {
        if (ProjectSetup.TileAt(13) == null || GameFont == null) ProjectSetup.Prepare();
        FxForge.EnsureAll();
        rng = new System.Random(11);
        roomRoots.Clear();
        reserved.Clear();
        secretCells.Clear();
        bgIndex = 0;

        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        EnsureFolder("Assets/Scenes");
        if (!AssetDatabase.CopyAsset(Template, ScenePath))
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single), ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        P = PrefabFactory.LoadExistingPlusLevel2();

        levelRoot = new GameObject("--- Level 2: Hang Rễ ---").transform;
        foreach (var room in Rooms)
        {
            var g = Go("Room_" + room.id + " " + room.title, levelRoot, Vector2.zero);
            roomRoots[room.id] = g.transform;
            var zone = Child("CameraZone", g.transform, room.zone.center);
            Box(zone, room.zone.size, Vector2.zero, true);
            var cz = zone.AddComponent<CameraZone>();
            cz.music = room.id == "B3" || room.id == "BA" || room.id == "J" ? "bgm_rest" : "";
            cz.roomId = room.id;
            cz.roomName = room.title;
            cz.cave = room.cave;
            cz.secret = SecretRooms.Contains(room.id);
            RoomBackground(room);
        }

        var cam = SetupCamera();
        BuildTerrain();
        OpenSecretPassages();
        RoomA(); RoomSA(); RoomA2(); RoomA3(); RoomAC(); RoomJ(); RoomK0(); RoomK1(); RoomK2(); RoomKS(); RoomK3();
        RoomB1(); RoomB2(); RoomHB(); RoomB3(); RoomBA(); RoomBX();

        ValidatePlacements();
        if (Decorations) Decorate();
        CaveLighting();

        var player = Place(P.player, null, new Vector2(4f, 31f), "Player");
        var pcComp = player.GetComponent<PlayerController>();
        pcComp.killY = -80f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(pcComp);
        cam.GetComponent<CameraFollow>().target = player.transform;

        var hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Canvas HUD.prefab"));
        hud.name = "Canvas HUD";
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var info = new GameObject("LevelInfo").AddComponent<LevelInfo>();
        info.levelIndex = 1;
        info.label = "MÀN 2";
        info.levelName = "HANG RỄ";
        info.displayName = "Màn 2 · Hang Rễ";
        info.completeTitle = "Rễ đá đã thức tỉnh";
        info.nextNote = "Hẹn gặp lại ở Màn 3 · Vách Gió";
        var music = new GameObject("Music").AddComponent<MusicPlayer>();
        Level1Patch.PatchExitDoor();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level2] Đã dựng xong " + ScenePath + ": " + Rooms.Length + " phòng, "
            + Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length + " quái, "
            + Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).Count(l => l.openWithE) + " rương, "
            + Object.FindObjectsByType<BoulderTrap>(FindObjectsSortMode.None).Length + " đá lăn, "
            + Object.FindObjectsByType<ArrowTrap>(FindObjectsSortMode.None).Length + " tấm bắn tên, "
            + Object.FindObjectsByType<TrapSpikes>(FindObjectsSortMode.None).Length + " rễ gai/gai, "
            + Object.FindObjectsByType<QuickSand>(FindObjectsSortMode.None).Length + " cát lún, "
            + Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).Length + " bục di động, "
            + Object.FindObjectsByType<CrumbleBlock>(FindObjectsSortMode.None).Length + " ô sàn nứt, "
            + Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Count(p => p.kind == PickupKind.Coin) + " xu.");
    }

    public static void ShootFromCommandLine()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var args = System.Environment.GetCommandLineArgs();
        int ai = System.Array.IndexOf(args, "-shotDir");
        string dir = ai >= 0 ? args[ai + 1] : Path.GetFullPath("Library/LevelShots2");
        Directory.CreateDirectory(dir);
        var cam = new GameObject("ShotCam").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyColor;
        var render = typeof(LevelSnapshot).GetMethod("Render", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        foreach (var room in Rooms)
            render.Invoke(null, new object[] { cam, new Rect(room.zone.x, room.zone.y, room.zone.width, room.zone.height), 24, Path.Combine(dir, "room_" + room.id + ".png") });
        render.Invoke(null, new object[] { cam, new Rect(0f, -66f, 280f, 114f), 6, Path.Combine(dir, "overview.png") });
        var big = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/FX/Fire/VentFlame_02.png");
        foreach (var v in Object.FindObjectsByType<FireVent>(FindObjectsSortMode.None))
            v.transform.Find("Flame").GetComponent<SpriteRenderer>().sprite = big;
        var close = new (string n, Vector2 c)[] {
            ("secret_A", new Vector2(40f, 37.5f)), ("secret_K2", new Vector2(18f, -20f)), ("secret_B2", new Vector2(184f, -12f)),
            ("stal_A2", new Vector2(25f, 27f)), ("stal_SA", new Vector2(46f, 40f)), ("stal_KS", new Vector2(9.5f, -17f)),
            ("vent_B1", new Vector2(146f, 2f)), ("vent_BX", new Vector2(251f, -46f)) };
        foreach (var s in close)
            render.Invoke(null, new object[] { cam, new Rect(s.c.x - 6f, s.c.y - 3.5f, 12f, 7f), 48, Path.Combine(dir, "close_" + s.n + ".png") });
        Object.DestroyImmediate(cam.gameObject);
        EditorApplication.Exit(0);
    }

    public static void DumpSecretColliders()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Physics2D.SyncTransforms();
        int ground = 1 << LayerMask.NameToLayer("Ground");
        var sb = new System.Text.StringBuilder();
        foreach (var p in new[] { new Vector2(39.5f, 36.5f), new Vector2(40.5f, 37.5f), new Vector2(17.5f, -20.5f), new Vector2(183.5f, -12.5f) })
        {
            var hits = Physics2D.OverlapPointAll(p, ground);
            sb.AppendLine(p + " ground hits: " + string.Join(", ", hits.Select(h => h.name)));
        }
        var lift = GameObject.Find("Lift");
        sb.AppendLine("Lift " + (lift != null ? lift.transform.position.ToString() : "null"));
        Debug.Log("[L2DUMP]\n" + sb);
        EditorApplication.Exit(0);
    }

    public static void BuildFromCommandLine()
    {
        ProjectSetup.Prepare();
        Build();
        AudioAssigner.Assign(ScenePath);
    }

    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        int after = list.FindIndex(s => s.path.EndsWith("/Level1.unity"));
        list.Insert(after >= 0 ? after + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    static int bgIndex;

    static void RoomBackground(Room room)
    {
        var back = One("Backgrounds/V4/Earth_Background.png");
        var rect = room.zone;
        float s = Mathf.Max(rect.width / back.bounds.size.x, rect.height / back.bounds.size.y) * 1.02f;
        int order = -200 + bgIndex * 2;
        bgIndex++;
        var g = Go("Background", R(room.id), rect.center);
        g.transform.localScale = Vector3.one * s;
        var sr = Sr(g, back, "Background", order);
        float depth = Mathf.InverseLerp(40f, -60f, rect.center.y);
        sr.color = Color.Lerp(new Color(0.72f, 0.62f, 0.6f), new Color(0.42f, 0.34f, 0.36f), depth);
        sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        var m = Go("BackgroundMask", R(room.id), rect.center);
        var mask = m.AddComponent<SpriteMask>();
        mask.sprite = One("Props/Pixel.png");
        m.transform.localScale = new Vector3(rect.width / mask.sprite.bounds.size.x, rect.height / mask.sprite.bounds.size.y, 1f);
        mask.isCustomRangeActive = true;
        mask.frontSortingLayerID = SortingLayer.NameToID("Background");
        mask.backSortingLayerID = SortingLayer.NameToID("Background");
        mask.frontSortingOrder = order;
        mask.backSortingOrder = order - 1;
    }

    static void BuildBackdrop()
    {
        var root = new GameObject("--- Backdrop (parallax) ---").transform;
        var back = One("Backgrounds/V4/Earth_Background.png");
        var b = new GameObject("Back · Earth_Background");
        b.transform.SetParent(root, false);
        var bsr = Sr(b, back, "Background", -30);
        bsr.color = new Color(0.62f, 0.52f, 0.5f);
        b.transform.localScale = Vector3.one * (24f / back.bounds.size.x);
        var bl = b.AddComponent<BackdropLayer>();
        bl.drift = 0.04f;
        bl.anchorX = 140f;

        void Band(string name, string sprite, float drift, float offsetY, float height, Color tint, int order)
        {
            var s = One(sprite);
            var g = new GameObject(name);
            g.transform.SetParent(root, false);
            var sr = Sr(g, s, "Background", order);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            float scale = height / s.bounds.size.y;
            g.transform.localScale = Vector3.one * scale;
            sr.size = new Vector2(320f / scale, s.bounds.size.y);
            sr.color = tint;
            var l = g.AddComponent<BackdropLayer>();
            l.drift = drift;
            l.offsetY = offsetY;
            l.anchorX = 140f;
        }
        Band("Far · rễ cây", "Backgrounds/Parallax/Earth/Earth_Far.png", 0.25f, 0.5f, 13f, new Color(0.45f, 0.3f, 0.3f, 0.55f), -26);
        Band("Mid · vòm cổ", "Backgrounds/Parallax/Earth/Earth_Mid.png", 0.5f, -1.6f, 11f, new Color(0.55f, 0.45f, 0.45f, 0.8f), -22);
    }

    static void CaveLighting()
    {
        foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (l.lightType == Light2D.LightType.Global) { l.intensity = 0.82f; l.color = new Color(1f, 0.9f, 0.82f); }
        LightAllSortingLayers();
    }

    static Light2D PointLight(Transform parent, Vector2 pos, Color color, float radius, float intensity)
    {
        var g = Go("Light", parent, pos);
        var l = g.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerRadius = radius * 0.2f;
        l.falloffIntensity = 0.7f;
        return l;
    }

    static void Brazier(string room, float x, float floor)
    {
        if (!Decorations) return;
        var s = One("Props/Decor/Earth/Brazier.png");
        var g = Go("Brazier", R(room), new Vector2(x, floor - s.bounds.min.y));
        Sr(g, s, "Props", -6);
        PointLight(g.transform, new Vector2(x, floor + 2.2f), new Color(1f, 0.62f, 0.3f), 6f, 1.1f);
    }

    static void Decorate()
    {
        var parent = new GameObject("--- Decor (nền) ---").transform;
        string[] floorProps = { "RockPile", "Rubble", "MushroomProp", "GrassOrAsh", "Foliage", "Rubble", "GrassOrAsh" };
        string[] rareProps = { "RuneStone", "BrokenColumn", "RootCurved" };
        string[] ceilProps = { "RootLong", "HangingVine", "HangingVine" };
        var tint = new Color(0.62f, 0.55f, 0.52f);
        foreach (var room in Rooms)
        {
            if (room.id == "BA") continue;
            int x0 = room.r.xMin + 1, x1 = room.r.xMax - 2, y0 = room.r.yMin + 1, y1 = room.r.yMax - 2;
            float nextFloor = x0 + 1f, nextCeil = x0 + 2f;
            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    if (!map.Air(x, y) || !map.Solid(x, y - 1) || !map.Air(x + 1, y) || !map.Solid(x + 1, y - 1)) continue;
                    if (x < nextFloor || IsReserved(x + 0.5f, y)) break;
                    if (rng.NextDouble() < 0.45)
                    {
                        bool rare = rng.NextDouble() < 0.12;
                        string name = rare ? rareProps[rng.Next(rareProps.Length)] : floorProps[rng.Next(floorProps.Length)];
                        var s = One("Props/Decor/Earth/" + name + ".png");
                        var g = Go(name, parent, new Vector2(x + 1f, y - s.bounds.min.y * 0.8f));
                        g.transform.localScale = new Vector3(rng.NextDouble() < 0.5 ? -0.8f : 0.8f, 0.8f, 1f);
                        Sr(g, s, "Background", -3).color = tint;
                        nextFloor = x + 3f + (float)rng.NextDouble() * 4f;
                    }
                    else nextFloor = x + 2f;
                    break;
                }
                for (int y = y1; y >= y0; y--)
                {
                    if (!map.Air(x, y) || !map.Solid(x, y + 1)) continue;
                    if (x < nextCeil || IsReserved(x + 0.5f, y)) break;
                    if (rng.NextDouble() < 0.35 && y - y0 > 5)
                    {
                        string name = ceilProps[rng.Next(ceilProps.Length)];
                        var s = One("Props/Decor/Earth/" + name + ".png");
                        var g = Go(name, parent, new Vector2(x + 0.5f, y + 1f - s.bounds.max.y * 0.75f));
                        g.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                        Sr(g, s, "Background", -4).color = tint;
                        nextCeil = x + 4f + (float)rng.NextDouble() * 5f;
                    }
                    else nextCeil = x + 2f;
                    break;
                }
            }
            if (room.id != "K2" && room.r.width >= 20)
                for (int k = 0; k < 2; k++)
                {
                    int x = rng.Next(x0 + 2, x1 - 2);
                    for (int y = y0; y <= y1; y++)
                    {
                        if (!map.Air(x, y) || !map.Solid(x, y - 1) || IsReserved(x + 0.5f, y)) continue;
                        var s = One("Props/Decor/Earth/SmallCrystal.png");
                        var g = Go("GlowCrystal", parent, new Vector2(x + 0.5f, y - s.bounds.min.y * 0.6f));
                        g.transform.localScale = Vector3.one * 0.6f;
                        Sr(g, s, "Background", -2).color = new Color(1f, 0.85f, 0.6f);
                        PointLight(g.transform, new Vector2(x + 0.5f, y + 0.6f), new Color(1f, 0.75f, 0.4f), 3.2f, 0.6f);
                        break;
                    }
                }
        }
    }

    static bool IsReserved(float x, float y)
    {
        foreach (var r in reserved) if (r.Contains(new Vector2(x, y))) return true;
        return false;
    }

    static readonly List<RectInt> secretCells = new List<RectInt>();
    static void SecretCells(int x0, int y0, int x1, int y1) => secretCells.Add(new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1));

    static readonly Dictionary<Vector2Int, int> secretTileIndex = new Dictionary<Vector2Int, int>();

    static void OpenSecretPassages()
    {
        secretTileIndex.Clear();
        foreach (var rc in secretCells)
            for (int x = rc.xMin; x < rc.xMax; x++)
                for (int y = rc.yMin; y < rc.yMax; y++)
                    secretTileIndex[new Vector2Int(x, y)] = AutoTile(x, y, true);
        foreach (var rc in secretCells) map.Carve(rc.xMin, rc.yMin, rc.xMax - 1, rc.yMax - 1);
    }

    static void ValidatePlacements()
    {
        var bad = new List<string>();
        foreach (var p in Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (map.Solid(Mathf.FloorToInt(p.transform.position.x), Mathf.FloorToInt(p.transform.position.y))) bad.Add(p.name + " " + p.transform.position);
        foreach (var c in Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (map.Solid(Mathf.FloorToInt(c.transform.position.x), Mathf.FloorToInt(c.transform.position.y + 0.1f))) bad.Add(c.name + " " + c.transform.position);
        foreach (var e in Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (map.Solid(Mathf.FloorToInt(e.transform.position.x), Mathf.FloorToInt(e.transform.position.y + 0.2f))) bad.Add(e.name + " " + e.transform.position);
        Debug.Log(bad.Count == 0 ? "[Level2] Kiểm tra đặt đồ: không có gì lọt vào đất" : "[Level2] CẢNH BÁO đồ lọt vào đất: " + string.Join(" | ", bad));
    }

    static bool IsSecretCell(int x, int y)
    {
        foreach (var rc in secretCells) if (rc.Contains(new Vector2Int(x, y))) return true;
        return false;
    }

    static void L2Carves()
    {
        map.Carve(8, 28, 11, 30);
        map.Carve(22, 29, 24, 30);
        map.Fill(34, 31, 38, 35);
        SecretCells(39, 36, 40, 38);
        map.Carve(35, 5, 36, 7);
        map.Carve(50, 3, 51, 4);
        map.Carve(62, 3, 63, 4);
        map.Carve(70, 1, 73, 4);
        map.Carve(77, 1, 79, 4);
        map.Carve(81, 5, 82, 7);
        map.Fill(83, 1, 86, 4);
        map.Fill(87, 1, 88, 2);
        map.Carve(101, -1, 103, 0);
        map.Carve(111, 1, 112, 3);
        map.Carve(97, -31, 98, -29);
        map.Carve(55, -31, 56, -26);
        map.Fill(50, -34, 54, -32);
        map.Carve(36, -38, 40, -36);
        map.Fill(19, -22, 27, -22);
        map.Fill(19, -30, 25, -30);
        map.Carve(30, -39, 32, -36);
        SecretCells(17, -21, 18, -19);
        map.Carve(40, -63, 54, -60);
        map.Fill(57, -53, 61, -40);
        map.Carve(126, -2, 136, 0);
        map.Carve(161, 1, 162, 3);
        SecretCells(183, -13, 184, -11);
        map.Carve(183, -35, 184, -33);
        map.Carve(197, -35, 198, -33);
        map.Fill(199, -39, 201, -36);
        map.Carve(233, -39, 234, -37);
        map.Fill(235, -47, 238, -40);
        map.Fill(266, -34, 276, -34);
    }


    static Camera SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = g.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.625f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyColor;
        cam.transform.position = new Vector3(10f, 5.625f, -10f);
        if (cam.GetComponent<CameraFollow>() == null) cam.gameObject.AddComponent<CameraFollow>();
        LightAllSortingLayers();
        return cam;
    }

    static void LightAllSortingLayers()
    {
        var lights = Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        if (lights.Length == 0)
        {
            var l = new GameObject("Global Light 2D").AddComponent<Light2D>();
            var so0 = new SerializedObject(l);
            so0.FindProperty("m_LightType").intValue = (int)Light2D.LightType.Global;
            so0.ApplyModifiedPropertiesWithoutUndo();
            lights = new[] { l };
        }
        var layers = SortingLayer.layers;
        foreach (var light in lights)
        {
            var so = new SerializedObject(light);
            var arr = so.FindProperty("m_ApplyToSortingLayers");
            arr.arraySize = layers.Length;
            for (int i = 0; i < layers.Length; i++) arr.GetArrayElementAtIndex(i).intValue = layers[i].id;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(light);
        }
    }


    class Map
    {
        public const int MinX = -16, MinY = -70, MaxX = 290, MaxY = 64;
        readonly bool[,] solid = new bool[MaxX - MinX + 1, MaxY - MinY + 1];

        public Map()
        {
            for (int x = MinX; x <= MaxX; x++)
                for (int y = MinY; y <= MaxY; y++)
                    solid[x - MinX, y - MinY] = true;
        }

        public bool Solid(int x, int y)
        {
            if (x < MinX || x > MaxX || y < MinY || y > MaxY) return true;
            return solid[x - MinX, y - MinY];
        }

        public bool Air(int x, int y) => !Solid(x, y);

        public void Set(int x0, int y0, int x1, int y1, bool value)
        {
            for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                    if (x >= MinX && x <= MaxX && y >= MinY && y <= MaxY) solid[x - MinX, y - MinY] = value;
        }

        public void Carve(int x0, int y0, int x1, int y1) => Set(x0, y0, x1, y1, false);
        public void Fill(int x0, int y0, int x1, int y1) => Set(x0, y0, x1, y1, true);

        public bool NearAir(int x, int y, int r)
        {
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                    if (Air(x + dx, y + dy)) return true;
            return false;
        }
    }

    static Map map;

    static void BuildTerrain()
    {
        map = new Map();
        foreach (var room in Rooms)
            map.Carve(room.r.xMin + 1, room.r.yMin + 1, room.r.xMax - 2, room.r.yMax - 2);
        L2Carves();
        var grid = new GameObject("Grid").AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);
        var terrain = MakeTilemap(grid.transform, "Terrain", "Terrain", 0);
        terrain.gameObject.layer = Layer("Ground");
        terrain.color = TerrainTint;

        var positions = new List<Vector3Int>();
        var tiles = new List<TileBase>();
        for (int x = Map.MinX; x <= Map.MaxX; x++)
            for (int y = Map.MinY; y <= Map.MaxY; y++)
            {
                if (!map.Solid(x, y)) continue;
                if (!map.NearAir(x, y, 3) && !InsideAnyRoom(x, y)) continue;
                if (IsSecretCell(x, y)) continue;
                positions.Add(new Vector3Int(x, y, 0));
                tiles.Add(ProjectSetup.TileAt(AutoTile(x, y, IsCave(x, y))));
            }
        terrain.SetTiles(positions.ToArray(), tiles.ToArray());

        var rb = terrain.gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var tc = terrain.gameObject.AddComponent<TilemapCollider2D>();
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        var comp = terrain.gameObject.AddComponent<CompositeCollider2D>();
        comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
        comp.sharedMaterial = NoFriction;
    }

    static bool IsCave(int x, int y)
    {
        foreach (var room in Rooms)
            if (room.cave && room.r.Contains(new Vector2Int(x, y))) return true;
        return true;
    }

    static bool InsideAnyRoom(int x, int y)
    {
        foreach (var room in Rooms)
            if (room.zone.Contains(new Vector2Int(x, y))) return true;
        return false;
    }

    static Tilemap MakeTilemap(Transform grid, string name, string sortingLayer, int order)
    {
        var g = new GameObject(name);
        g.transform.SetParent(grid, false);
        var tm = g.AddComponent<Tilemap>();
        var tr = g.AddComponent<TilemapRenderer>();
        tr.sortingLayerName = sortingLayer;
        tr.sortingOrder = order;
        return tm;
    }

    static int AutoTile(int x, int y, bool cave)
    {
        bool u = map.Air(x, y + 1), d = map.Air(x, y - 1), l = map.Air(x - 1, y), r = map.Air(x + 1, y);
        int TL, T, TR, L, C, R, BL, B, BR, PL, PM, PR;
        if (cave) { TL = 36; T = 37; TR = 38; L = 48; C = 49; R = 50; BL = 60; B = 61; BR = 62; PL = 36; PM = 37; PR = 38; }
        else { TL = 0; T = 1; TR = 2; L = 12; C = 13; R = 14; BL = 24; B = 25; BR = 26; PL = 42; PM = 43; PR = 44; }
        if (u && d) return l ? PL : r ? PR : PM;
        if (u) return l ? TL : r ? TR : T;
        if (d) return l ? BL : r ? BR : B;
        if (l) return L;
        if (r) return R;
        return C;
    }


    static Transform R(string id) => roomRoots[id];

    static void Coins(string room, params float[] xy)
    {
        for (int i = 0; i + 1 < xy.Length; i += 2) Place(P.coin, R(room), new Vector2(xy[i], xy[i + 1]), "Coin");
    }

    static GameObject Enemy(GameObject prefab, string room, float x, float floor, float patrolRange)
    {
        var g = Place(prefab, R(room), new Vector2(x, floor), prefab.name);
        var e = g.GetComponent<EnemyBase>();
        e.patrolRange = patrolRange;
        PrefabUtility.RecordPrefabInstancePropertyModifications(e);
        return g;
    }

    static void Hint(string room, float x, float floor, float w, string text)
    {
        var g = Go("Hint", R(room), new Vector2(x, floor + 1.5f));
        Box(g, new Vector2(w, 3f), Vector2.zero, true);
        g.AddComponent<HintZone>().text = text;
    }

    static GameObject Chest(string room, float x, float floor, params GameObject[] drops)
    {
        var c = Place(P.chest, R(room), new Vector2(x, floor + 0.32f), "Chest");
        if (drops.Length > 0) SetDrops(c, drops);
        c.AddComponent<MapMarker>().kind = MapMarker.Kind.Chest;
        return c;
    }

    static GameObject Vase(string room, float x, float floor, params GameObject[] drops)
    {
        var v = Place(P.vase, R(room), new Vector2(x, floor + 0.5f), "Vase");
        if (drops.Length > 0) SetDrops(v, drops);
        return v;
    }

    static void SetDrops(GameObject container, params GameObject[] drops)
    {
        var lc = container.GetComponent<LootContainer>();
        lc.drops = drops;
        PrefabUtility.RecordPrefabInstancePropertyModifications(lc);
    }

    static GameObject[] CoinsX(int n) => Enumerable.Repeat(P.coin, n).ToArray();

    static readonly Color ClearWater = new Color(0.25f, 0.55f, 0.85f, 0.55f);
    static readonly Color ClearSurface = new Color(0.7f, 0.9f, 1f, 0.75f);
    static readonly Color ToxicWater = new Color(0.35f, 0.75f, 0.2f, 0.72f);
    static readonly Color ToxicSurface = new Color(0.75f, 1f, 0.4f, 0.85f);

    static void Water(string room, float x0, float x1, float yBottom, float yTop, bool toxic = false)
    {
        var g = Go(toxic ? "ToxicWater" : "Water", R(room), new Vector2((x0 + x1) * 0.5f, (yBottom + yTop) * 0.5f));
        var sr = Sr(g, One("Props/Pixel.png"), "Foreground", -2);
        sr.color = toxic ? ToxicWater : ClearWater;
        g.transform.localScale = new Vector3((x1 - x0) / 0.25f, (yTop - yBottom) / 0.25f, 1f);
        var top = Go("WaterSurface", g.transform.parent, new Vector2((x0 + x1) * 0.5f, yTop - 0.05f));
        var s2 = Sr(top, One("Props/Pixel.png"), "Foreground", -1);
        s2.color = toxic ? ToxicSurface : ClearSurface;
        top.transform.localScale = new Vector3((x1 - x0) / 0.25f, 0.4f, 1f);
        Bubbles(g.transform.parent, new Vector2((x0 + x1) * 0.5f, yBottom + 0.3f), x1 - x0 - 0.6f, yTop - 0.1f,
            toxic ? new Color(0.75f, 1f, 0.35f, 0.95f) : new Color(0.85f, 0.97f, 1f, 0.8f),
            toxic ? (x1 - x0) * 0.9f : (x1 - x0) * 0.12f, toxic ? "ToxicBubbles" : "Bubbles");
    }

    static BubbleEmitter Bubbles(Transform parent, Vector2 pos, float width, float surface, Color color, float rate, string name)
    {
        var g = Go(name, parent, pos);
        var be = g.AddComponent<BubbleEmitter>();
        be.frames = Seq("FX/Water/Bubble_", 4);
        be.width = width;
        be.surfaceY = surface;
        be.color = color;
        be.rate = rate;
        be.riseSpeed = 1.3f;
        be.lifetime = 3f;
        be.sortingLayer = "Foreground";
        be.sortingOrder = 0;
        return be;
    }

    static void SwimWater(string room, float x0, float x1, float yBottom, float yTop, bool deep)
    {
        Water(room, x0, x1, yBottom, yTop);
        var g = Go(deep ? "WaterVolume (bơi)" : "WaterVolume (lội)", R(room), new Vector2((x0 + x1) * 0.5f, (yBottom + yTop) * 0.5f));
        Box(g, new Vector2(x1 - x0, yTop - yBottom), Vector2.zero, true);
        var w = g.AddComponent<WaterVolume>();
        w.deep = deep;
        w.splashPrefab = P.splash;
    }

    static void PoisonWater(string room, float x0, float x1, float yBottom, float yTop, bool lethal = false)
    {
        Water(room, x0, x1, yBottom, yTop, true);
        var kz = KillBox(room, new Vector2((x0 + x1) * 0.5f, (yBottom + yTop) * 0.5f - 0.2f), new Vector2(x1 - x0, Mathf.Max(0.3f, yTop - yBottom - 0.4f)), lethal ? "LethalPoison" : "PoisonKillZone");
        kz.lethal = lethal;
    }

    static void CrusherTrap(string room, float x, float ceiling, float floor, float delay)
    {
        var g = Go("Crusher", R(room), new Vector2(x, ceiling));
        var chain = Child("Chain", g.transform, Vector2.zero);
        var csr = Sr(chain, One("Props/Pixel.png"), "Props", -1);
        csr.color = new Color(0.25f, 0.22f, 0.25f);
        var block = Child("Block", g.transform, new Vector2(0f, -1.7f));
        Sr(block, One("Props/Mech/Common_Mechanisms/CrusherBlock.png"), "Props", 6);
        var hit = Box(block, new Vector2(2.6f, 2.6f), new Vector2(0f, -0.1f), true);
        var c = g.AddComponent<Crusher>();
        c.block = block.transform;
        c.chain = csr;
        c.hitBox = hit;
        c.playerMask = Mask("Player");
        c.dropDistance = (ceiling - 1.7f) - (floor + 1.5f);
        c.startDelay = delay;
    }

    static void Cannon(string room, float x, float y, bool facingRight, float delay, float interval = 2.6f)
    {
        var g = Go("WaterCannon", R(room), new Vector2(x, y));
        g.transform.localScale = Vector3.one * 0.7f;
        var sr = Sr(g, One("Props/Mech/Common_Mechanisms/WaterValveOn.png"), "Props", 5);
        sr.flipX = !facingRight;
        var wc = g.AddComponent<WaterCannon>();
        wc.sr = sr;
        wc.boltPrefab = P.waterBolt.GetComponent<Projectile>();
        wc.direction = facingRight ? Vector2.right : Vector2.left;
        wc.muzzle = new Vector2(0.9f, -0.15f);
        wc.startDelay = delay;
        wc.interval = interval;
    }

    static void Stalactite(string room, float x, float ceiling)
    {
        var s = One("Props/Decor/Water/StalactiteLarge.png");
        float h = s.bounds.size.y * 0.7f;
        var g = Go("FallingStalactite", R(room), new Vector2(x, ceiling - h * 0.5f));
        g.transform.localScale = Vector3.one * 0.7f;
        var sr = Sr(g, s, "Props", 5);
        var hit = Box(g, new Vector2(1.6f, 2.6f), new Vector2(0f, -0.4f), true);
        var fs = g.AddComponent<FallingStalactite>();
        fs.sr = sr;
        fs.hitBox = hit;
        fs.playerMask = Mask("Player");
        fs.groundMask = Mask("Ground");
        fs.breakFx = P.explosion;
    }

    static void GeyserJet(string room, float x, float floor, float height, float delay)
    {
        var g = Go("Geyser", R(room), new Vector2(x, floor));
        var bas = Child("Base", g.transform, new Vector2(0f, 2f * 0.6f - 0.4f));
        bas.transform.localScale = Vector3.one * 0.6f;
        Sr(bas, null, "Effects", 3);
        var jet = Seq("FX/Water/WaterJet_", 4);
        var ba = Anim(bas, "idle",
            Clip("idle", Pick(jet, 0), 8f, true),
            Clip("warn", Pick(jet, 0), 8f, true),
            Clip("on", Pick(jet, 1, 2, 3), 10f, true));
        var column = Child("Column", g.transform, Vector2.zero);
        var frames = Frames("Props/waterfall_anim_strip_4.png");
        for (float y = 1.5f; y < height; y += 1.5f)
        {
            var seg = Child("Jet", column.transform, new Vector2(0f, y));
            Sr(seg, frames[0], "Effects", 2).color = new Color(0.6f, 0.95f, 1f, 0.85f);
            Anim(seg, "flow", Clip("flow", frames, 14f, true));
        }
        var zone = Box(g, new Vector2(1.6f, height), new Vector2(0f, height * 0.5f), true);
        var gy = g.AddComponent<Geyser>();
        gy.baseAnim = ba;
        gy.column = column;
        gy.zone = zone;
        gy.startDelay = delay;
        gy.bubbles = Bubbles(g.transform, new Vector2(x, floor + 0.2f), 0.9f, float.PositiveInfinity, new Color(0.85f, 0.97f, 1f, 0.9f), 1.5f, "GeyserBubbles");
        gy.bubbles.lifetime = 1.4f;
    }

    static void Urchin(string room, Vector2 at, Vector2 travel, float period, float phase)
    {
        var g = Go("SeaUrchin", R(room), at);
        Sr(g, null, "Props", 7);
        Anim(g, "pulse", Clip("pulse", Seq("FX/Water/Urchin_", 2), 3f, true));
        var cc = g.AddComponent<CircleCollider2D>();
        cc.radius = 0.42f;
        cc.isTrigger = true;
        Body(g, RigidbodyType2D.Kinematic, 0f);
        g.AddComponent<Hazard>().damage = 1;
        var su = g.AddComponent<SeaUrchin>();
        su.travel = travel;
        su.period = period;
        su.phase = phase;
    }

    static void CrackedWall(string room, Vector2 center, int w, int h, string text)
    {
        var wall = StoneBlock(R(room), center, w, h, "CrackedWall", "Terrain", 4, "Tiles/Earth/Earth_CrackedFloor.png");
        wall.layer = Layer("Interactable");
        Box(wall, new Vector2(w, h), Vector2.zero, false);
        var br = wall.AddComponent<Breakable>();
        br.anySource = true;
        br.hp = 3;
        br.revealText = text;
    }

    static GameObject Plank(Transform parent, int x0, int x1, float surface, bool oneWay, string name)
    {
        int w = x1 - x0 + 1;
        var g = Go(name, parent, new Vector2(x0 + w * 0.5f, surface));
        g.layer = Layer("Ground");
        var col = Box(g, new Vector2(w, 0.5f), new Vector2(0f, -0.25f), false);
        if (oneWay)
        {
            col.usedByEffector = true;
            var eff = g.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
        }
        for (int i = 0; i < w; i++)
        {
            string s = i == 0 ? "Props/wood_slab_left.png" : i == w - 1 ? "Props/wood_slab_right.png" : "Props/wood_slab_middle.png";
            var p = Child("Slab", g.transform, new Vector2(-w * 0.5f + 0.5f + i, -0.25f));
            Sr(p, One(s), "Terrain", 2);
        }
        return g;
    }

    static void Planks(string room, params int[] x0x1s)
    {
        for (int i = 0; i + 2 < x0x1s.Length; i += 3) Plank(R(room), x0x1s[i], x0x1s[i + 1], x0x1s[i + 2], true, "Ledge");
    }

    static GameObject StoneBlock(Transform parent, Vector2 center, int w, int h, string name, string sortingLayer = "Props", int order = 0, string sprite = "Props/stone.png")
    {
        var g = Go(name, parent, center);
        g.layer = Layer("Ground");
        for (int i = 0; i < w; i++)
            for (int j = 0; j < h; j++)
            {
                var s = Child("Stone", g.transform, new Vector2(-w * 0.5f + 0.5f + i, -h * 0.5f + 0.5f + j));
                Sr(s, One(sprite), sortingLayer, order);
            }
        return g;
    }

    static void Crumble(string room, int x0, int x1, int row)
    {
        for (int x = x0; x <= x1; x++)
        {
            var g = Go("CrumbleBlock", R(room), new Vector2(x + 0.5f, row + 0.5f));
            g.layer = Layer("Ground");
            var csr = Sr(g, One("Props/Mech/Expansion/Earth_Crumble.png"), "Terrain", 3);
            csr.drawMode = SpriteDrawMode.Sliced;
            csr.size = Vector2.one;
            Box(g, Vector2.one, Vector2.zero, false);
            var cb = g.AddComponent<CrumbleBlock>();
            cb.delay = 0.45f;
            cb.respawnTime = 2.5f;
        }
    }

    static SpriteAnimator SpikeTile(Transform parent, Vector2 local, bool alwaysUp)
    {
        var f = Frames("Props/trap_spikes_anim_strip_7.png");
        var t = Child("Spike", parent, local);
        Sr(t, f[1], "Props", 1).flipY = true;
        return Anim(t, alwaysUp ? "hold" : "rest",
            Clip("rest", Pick(f, 1), 1f, true),
            Clip("warn", Pick(f, 0, 1), 10f, true),
            Clip("up", Pick(f, 2, 3), 16f, false),
            Clip("hold", Pick(f, 3, 4), 6f, true),
            Clip("down", Pick(f, 5, 6, 1), 12f, false));
    }

    static void Spikes(string room, int x0, int x1, float floor, float delay)
    {
        int w = x1 - x0 + 1;
        var g = Go("TrapSpikes", R(room), new Vector2(x0 + w * 0.5f, floor));
        var zone = Box(g, new Vector2(w - 0.2f, 0.7f), new Vector2(0f, 0.35f), true);
        var tiles = new List<SpriteAnimator>();
        for (int i = 0; i < w; i++) tiles.Add(SpikeTile(g.transform, new Vector2(-w * 0.5f + 0.5f + i, 0.5f), false));
        var ts = g.AddComponent<TrapSpikes>();
        ts.tiles = tiles.ToArray();
        ts.zone = zone;
        ts.playerMask = Mask("Player");
        ts.startDelay = delay;
    }

    static void SpikePit(string room, int x0, int x1, float floor)
    {
        int w = x1 - x0 + 1;
        var g = Go("SpikePit", R(room), new Vector2(x0 + w * 0.5f, floor + 0.4f));
        Box(g, new Vector2(w - 0.2f, 0.8f), Vector2.zero, true);
        g.AddComponent<KillZone>();
        for (int i = 0; i < w; i++) SpikeTile(g.transform, new Vector2(-w * 0.5f + 0.5f + i, 0.1f), true);
    }

    static KillZone KillBox(string room, Vector2 center, Vector2 size, string name)
    {
        var g = Go(name, R(room), center);
        Box(g, size, Vector2.zero, true);
        return g.AddComponent<KillZone>();
    }

    static void Wood(Transform parent, Vector2 center, Vector2 size, Color color, int order)
    {
        var g = Go("Wood", parent, center);
        Sr(g, One("Props/Pixel.png"), "Props", order).color = color;
        g.transform.localScale = new Vector3(size.x / 0.25f, size.y / 0.25f, 1f);
    }

    static void Mace(string room, float pivotX, float pivotY, float phase, float postL, float postR, float floorL, float floorR, bool drawFrame = true)
    {
        var parent = R(room);
        if (drawFrame)
        {
            var wood = new Color(0.42f, 0.26f, 0.17f);
            var dark = new Color(0.24f, 0.14f, 0.1f);
            float beamY = pivotY + 0.3f;
            Wood(parent, new Vector2(postL, (floorL + beamY + 0.2f) * 0.5f), new Vector2(0.4f, beamY + 0.2f - floorL), wood, -4);
            Wood(parent, new Vector2(postR, (floorR + beamY + 0.2f) * 0.5f), new Vector2(0.4f, beamY + 0.2f - floorR), wood, -4);
            Wood(parent, new Vector2((postL + postR) * 0.5f, beamY), new Vector2(postR - postL + 0.6f, 0.45f), wood, -3);
            Wood(parent, new Vector2((postL + postR) * 0.5f, beamY - 0.24f), new Vector2(postR - postL + 0.6f, 0.08f), dark, -3);
        }
        var mace = Go("Mace", parent, new Vector2(pivotX, pivotY));
        var pend = mace.AddComponent<Pendulum>();
        pend.angle = 70f;
        pend.period = 2.4f;
        pend.phase = phase;
        Sr(Child("Chain", mace.transform, Vector2.zero), Frames("Props/trap_suspended_anim_strip_18.png")[0], "Props", 4);
        var head = Child("Head", mace.transform, new Vector2(0f, -2.45f));
        var hc = head.AddComponent<CircleCollider2D>();
        hc.radius = 0.45f;
        hc.isTrigger = true;
        Body(head, RigidbodyType2D.Kinematic, 0f);
        head.AddComponent<Hazard>().damage = 1;
        var axle = Go("Axle", parent, new Vector2(pivotX, pivotY));
        Sr(axle, One("Props/Pixel.png"), "Props", 6).color = new Color(0.15f, 0.15f, 0.18f);
        axle.transform.localScale = new Vector3(1.8f, 1.8f, 1f);
    }

    static GameObject Checkpoint(string room, float x, float floor)
    {
        var c = Place(P.checkpoint, R(room), new Vector2(x, floor), "Checkpoint " + room);
        c.AddComponent<MapMarker>().kind = MapMarker.Kind.Checkpoint;
        return c;
    }



    static void BoulderRun(string room, float triggerX0, float triggerX1, float floor, float startX, float dir, float travel, float speed = 6.5f)
    {
        var g = Go("BoulderTrap", R(room), new Vector2((triggerX0 + triggerX1) * 0.5f, floor + 1.5f));
        Box(g, new Vector2(triggerX1 - triggerX0, 3f), Vector2.zero, true);
        var bt = g.AddComponent<BoulderTrap>();
        bt.radius = 0.9f;
        bt.start = new Vector2(startX, floor + bt.radius);
        bt.direction = dir;
        bt.travel = travel;
        bt.speed = speed;
        bt.sprite = One("FX/Earth/Boulder_00.png");
        bt.breakFx = P.rockBreak;
        bt.warnFx = P.dust;
        Reserve(Mathf.Min(startX, startX + dir * travel), floor, Mathf.Max(startX, startX + dir * travel), floor + 2f);
    }

    static void Rockfall(string room, float x0, float x1, float floor, float ceiling, params float[] drops)
    {
        var s = One("Props/Decor/Earth/StalactiteLarge.png");
        foreach (var x in drops)
        {
            int cx = Mathf.FloorToInt(x), cy = Mathf.CeilToInt(floor);
            while (cy < Map.MaxY && map.Air(cx, cy)) cy++;
            ceiling = cy;
            float artTop = s.bounds.max.y - 1f / 16f;
            var g = Go("FallingStalactite", R(room), new Vector2(x, ceiling + 4f / 16f * 0.7f - artTop * 0.7f));
            g.transform.localScale = Vector3.one * 0.7f;
            var sr = Sr(g, s, "Terrain", -1);
            var hit = Box(g, new Vector2(1.6f, 1.5f), new Vector2(0f, artTop - 12f / 16f), true);
            var fs = g.AddComponent<FallingStalactite>();
            fs.sr = sr;
            fs.hitBox = hit;
            fs.playerMask = Mask("Player");
            fs.groundMask = Mask("Ground");
            fs.breakFx = P.rockBreak;
            fs.triggerDepth = ceiling - floor + 1f;
        }
        Reserve(x0, floor, x1, ceiling);
    }

    static void RootSpikes(string room, int x0, int x1, float floor, float delay)
    {
        int w = x1 - x0 + 1;
        var g = Go("RootSpikes", R(room), new Vector2(x0 + w * 0.5f, floor));
        var zone = Box(g, new Vector2(w - 0.25f, 1.1f), new Vector2(0f, 0.55f), true);
        var f = Seq("FX/Earth/RootEmerge_", 4);
        var tiles = new List<SpriteAnimator>();
        for (float cx = -w * 0.5f + 1f; cx < w * 0.5f; cx += 2f)
        {
            var t = Child("Root", g.transform, new Vector2(Mathf.Min(cx, w * 0.5f - 0.5f), 0f));
            t.transform.localScale = Vector3.one * 0.5f;
            Sr(t, f[0], "Props", 2);
            t.AddComponent<AlignBottom>().baseY = -0.02f;
            t.transform.localPosition = new Vector3(t.transform.localPosition.x, -0.02f - f[0].bounds.min.y * 0.5f, 0f);
            tiles.Add(Anim(t, "rest",
                Clip("rest", Pick(f, 0), 1f, true),
                Clip("warn", Pick(f, 0, 1), 10f, true),
                Clip("up", Pick(f, 1, 2, 3), 18f, false),
                Clip("hold", Pick(f, 3), 1f, true),
                Clip("down", Pick(f, 2, 1, 0), 12f, false)));
        }
        var ts = g.AddComponent<TrapSpikes>();
        ts.tiles = tiles.ToArray();
        ts.zone = zone;
        ts.playerMask = Mask("Player");
        ts.startDelay = delay;
        ts.telegraph = 0.7f;
        ts.upTime = 1f;
        ts.rest = 1.6f;
        Reserve(x0, floor, x1 + 1, floor + 1.5f);
    }

    static void QuickSandPool(string room, float x0, float x1, float bottom, float surface)
    {
        var g = Go("QuickSand", R(room), new Vector2((x0 + x1) * 0.5f, (bottom + surface) * 0.5f));
        Box(g, new Vector2(x1 - x0, surface - bottom), Vector2.zero, true);
        var body = Go("Sand", g.transform, new Vector2((x0 + x1) * 0.5f, (bottom + surface - 0.1f) * 0.5f));
        Sr(body, One("Props/Pixel.png"), "Terrain", 6).color = new Color(0.52f, 0.38f, 0.22f);
        body.transform.localScale = new Vector3((x1 - x0) / 0.25f, (surface - bottom - 0.1f) / 0.25f, 1f);
        var top = Go("SandSurface", g.transform, new Vector2((x0 + x1) * 0.5f, surface - 0.12f));
        Sr(top, One("Props/Pixel.png"), "Terrain", 7).color = new Color(0.78f, 0.62f, 0.38f);
        top.transform.localScale = new Vector3((x1 - x0) / 0.25f, 0.9f, 1f);
        var qs = g.AddComponent<QuickSand>();
        qs.lethal = true;
        var dust = Bubbles(g.transform, new Vector2((x0 + x1) * 0.5f, surface - 0.5f), x1 - x0 - 0.5f, surface + 0.15f,
            new Color(0.85f, 0.7f, 0.45f, 0.9f), (x1 - x0) * 0.25f, "SandBubbles");
        dust.riseSpeed = 0.5f;
        dust.lifetime = 1.6f;
        dust.sortingLayer = "Terrain";
        dust.sortingOrder = 8;
        qs.dust = dust;
        Reserve(x0, bottom, x1, surface + 3f);
    }

    static void MovingPlank(string room, Vector2 center, int w, Vector2 axis, float amplitude, float speed)
    {
        var g = Go("MovingPlatform", R(room), center);
        g.layer = Layer("Ground");
        Box(g, new Vector2(w, 0.5f), new Vector2(0f, -0.25f), false);
        var rb = Body(g, RigidbodyType2D.Kinematic, 0f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        for (int i = 0; i < w; i++)
        {
            string s = i == 0 ? "Props/wood_slab_left.png" : i == w - 1 ? "Props/wood_slab_right.png" : "Props/wood_slab_middle.png";
            Sr(Child("Slab", g.transform, new Vector2(-w * 0.5f + 0.5f + i, -0.25f)), One(s), "Terrain", 3);
        }
        var under = Child("Frame", g.transform, new Vector2(0f, -0.7f));
        Sr(under, One("Props/Mech/Common_Interactions/ElevatorPlatform.png"), "Terrain", 2);
        var mp = g.AddComponent<MovingPlatform>();
        mp.axis = axis;
        mp.amplitude = amplitude;
        mp.speed = speed;
    }

    static GameObject ChainGateVisual(Transform parent, Vector2 center, int w, int h, string name)
    {
        var gate = Go(name, parent, center);
        gate.layer = Layer("Ground");
        var bars = Sr(Child("Bars", gate.transform, Vector2.zero), One("Props/Mech/Common_Interactions/SecretGratingClosed.png"), "Terrain", -1);
        bars.drawMode = SpriteDrawMode.Sliced;
        bars.size = new Vector2(w, h);
        foreach (float dx in w > 1 ? new[] { -w * 0.25f, w * 0.25f } : new[] { 0f })
        {
            var chain = Child("Chain", gate.transform, new Vector2(dx, h * 0.5f + 4f));
            var csr = Sr(chain, One("Props/Mech/Common_Mechanisms/CrusherRail.png"), "Terrain", -2);
            csr.drawMode = SpriteDrawMode.Tiled;
            csr.size = new Vector2(0.5f, 8f);
        }
        Box(gate, new Vector2(w, h), Vector2.zero, false);
        Body(gate, RigidbodyType2D.Kinematic, 0f);
        return gate;
    }

    static LeverTarget StoneGate(string room, Vector2 center, int w, int h, Vector2 offset, string name)
    {
        var gate = ChainGateVisual(R(room), center, w, h, name);
        var lt = gate.AddComponent<LeverTarget>();
        lt.offset = offset;
        lt.speed = 3f;
        return lt;
    }

    static PuzzleLatch Latch(string room, string name, string message, LeverTarget[] targets, params GameObject[] enable)
    {
        var g = Go(name, R(room), Vector2.zero);
        var pl = g.AddComponent<PuzzleLatch>();
        pl.targets = targets;
        pl.enableOnComplete = enable;
        pl.message = message;
        return pl;
    }

    static void Crystal(string room, Vector2 at, SwitchGroup group)
    {
        var unlit = One("Props/Decor/Earth/SmallCrystal.png");
        var g = Go("CrystalSwitch", R(room), new Vector2(at.x, at.y - unlit.bounds.min.y * 0.6f));
        g.transform.localScale = Vector3.one * 0.6f;
        g.layer = Layer("Interactable");
        var sr = Sr(g, unlit, "Props", 6);
        Reserve(at.x - 1f, at.y, at.x + 1f, at.y + 2f);
        sr.color = new Color(0.75f, 0.75f, 0.8f);
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.55f;
        var cs = g.AddComponent<CrystalSwitch>();
        cs.group = group;
        cs.sr = sr;
        cs.litSprite = One("Props/Decor/Water/SmallCrystal.png");
    }

    static GameObject Key(string room, Vector2 at)
    {
        var key = Go("Key (Đất)", R(room), at);
        var ksr = Sr(key, One("Props/Key.png"), "Props", 8);
        Box(key, new Vector2(0.9f, 0.9f), Vector2.zero, true);
        var kp = key.AddComponent<Pickup>();
        kp.kind = PickupKind.Key;
        kp.index = 1;
        kp.tintTarget = ksr;
        key.AddComponent<Bob>();
        return key;
    }

    static void SecretWall(string room, Vector2 center, int w, int h, string text)
    {
        var wall = Go("SecretWall", R(room), center);
        wall.layer = Layer("Interactable");
        var crack = One("FX/Earth/WallCrack_00.png");
        var fill = One("Tiles/Earth/Earth_WallFill.png");
        var px = One("Props/Pixel.png");
        for (int i = 0; i < w; i++)
            for (int j = 0; j < h; j++)
            {
                var lp = new Vector2(-w * 0.5f + 0.5f + i, -h * 0.5f + 0.5f + j);
                var s = Child("Rock", wall.transform, lp);
                var ssr = Sr(s, fill, "Terrain", 1);
                ssr.flipX = (i + j) % 2 == 1;
                ssr.color = new Color(0.92f, 0.85f, 0.88f);
                if ((i + j) % 2 != 0) continue;
                var c = Child("Crack", wall.transform, lp + new Vector2(i == 0 ? 0.15f : -0.15f, j % 3 == 1 ? 0.2f : -0.1f));
                var csr = Sr(c, crack, "Terrain", 2);
                csr.flipX = j % 3 == 2;
                c.transform.localRotation = Quaternion.Euler(0f, 0f, j % 3 == 1 ? 90f : 0f);
            }
        var edge = new Color(0.12f, 0.06f, 0.1f);
        void Edge(Vector2 at, Vector2 size)
        {
            var e = Child("Edge", wall.transform, at);
            Sr(e, px, "Terrain", 3).color = edge;
            e.transform.localScale = new Vector3(size.x / px.bounds.size.x, size.y / px.bounds.size.y, 1f);
        }
        float t1 = 1f / 16f;
        Edge(new Vector2(0f, h * 0.5f - t1 * 0.5f), new Vector2(w, t1));
        Edge(new Vector2(0f, -h * 0.5f + t1 * 0.5f), new Vector2(w, t1));
        Edge(new Vector2(-w * 0.5f + t1 * 0.5f, 0f), new Vector2(t1, h));
        Edge(new Vector2(w * 0.5f - t1 * 0.5f, 0f), new Vector2(t1, h));
        Box(wall, new Vector2(w, h), Vector2.zero, false);
        var dust = Bubbles(wall.transform, center + new Vector2(0f, h * 0.5f - 0.2f), w * 0.9f, float.PositiveInfinity,
            new Color(0.75f, 0.62f, 0.5f, 0.85f), 1.6f, "FallingDust");
        dust.riseSpeed = -0.9f;
        dust.lifetime = 1.6f;
        dust.scale = 0.55f;
        dust.sortingLayer = "Terrain";
        dust.sortingOrder = 6;
        var br = wall.AddComponent<Breakable>();
        br.anySource = true;
        br.hp = 3;
        br.revealText = text;
        br.debrisPrefab = P.rockBreak;
        Reserve(center.x - w * 0.5f, center.y - h * 0.5f, center.x + w * 0.5f, center.y + h * 0.5f);
    }

    static void Updraft(string room, float x, float floor, float height, float width = 1.8f)
    {
        var g = Go("Updraft", R(room), new Vector2(x, floor));
        var crack = Child("FloorCrack", g.transform, new Vector2(0f, -0.45f));
        var crsr = Sr(crack, One("Tiles/Earth/Earth_CrackedFloor.png"), "Terrain", 4);
        crsr.drawMode = SpriteDrawMode.Sliced;
        crsr.size = new Vector2(width, 0.9f);
        var fx = One("Props/Mech/Expansion/Wind_UpdraftFX.png");
        var col = Child("Column", g.transform, new Vector2(0f, height * 0.5f));
        var csr = Sr(col, fx, "Effects", -1);
        csr.drawMode = SpriteDrawMode.Tiled;
        csr.size = new Vector2(width, height);
        csr.color = new Color(1f, 0.92f, 0.8f, 0.35f);
        var zone = Child("Zone", g.transform, new Vector2(0f, height * 0.5f));
        Box(zone, new Vector2(width, height), Vector2.zero, true);
        var wz = zone.AddComponent<WindZone>();
        wz.lift = 45f;
        wz.maxRise = 7f;
        var dust = Bubbles(g.transform, new Vector2(x, floor + 0.3f), width * 0.8f, floor + height, new Color(0.95f, 0.85f, 0.7f, 0.8f), 5f, "UpdraftDust");
        dust.riseSpeed = 5f;
        dust.lifetime = height / 5f;
        dust.scale = 0.6f;
        dust.sortingLayer = "Effects";
        Reserve(x - width, floor, x + width, floor + height);
    }

    static void CounterweightLift(string room, Vector2 bottom, float rise, float bottomCallerX, float topCallerX)
    {
        var p = Go("Lift", R(room), bottom);
        p.layer = Layer("Ground");
        Box(p, new Vector2(3f, 0.5f), new Vector2(0f, -0.25f), false);
        var rb = Body(p, RigidbodyType2D.Kinematic, 0f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        for (int i = 0; i < 3; i++)
            Sr(Child("Slab", p.transform, new Vector2(-1f + i, -0.25f)), One(i == 0 ? "Props/wood_slab_left.png" : i == 2 ? "Props/wood_slab_right.png" : "Props/wood_slab_middle.png"), "Terrain", 3);
        var lift = p.AddComponent<LiftPlatform>();
        lift.bottom = bottom;
        lift.top = bottom + new Vector2(0f, rise);

        var rail = One("Props/Mech/Common_Interactions/ElevatorRail.png");
        float railH = rise + 1.6f;
        foreach (float dx in new[] { -1.5f - rail.bounds.size.x * 0.5f, 1.5f + rail.bounds.size.x * 0.5f })
        {
            var rg = Go("Rail", R(room), new Vector2(bottom.x + dx, bottom.y + railH * 0.5f));
            var rsr = Sr(rg, rail, "Props", -2);
            rsr.drawMode = SpriteDrawMode.Tiled;
            rsr.size = new Vector2(rail.bounds.size.x, railH);
        }
        float beamW = 3f + rail.bounds.size.x * 2f;
        var beam = Go("TopBeam", R(room), new Vector2(bottom.x, bottom.y + railH + 0.15f));
        Sr(beam, One("Props/Pixel.png"), "Props", -1).color = new Color(0.42f, 0.26f, 0.17f);
        beam.transform.localScale = new Vector3(beamW / 0.25f, 0.3f / 0.25f, 1f);
        var wheel = One("Props/Mech/Common_Mechanisms/LiftWheel.png");
        Sr(Go("LiftWheel", R(room), new Vector2(bottom.x, bottom.y + railH + 0.3f - wheel.bounds.min.y)), wheel, "Props", 1);

        void Caller(float x, float floorY, bool toTop)
        {
            var c = Go(toTop ? "LiftCaller (trên)" : "LiftCaller (dưới)", R(room), new Vector2(x, floorY));
            var csr = Sr(Child("Visual", c.transform, new Vector2(0f, 0.5f)), One("Props/lever_turned_left.png"), "Props", 3);
            Box(c, new Vector2(1.6f, 1.6f), new Vector2(0f, 0.8f), true);
            var lc = c.AddComponent<LiftCaller>();
            lc.lift = lift;
            lc.callToTop = toTop;
            lc.sr = csr;
            lc.offSprite = One("Props/lever_turned_left.png");
            lc.onSprite = One("Props/lever_turned_right.png");
        }
        Caller(bottomCallerX, bottom.y, false);
        Caller(topCallerX, bottom.y + rise, true);
        Reserve(bottom.x - 2.5f, bottom.y, bottom.x + 2.5f, bottom.y + railH + 1f);
    }

    static void LavaVent(string room, float x, float floor, float delay)
    {
        const float vs = 0.75f;
        var g = Go("FireVent", R(room), new Vector2(x, floor));
        var ventS = One("Props/Mech/Expansion/Fire_Vent.png");
        var vent = Child("Vent", g.transform, new Vector2(0f, (14f / 16f - ventS.bounds.max.y) * vs));
        vent.transform.localScale = Vector3.one * vs;
        Sr(vent, ventS, "Terrain", -1);
        float mouth = 13f / 16f * vs;
        var body = Child("Body", g.transform, Vector2.zero);
        body.layer = Layer("Ground");
        Box(body, new Vector2(28f / 16f * vs, mouth), new Vector2(0f, mouth * 0.5f), false);
        const float fs = 0.6f;
        var jetFrames = Seq("FX/Fire/VentFlame_", 4);
        var jet = Child("Flame", g.transform, new Vector2(0f, mouth - 2f / 16f + 17f / 16f * fs));
        jet.transform.localScale = Vector3.one * fs;
        Sr(jet, jetFrames[0], "Terrain", -2);
        var anim = Anim(jet, "idle",
            Clip("idle", new[] { One("FX/Earth/Empty_00.png") }, 1f, true),
            Clip("warn", Pick(jetFrames, 0), 10f, true),
            Clip("fire", Pick(jetFrames, 1, 2, 3, 2), 14f, true));
        var zone = Child("FlameZone", g.transform, new Vector2(0f, mouth + 0.9f));
        var zb = Box(zone, new Vector2(0.7f, 1.8f), Vector2.zero, true);
        var fv = g.AddComponent<FireVent>();
        fv.damageZone = zb;
        fv.anim = anim;
        fv.playerMask = Mask("Player");
        fv.startDelay = delay;
        fv.telegraph = 0.7f;
        fv.active = 1.1f;
        fv.rest = 1.7f;
        Reserve(x - 1f, floor, x + 1f, floor + 4f);
    }

    static void ShaftMace(string room, float x, float y, float phase)
    {
        Sr(Go("Bracket", R(room), new Vector2(x, y + 0.2f)), One("Props/Decor/Earth/WallBracket.png"), "Props", 3);
        Mace(room, x, y, phase, 0f, 0f, 0f, 0f, false);
        Reserve(x - 3f, y - 3.2f, x + 3f, y + 0.5f);
    }


    static void RoomA()
    {
        const string r = "A";
        Brazier(r, 1.8f, 31f);
        Hint(r, 5f, 31f, 4f, "Hang Rễ: lối xuống lòng đất. Đất ở đây đã mục, có nhiều cơ quan cổ");
        Crumble(r, 8, 11, 30);
        SpikePit(r, 8, 11, 28f);
        Hint(r, 7f, 31f, 1f, "Khối đá cam nứt vỡ là SÀN SỤT, bên dưới là hố gai: chạy nhanh qua, đừng dừng lại");
        Enemy(P.worm, r, 14f, 31f, 1.5f);
        RootSpikes(r, 17, 18, 31f, 0.3f);
        Enemy(P.slime, r, 27f, 31f, 2f);
        Hint(r, 23f, 31f, 1.2f, "↓ Giếng rễ");
        Planks(r, 30, 32, 34);
        Hint(r, 35.5f, 36f, 1.5f, "Khối ĐÁ TÍM NỨT chèn trong vách hang là tường giả: chém hoặc ném bom để mở lối");
        SecretWall(r, new Vector2(40f, 37.5f), 2, 3, "Một hốc rễ bí mật!");
        PointLight(R(r), new Vector2(20f, 44f), new Color(1f, 0.9f, 0.75f), 14f, 0.6f);
        Coins(r, 6f, 31.6f, 9.5f, 32.6f, 13f, 31.6f, 20f, 32.6f, 25f, 31.6f, 31f, 34.6f, 36f, 36.6f);
    }

    static void RoomSA()
    {
        const string r = "SA";
        Chest(r, 51f, 36f, P.potion, P.coin, P.coin, P.coin);
        Rockfall(r, 43f, 50f, 36f, 42f, 46f);
        Coins(r, 43f, 36.6f, 45f, 36.6f, 48f, 36.6f);
    }

    static void RoomA2()
    {
        const string r = "A2";
        Planks(r, 21, 24, 26, 27, 30, 23, 18, 21, 20, 26, 29, 17);
        Crumble(r, 19, 22, 13);
        Planks(r, 27, 30, 11, 20, 23, 8);
        Rockfall(r, 17f, 34f, 5f, 29f, 19f, 32f);
        RootSpikes(r, 25, 26, 5f, 0.5f);
        Hint(r, 22.5f, 26f, 1.5f, "Đứng trên ván gỗ bấm S (↓) để trượt xuống ván bên dưới · thạch nhũ rung là sắp rơi");
        Enemy(P.fly, r, 25f, 18f, 2.5f);
        Coins(r, 22.5f, 26.6f, 28.5f, 23.6f, 19.5f, 20.6f, 27.5f, 17.6f, 20.5f, 14.6f, 28.5f, 11.6f, 21.5f, 8.6f, 31f, 5.6f);
    }

    static void RoomA3()
    {
        const string r = "A3";
        Hint(r, 39f, 5f, 1.5f, "Đất rung, bụi rơi: đá sắp lăn tới! Nhảy qua, hoặc nấp xuống hốc dưới sàn");
        BoulderRun(r, 40f, 45f, 5f, 79.6f, -1f, 41f, 6.5f);
        Crumble(r, 70, 73, 4);
        Hint(r, 69f, 5f, 1.2f, "Sàn đá chỗ này kêu rỗng tiếng… bên dưới có hầm?");
        Enemy(P.mushroom, r, 66f, 5f, 1.5f);
        Enemy(P.fly, r, 57f, 10f, 2.5f);
        Coins(r, 50.5f, 3.6f, 62.5f, 3.6f, 55f, 5.6f, 59f, 5.6f, 68f, 5.6f, 75f, 6.6f);
    }

    static void RoomAC()
    {
        const string r = "AC";
        Plank(R(r), 70, 73, -3f, true, "Ledge");
        Chest(r, 64.5f, -9f, P.potion, P.coin, P.coin, P.coin, P.coin);
        RootSpikes(r, 67, 68, -9f, 0f);
        Planks(r, 75, 77, -6, 78, 80, -3, 75, 77, 0, 77, 79, 3);
        Enemy(P.worm, r, 72f, -9f, 1.5f);
        Coins(r, 66f, -8.4f, 71.5f, -2.4f, 76f, -5.4f, 79f, -2.4f, 76f, 0.6f);
    }

    static Transform fromK, toShop;

    static void RoomJ()
    {
        const string r = "J";
        Checkpoint(r, 90f, 1f);
        Brazier(r, 99.8f, 1f);
        Hint(r, 89.5f, 1f, 1.5f, "Ngã ba: ↓ Bậc rễ tìm Chìa khóa · → Đường rễ tìm Thủ Hộ Đất");
        Hint(r, 106.5f, 1f, 1.5f, "Cửa ra cần Ấn Đất và Chìa khóa. Bấm E trước cửa");
        fromK = Go("FromK", R(r), new Vector2(98f, 1f)).transform;

        var shop = Go("Shop", R(r), new Vector2(94.5f, 1f));
        shop.AddComponent<MapMarker>().kind = MapMarker.Kind.Shop;
        Sr(Child("Shelves", shop.transform, new Vector2(0f, 2f)), One("Props/Mech/Common_Interactions/ShopShelves.png"), "Props", -4);
        Sr(Child("Counter", shop.transform, new Vector2(0f, 1.5f)), One("Props/Mech/Common_Interactions/ShopCounter.png"), "Props", -2);
        Sr(Child("Awning", shop.transform, new Vector2(0f, 4.6f)), One("Props/Mech/Common_Interactions/ShopAwning.png"), "Props", -1);
        Box(shop, new Vector2(6f, 3f), new Vector2(0f, 1.5f), true);
        shop.AddComponent<Shop>();
        toShop = Go("ToShop", R(r), new Vector2(95.5f, 1f)).transform;

        var door = Go("ExitDoor", R(r), new Vector2(108f, 1f));
        door.AddComponent<MapMarker>().kind = MapMarker.Kind.Exit;
        var v = Child("Visual", door.transform, new Vector2(0f, 1.5f));
        var sr = Sr(v, One("Props/Mech/Common_Interactions/GateClosed.png"), "Props", 3);
        Box(door, new Vector2(2.6f, 3f), new Vector2(0f, 1.5f), true);
        var ed = door.AddComponent<ExitDoor>();
        ed.level = 1;
        ed.nextScene = "Level3";
        ed.sr = sr;
        ed.sigilLamp = Lamp(door.transform, new Vector2(-0.3f, 3.35f));
        ed.keyLamp = Lamp(door.transform, new Vector2(0.3f, 3.35f));
        Hint(r, 102f, 1f, 1f, "↓ Bậc rễ");
        Reserve(83f, 1f, 112f, 6f);
        Coins(r, 85f, 5.6f, 87.5f, 3.6f, 102f, 1.6f);
    }

    static SpriteRenderer Lamp(Transform parent, Vector2 local)
    {
        var g = Child("Lamp", parent, local);
        g.transform.localScale = Vector3.one * 1.6f;
        return Sr(g, One("Props/Pixel.png"), "Props", 6);
    }

    static void RoomK0()
    {
        const string r = "K0";
        Planks(r, 101, 103, -2, 104, 106, -5, 100, 102, -8, 104, 106, -11, 100, 102, -14, 104, 106, -17,
            100, 102, -20, 104, 106, -23, 100, 102, -26, 104, 106, -28);
        Hint(r, 100f, -31f, 1f, "← Hầm Đá");
        Hint(r, 102f, -2f, 1f, "Bấm S (↓) trên ván gỗ để xuống nhanh");
        Coins(r, 105f, -4.4f, 101f, -7.4f, 105f, -16.4f, 101f, -19.4f, 105f, -25.4f);
    }

    static void RoomK1()
    {
        const string r = "K1";
        var block = StoneBlock(R(r), new Vector2(91f, -30f), 2, 2, "PushBlock", "Props", 2, "Props/stone.png");
        Box(block, new Vector2(1.96f, 1.98f), Vector2.zero, false);
        var brb = Body(block, RigidbodyType2D.Dynamic, 3f);
        brb.mass = 60f;
        brb.constraints = RigidbodyConstraints2D.FreezeRotation;
        brb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var pblock = block.AddComponent<PushBlock>();
        pblock.pushSpeed = 1.7f;
        pblock.breakFx = P.rockBreak;
        Hint(r, 94.5f, -31f, 1.2f, "KHỐI ĐÁ NẶNG: giữ phím hướng ép vào để đẩy từ từ tới TẤM NẶNG cuối hầm, cổng xích sẽ mở");

        CrusherTrap(r, 80f, -19f, -31f, 0f);
        CrusherTrap(r, 72f, -19f, -31f, 1.1f);
        Hint(r, 86f, -31f, 1f, "Khối nghiền rung là sắp đập: nó đập trúng khối đá là đá VỠ, mọc lại chỗ cũ. Canh lúc nó kéo lên rồi đẩy qua");

        var g1 = StoneGate(r, new Vector2(56f, -29.5f), 2, 3, new Vector2(0f, 3f), "Gate G1");
        var plate = Go("WeightPlate", R(r), new Vector2(61.5f, -31f));
        Box(plate, new Vector2(2.4f, 0.8f), new Vector2(0f, 0.4f), true);
        var padV = Child("Pad", plate.transform, new Vector2(0f, 0.06f));
        padV.transform.localScale = new Vector3(2.6f, 1.6f, 1f);
        Sr(padV, One("Props/buttom.png"), "Props", 3);
        var wp = plate.AddComponent<WeightPlate>();
        wp.pad = padV.transform;
        wp.targets = new LeverTarget[0];
        var latch = Latch(r, "Latch G1", "Cổng đá đã mở sang Phòng pha lê", new[] { g1 });
        wp.onPressed = new UnityEvent();
        UnityEventTools.AddPersistentListener(wp.onPressed, latch.Complete);
        Hint(r, 64f, -31f, 1f, "Tấm nặng: cần vật nặng đè lên mới mở cổng");
        Reserve(57f, -31f, 97f, -26f);

        Coins(r, 88f, -30.4f, 84f, -30.4f, 76f, -30.4f, 68f, -30.4f);
    }

    static void RoomK2()
    {
        const string r = "K2";
        Plank(R(r), 47, 49, -33f, true, "Step");
        Hint(r, 49f, -31f, 2f, "Pha lê sáng khi trúng vụ nổ bom (K). Tìm đủ 3 viên quanh phòng");
        var group = Go("Crystals", R(r), Vector2.zero).AddComponent<SwitchGroup>();
        group.required = 3;
        Crystal(r, new Vector2(50.9f, -35f), group);
        Crystal(r, new Vector2(43f, -35f), group);
        Crystal(r, new Vector2(21.5f, -21f), group);
        SpikePit(r, 36, 40, -38f);
        Updraft(r, 30f, -35f, 15f);
        Hint(r, 32f, -35f, 1.2f, "Luồng khí từ khe đất: đứng vào để bay lên kệ cao bên trái");

        var cg = Go("CrystalGate", R(r), new Vector2(25.5f, -35f));
        var closedS = One("Props/Finale/RootBarrierClosed.png");
        var gsr = Sr(Child("Visual", cg.transform, new Vector2(0f, 2.5f)), closedS, "Props", 3);
        gsr.drawMode = SpriteDrawMode.Sliced;
        gsr.size = new Vector2(2.6f, 5f);
        var blocker = Box(cg, new Vector2(1f, 5f), new Vector2(0f, 2.5f), false);
        cg.layer = Layer("Ground");
        var lamps = new List<SpriteRenderer>();
        var gate = cg.AddComponent<CrystalGate>();
        gate.group = group;
        gate.gateSprite = gsr;
        gate.closedSprite = closedS;
        gate.openSprite = One("Props/Finale/RootBarrierOpen.png");
        gate.blocker = blocker;
        gate.lamps = lamps.ToArray();
        gate.openMessage = "Đủ ba pha lê! Rào rễ đã rút đi";

        Hint(r, 27.5f, -35f, 1.2f, "RÀO RỄ chắn hốc giữ CHÌA KHÓA: ném bom thắp đủ 3 pha lê trong phòng để rễ rút đi");
        Reserve(19f, -35f, 27f, -30f);

        var ped = Go("KeyPedestal", R(r), new Vector2(21.5f, -35f + 0.6f));
        ped.transform.localScale = Vector3.one * 0.6f;
        Sr(ped, One("Props/Mech/Common_Interactions/SigilPedestalOff.png"), "Props", 2);
        Key(r, new Vector2(21.5f, -33.9f));
        var portal = Go("Portal → J", R(r), new Vector2(20f, -35f));
        var pb = Bubbles(portal.transform, new Vector2(20f, -34.9f), 1.2f, -31.5f, new Color(0.75f, 0.95f, 1f, 0.95f), 7f, "PortalBubbles");
        pb.riseSpeed = 1.8f;
        pb.lifetime = 1.6f;
        pb.sortingLayer = "Effects";
        Box(portal, new Vector2(1.6f, 2f), new Vector2(0f, 1f), true);
        var tp = portal.AddComponent<Teleport>();
        tp.target = fromK;
        tp.fxPrefab = P.beamFx;
        tp.pressE = true;
        tp.prompt = "Về Ngã ba";
        portal.SetActive(false);
        var trig = Go("KeyTrigger", R(r), new Vector2(21.5f, -34f));
        Box(trig, new Vector2(2f, 2f), Vector2.zero, true);
        var te = trig.AddComponent<TriggerEvent>();
        te.onEnter = new UnityEvent();
        UnityEventTools.AddBoolPersistentListener(te.onEnter, portal.SetActive, true);

        SecretWall(r, new Vector2(18f, -20f), 2, 3, "Một hốc đá bí mật!");
        Hint(r, 22f, -21f, 1.5f, "Bên trái có khối đá tím nứt chèn trong vách… thử chém xem?");
        Plank(R(r), 30, 32, -37f, true, "ShaftTop");
        Hint(r, 31f, -35f, 1f, "↓ Lòng đất (nhánh phụ, có rương lớn)");
        Enemy(P.fly, r, 45f, -27f, 3f);
        Enemy(P.fly, r, 33f, -22f, 3f);
        Enemy(P.fly, r, 25f, -18f, 2f);
        Coins(r, 51f, -30.4f, 46f, -34.4f, 38f, -33f, 43f, -33.4f, 30f, -26f, 30f, -22f, 25.5f, -20.4f);
    }

    static void RoomKS()
    {
        const string r = "KS";
        Rockfall(r, 5f, 15f, -23f, -15f, 7f, 12f);
        Chest(r, 4.5f, -23f, P.potion, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 9f, -22.4f, 11f, -22.4f, 14f, -22.4f);
    }

    static void RoomK3()
    {
        const string r = "K3";
        Planks(r, 30, 33, -40, 29, 31, -43, 34, 36, -46, 29, 31, -49, 34, 36, -52, 29, 31, -55, 34, 36, -57);
        Brazier(r, 38f, -59f);
        Hint(r, 38.5f, -59f, 1.5f, "Cát lún: rơi vào là bị nuốt chửng! Chỉ đi bằng ván gỗ di động");
        QuickSandPool(r, 40f, 55f, -64f, -59f);
        MovingPlank(r, new Vector2(47.5f, -57f), 3, Vector2.right, 5f, 2f);
        CrusherTrap(r, 59f, -53f, -59f, 0.4f);
        Enemy(P.fly, r, 47f, -50f, 3f);
        Enemy(P.mushroom, r, 65.5f, -59f, 0.6f);
        Chest(r, 62.5f, -59f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 31.5f, -39.4f, 30f, -42.4f, 35f, -45.4f, 30f, -48.4f, 44f, -55f, 47.5f, -54.5f, 51f, -55f, 57f, -58.4f);
    }

    static void RoomB1()
    {
        const string r = "B1";
        Enemy(P.goblin, r, 119f, 1f, 2.5f);
        Hint(r, 123f, 1f, 1.5f, "Sàn sụt trên hố gai: đứng trên khối đá cứng (xám) để chờ chùy");
        Crumble(r, 126, 128, 0);
        var s1 = StoneBlock(R(r), new Vector2(129.5f, 0.5f), 1, 1, "SafeStone", "Terrain", 2, "Props/stone.png");
        Box(s1, Vector2.one, Vector2.zero, false);
        Crumble(r, 130, 132, 0);
        var s2 = StoneBlock(R(r), new Vector2(133.5f, 0.5f), 1, 1, "SafeStone", "Terrain", 2, "Props/stone.png");
        Box(s2, Vector2.one, Vector2.zero, false);
        Crumble(r, 134, 136, 0);
        SpikePit(r, 126, 136, -2f);
        Mace(r, 131.5f, 4f, 0f, 124.6f, 138.4f, 1f, 1f);
        Reserve(124f, -2f, 139f, 8f);
        Enemy(P.fly, r, 131f, 9f, 3f);
        LavaVent(r, 146f, 1f, 0f);
        Hint(r, 141.5f, 1f, 1f, "Lò lửa ngầm: lửa nhỏ lập lòe là sắp phun. Đi qua khi lửa vừa tắt");
        Enemy(P.fly, r, 146f, 10f, 3f);
        RootSpikes(r, 152, 153, 1f, 0.5f);
        Enemy(P.goblin, r, 156f, 1f, 2f);
        Vase(r, 159.5f, 1f, P.potion);
        Coins(r, 115f, 1.6f, 121f, 1.6f, 127f, 1.6f, 129.5f, 1.6f, 131f, 1.6f, 133.5f, 1.6f, 135f, 1.6f, 140f, 1.6f, 150f, 1.6f, 154.5f, 2.6f);
    }

    static void RoomB2()
    {
        const string r = "B2";
        Planks(r, 163, 166, 1, 168, 171, -2);
        Crumble(r, 173, 176, -6);
        Planks(r, 178, 181, -8, 173, 176, -11, 178, 182, -13, 172, 175, -16, 166, 169, -19, 171, 174, -22);
        Crumble(r, 176, 179, -26);
        Planks(r, 171, 174, -28, 166, 169, -31, 172, 175, -33);
        Rockfall(r, 163f, 182f, -35f, 3f, 170f, 180f);
        Hint(r, 165f, 1f, 1.5f, "Khe sâu: nhảy xuống từng bậc. Bậc đá cam là sàn sụt, đừng đứng lâu");
        SecretWall(r, new Vector2(184f, -12f), 2, 3, "Lối bí mật: Hốc rễ treo!");
        Hint(r, 180f, -13f, 1.5f, "Có gió lùa ra từ khe đá bên phải… phía sau hình như rỗng");
        Enemy(P.fly, r, 175f, -9f, 2.5f);
        Enemy(P.fly, r, 170f, -25f, 2.5f);
        Enemy(P.goblin, r, 178f, -35f, 2f);
        Coins(r, 169.5f, -1.4f, 174.5f, -4.4f, 179.5f, -7.4f, 174.5f, -10.4f, 180f, -12.4f, 173.5f, -15.4f, 167.5f, -18.4f, 172.5f, -21.4f, 177.5f, -24.4f, 172.5f, -27.4f, 167.5f, -30.4f);
    }

    static void RoomHB()
    {
        const string r = "HB";
        Rockfall(r, 186f, 196f, -13f, -5f, 189f, 193f);
        RootSpikes(r, 191, 192, -13f, 0.4f);
        Chest(r, 194.5f, -13f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 187f, -12.4f, 189.5f, -12.4f, 197.5f, -12.4f);
    }

    static void RoomB3()
    {
        const string r = "B3";
        Checkpoint(r, 189.5f, -35f);
        Brazier(r, 186.2f, -35f);
        Brazier(r, 195.5f, -35f);
        Vase(r, 193f, -35f, P.coin, P.potion);
        Hint(r, 191.5f, -35f, 1.5f, "Thủ Hộ Đất ở phía trước. Nghỉ ở chuông (E) trước khi vào");
    }

    static void RoomBA()
    {
        const string r = "BA";
        var boss = Place(P.earthBoss, R(r), new Vector2(220f, -39f), "Thủ Hộ Đất");

        var gate = ChainGateVisual(R(r), new Vector2(198.5f, -30.5f), 1, 3, "Gate");
        var gt = gate.AddComponent<LeverTarget>();
        gt.offset = new Vector2(0f, -3f);
        gt.speed = 10f;

        var eastBlock = ChainGateVisual(R(r), new Vector2(233.5f, -37.5f), 1, 3, "EastSeal");

        var sigil = Go("Sigil (Ấn Đất)", R(r), new Vector2(216f, -38.2f));
        var ss = Child("Visual", sigil.transform, Vector2.zero);
        ss.transform.localScale = Vector3.one * 0.75f;
        Sr(ss, One("Props/Sigils/Seed_Earth.png"), "Props", 8);
        ss.AddComponent<Bob>();
        var sc = sigil.AddComponent<CircleCollider2D>();
        sc.radius = 0.7f;
        sc.isTrigger = true;
        var sp = sigil.AddComponent<Pickup>();
        sp.kind = PickupKind.Sigil;
        sp.index = 1;

        var exitGate = Go("BossExitGate", R(r), new Vector2(229.5f, -39f));
        var closedSprite = One("Props/Mech/Common_Interactions/GateClosed.png");
        var closedGo = Child("Closed", exitGate.transform, new Vector2(0f, -closedSprite.bounds.min.y));
        Sr(closedGo, closedSprite, "Props", 2);
        var openSprite = One("Props/Mech/Common_Interactions/GateOpenGlow.png");
        var openGo = Child("Open → Quầy hàng", exitGate.transform, Vector2.zero);
        Sr(Child("Visual", openGo.transform, new Vector2(0f, -openSprite.bounds.min.y)), openSprite, "Props", 2);
        Box(openGo, new Vector2(1.6f, 2.6f), new Vector2(0f, 1.3f), true);
        var tp = openGo.AddComponent<Teleport>();
        tp.target = toShop;
        tp.fxPrefab = P.beamFx;
        tp.pressE = false;
        tp.prompt = "Về quầy hàng";
        openGo.SetActive(false);

        var arena = Go("Arena", R(r), new Vector2(216.5f, -32.5f));
        Box(arena, new Vector2(30f, 13f), Vector2.zero, true);
        arena.AddComponent<MapMarker>().kind = MapMarker.Kind.Boss;
        var ba = arena.AddComponent<BossArena>();
        ba.boss = boss.GetComponent<BossController>();
        ba.gates = new[] { gt };
        ba.reward = sigil;
        ba.enableOnDefeat = new[] { openGo };
        ba.disableOnDefeat = new[] { closedGo, eastBlock };
        ba.rewardCoins = 15;
        ba.introText = "Thủ Hộ Đất! Nó nháy cam rồi lao tới: nhảy qua · đánh khi nó khựng lại sau cú lao";
        Brazier(r, 203f, -39f);
        Brazier(r, 231.8f, -39f);
        Reserve(199f, -39f, 233f, -26f);
    }

    static void RoomBX()
    {
        const string r = "BX";
        Planks(r, 239, 241, -44, 239, 241, -41);
        Brazier(r, 237f, -39f);
        RootSpikes(r, 243, 244, -47f, 0f);
        LavaVent(r, 251f, -47f, 0.4f);
        CrusherTrap(r, 256.5f, -27f, -47f, 0.6f);
        CounterweightLift(r, new Vector2(264f, -47f), 14f, 260.5f, 268.5f);
        Hint(r, 260f, -47f, 1.5f, "Thang nâng: đứng lên bệ gỗ là thang tự chạy. Cần gạt bên cạnh để gọi thang về");
        Enemy(P.goblin, r, 247.5f, -47f, 1.2f);
        Enemy(P.fly, r, 262f, -38f, 3f);
        Chest(r, 272f, -33f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin, P.coin, P.coin);
        Vase(r, 274.5f, -47f, P.coin, P.coin);
        Coins(r, 240f, -43.4f, 246f, -46.4f, 253.5f, -46.4f, 259f, -46.4f, 268f, -32.4f, 270f, -32.4f);
    }
}
