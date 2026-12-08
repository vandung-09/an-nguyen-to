using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using static BuildKit;

public static class Level3Builder
{
    public const string ScenePath = "Assets/Scenes/Level3.unity";
    const string Template = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

    struct Room
    {
        public string id, title;
        public RectInt r;
        public RectInt zone;
        public Room(string id, string title, int x, int y, int w, int h, int viewBelow = 0)
        {
            this.id = id; this.title = title; r = new RectInt(x, y, w, h);
            zone = new RectInt(x, y - viewBelow, w, h + viewBelow);
        }
    }

    static readonly Room[] Rooms =
    {
        new Room("A", "Chân vách", 0, 0, 40, 16),
        new Room("A2", "Vách dựng", 40, 0, 22, 34),
        new Room("SA", "Hốc mây bí mật", 26, 24, 14, 9),
        new Room("A3", "Gờ gió", 62, 28, 46, 14, viewBelow: 6),
        new Room("J", "Ngã ba", 108, 28, 30, 16),
        new Room("K1", "Tháp gió", 116, 44, 30, 46),
        new Room("K2", "Đỉnh tháp", 116, 90, 20, 12),
        new Room("KS", "Tổ chim bí mật", 136, 90, 14, 10),
        new Room("B1", "Hành lang đá", 138, 28, 44, 16, viewBelow: 4),
        new Room("B2", "Cầu treo", 182, 28, 40, 14, viewBelow: 11),
        new Room("HB", "Hốc gió bí mật", 206, 42, 16, 10),
        new Room("BT", "Tháp mây", 222, 28, 16, 40),
        new Room("B3", "Phòng nghỉ", 238, 60, 14, 10),
        new Room("BA", "Đấu trường Gió", 252, 60, 36, 18),
        new Room("BX", "Tổ gió", 288, 60, 24, 14),
    };

    static readonly string[] SecretRooms = { "SA", "KS", "HB" };

    public static IEnumerable<(string id, RectInt rect)> RoomRects() => Rooms.Select(r => (r.id, r.zone));

    static readonly Color SkyColor = new Color(0.62f, 0.78f, 0.84f);
    static readonly Color TerrainTint = new Color(0.86f, 0.84f, 0.96f);

    static PrefabSet P;
    static Transform levelRoot;
    static readonly Dictionary<string, Transform> roomRoots = new Dictionary<string, Transform>();

    [MenuItem("Tools/Game/5. Dựng Màn 3 (Vách Gió)", priority = 5)]
    public static void Build()
    {
        if (ProjectSetup.TileAt(13) == null || GameFont == null) ProjectSetup.Prepare();
        FxForge.EnsureAll();
        roomRoots.Clear();
        secretCells.Clear();
        bgIndex = 0;

        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        EnsureFolder("Assets/Scenes");
        if (!AssetDatabase.CopyAsset(Template, ScenePath))
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single), ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        P = PrefabFactory.LoadExistingPlusLevel3();

        levelRoot = new GameObject("--- Level 3: Vách Gió ---").transform;
        foreach (var room in Rooms)
        {
            var g = Go("Room_" + room.id + " " + room.title, levelRoot, Vector2.zero);
            roomRoots[room.id] = g.transform;
            var zone = Child("CameraZone", g.transform, room.zone.center);
            Box(zone, room.zone.size, Vector2.zero, true);
            var cz = zone.AddComponent<CameraZone>();
            cz.music = room.id == "B3" || room.id == "J" ? "bgm_rest" : "";
            cz.roomId = room.id;
            cz.roomName = room.title;
            cz.cave = false;
            cz.secret = SecretRooms.Contains(room.id);
            RoomBackground(room);
        }

        var cam = SetupCamera();
        BuildTerrain();
        OpenSecretPassages();
        RoomA(); RoomA2(); RoomSA(); RoomA3(); RoomJ(); RoomK1(); RoomK2(); RoomKS();
        RoomB1(); RoomB2(); RoomHB(); RoomBT(); RoomB3(); RoomBA(); RoomBX();

        ValidatePlacements();
        SkyLighting();

        var player = Place(P.player, null, new Vector2(4f, 1f), "Player");
        var pcComp = player.GetComponent<PlayerController>();
        pcComp.killY = -8f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(pcComp);
        cam.GetComponent<CameraFollow>().target = player.transform;

        var hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Canvas HUD.prefab"));
        hud.name = "Canvas HUD";
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var info = new GameObject("LevelInfo").AddComponent<LevelInfo>();
        info.levelIndex = 2;
        info.label = "MÀN 3";
        info.levelName = "VÁCH GIÓ";
        info.displayName = "Màn 3 · Vách Gió";
        info.completeTitle = "Gió đã thuận chiều";
        info.nextNote = "Hẹn gặp lại ở Màn 4 · Hầm Nham";
        var music = new GameObject("Music").AddComponent<MusicPlayer>();
        Level1Patch.PatchExitDoor();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level3] Đã dựng xong " + ScenePath + ": " + Rooms.Length + " phòng, "
            + Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length + " quái, "
            + Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).Count(l => l.openWithE) + " rương, "
            + Object.FindObjectsByType<WindCycle>(FindObjectsSortMode.None).Count(w => w.alwaysOn) + " lỗ gió, "
            + Object.FindObjectsByType<WindCycle>(FindObjectsSortMode.None).Count(w => !w.alwaysOn) + " quạt theo nhịp, "
            + Object.FindObjectsByType<SideWind>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length + " quạt thổi ngang, "
            + Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).Length + " bục bay, "
            + Object.FindObjectsByType<CrumbleBlock>(FindObjectsSortMode.None).Length + " ô sàn sụt, "
            + Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Count(p => p.kind == PickupKind.Coin) + " xu.");
    }

    public static void BuildFromCommandLine()
    {
        ProjectSetup.Prepare();
        Build();
        AudioAssigner.Assign(ScenePath);
    }

    public static void ShootFromCommandLine()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var args = System.Environment.GetCommandLineArgs();
        int ai = System.Array.IndexOf(args, "-shotDir");
        string dir = ai >= 0 ? args[ai + 1] : Path.GetFullPath("Library/LevelShots3");
        Directory.CreateDirectory(dir);
        var cam = new GameObject("ShotCam").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyColor;
        foreach (var w in Object.FindObjectsByType<WindCycle>(FindObjectsSortMode.None)) if (w.wind != null) w.wind.SetActive(true);
        var render = typeof(LevelSnapshot).GetMethod("Render", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        foreach (var room in Rooms)
            render.Invoke(null, new object[] { cam, new Rect(room.zone.x, room.zone.y, room.zone.width, room.zone.height), 24, Path.Combine(dir, "room_" + room.id + ".png") });
        render.Invoke(null, new object[] { cam, new Rect(-2f, -4f, 316f, 108f), 6, Path.Combine(dir, "overview.png") });
        Object.DestroyImmediate(cam.gameObject);
        EditorApplication.Exit(0);
    }

    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        int after = list.FindIndex(s => s.path.EndsWith("/Level2.unity"));
        if (after < 0) after = list.FindIndex(s => s.path.EndsWith("/Level1.unity"));
        list.Insert(after >= 0 ? after + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }


    static int bgIndex;

    static void RoomBackground(Room room)
    {
        var back = One("Backgrounds/V4/Wind_Background.png");
        var rect = room.zone;
        float s = Mathf.Max(rect.width / back.bounds.size.x, rect.height / back.bounds.size.y) * 1.02f;
        int order = -200 + bgIndex * 2;
        bgIndex++;
        var g = Go("Background", R(room.id), rect.center);
        g.transform.localScale = Vector3.one * s;
        var sr = Sr(g, back, "Background", order);
        float height = Mathf.InverseLerp(0f, 95f, rect.center.y);
        sr.color = Color.Lerp(new Color(0.78f, 0.8f, 0.86f), new Color(0.98f, 0.98f, 1f), height);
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

    static void SkyLighting()
    {
        foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (l.lightType == Light2D.LightType.Global) { l.intensity = 1f; l.color = new Color(1f, 0.98f, 0.97f); }
        LightAllSortingLayers();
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
        public const int MinX = -6, MinY = -6, MaxX = 316, MaxY = 106;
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
        L3Carves();
        var grid = new GameObject("Grid").AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);
        var g = new GameObject("Terrain");
        g.transform.SetParent(grid.transform, false);
        var terrain = g.AddComponent<Tilemap>();
        var tr = g.AddComponent<TilemapRenderer>();
        tr.sortingLayerName = "Terrain";
        tr.sortingOrder = 0;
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
                tiles.Add(ProjectSetup.TileAt(AutoTile(x, y)));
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

    static bool InsideAnyRoom(int x, int y)
    {
        foreach (var room in Rooms)
            if (room.zone.Contains(new Vector2Int(x, y))) return true;
        return false;
    }

    static int AutoTile(int x, int y)
    {
        bool u = map.Air(x, y + 1), d = map.Air(x, y - 1), l = map.Air(x - 1, y), r = map.Air(x + 1, y);
        const int TL = 0, T = 1, TR = 2, L = 12, C = 13, R = 14, BL = 24, B = 25, BR = 26, PL = 42, PM = 43, PR = 44;
        if (u && d) return l ? PL : r ? PR : PM;
        if (u) return l ? TL : r ? TR : T;
        if (d) return l ? BL : r ? BR : B;
        if (l) return L;
        if (r) return R;
        return C;
    }

    static readonly List<RectInt> secretCells = new List<RectInt>();
    static void SecretCells(int x0, int y0, int x1, int y1) => secretCells.Add(new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1));

    static void OpenSecretPassages()
    {
        foreach (var rc in secretCells) map.Carve(rc.xMin, rc.yMin, rc.xMax - 1, rc.yMax - 1);
    }

    static bool IsSecretCell(int x, int y)
    {
        foreach (var rc in secretCells) if (rc.Contains(new Vector2Int(x, y))) return true;
        return false;
    }

    static void L3Carves()
    {
        map.Fill(21, 1, 38, 6);
        map.Carve(39, 7, 40, 9);
        map.Fill(41, 1, 44, 6);
        map.Fill(41, 24, 44, 24);
        map.Fill(47, 28, 60, 28);
        map.Carve(61, 29, 62, 31);
        SecretCells(39, 25, 40, 27);
        map.Carve(71, 23, 76, 28);
        map.Carve(89, 23, 98, 28);
        map.Carve(107, 29, 108, 31);
        map.Fill(100, 29, 101, 31);
        map.Fill(127, 34, 131, 34);
        map.Carve(128, 43, 131, 44);
        map.Carve(137, 29, 138, 31);
        map.Fill(137, 50, 144, 50);
        map.Fill(117, 58, 137, 59);
        map.Fill(122, 67, 127, 68);
        map.Fill(141, 71, 144, 72);
        map.Fill(133, 78, 138, 79);
        map.Fill(117, 82, 120, 83);
        map.Carve(117, 89, 120, 90);
        map.Fill(129, 91, 133, 93);
        SecretCells(135, 91, 136, 93);
        map.Fill(149, 29, 152, 31);
        map.Fill(165, 29, 168, 31);
        map.Carve(171, 25, 176, 28);
        map.Carve(181, 29, 182, 31);
        map.Carve(187, 18, 216, 28);
        map.Carve(221, 29, 222, 31);
        map.Fill(228, 39, 232, 39);
        map.Fill(235, 52, 236, 52);
        map.Fill(233, 60, 236, 60);
        map.Carve(237, 61, 238, 63);
        SecretCells(221, 43, 222, 45);
        map.Carve(251, 61, 252, 63);
        map.Carve(287, 61, 288, 63);
        map.Fill(302, 61, 310, 66);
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
        Debug.Log(bad.Count == 0 ? "[Level3] Kiểm tra đặt đồ: không có gì lọt vào đất" : "[Level3] CẢNH BÁO đồ lọt vào đất: " + string.Join(" | ", bad));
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

    static GameObject Checkpoint(string room, float x, float floor)
    {
        var c = Place(P.checkpoint, R(room), new Vector2(x, floor), "Checkpoint " + room);
        c.AddComponent<MapMarker>().kind = MapMarker.Kind.Checkpoint;
        return c;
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

    static void Wood(Transform parent, Vector2 center, Vector2 size, Color color, int order)
    {
        var g = Go("Wood", parent, center);
        Sr(g, One("Props/Pixel.png"), "Props", order).color = color;
        g.transform.localScale = new Vector3(size.x / 0.25f, size.y / 0.25f, 1f);
    }

    static void Mace(string room, float pivotX, float pivotY, float phase, float postL, float postR, float floorY)
    {
        var parent = R(room);
        var wood = new Color(0.42f, 0.26f, 0.17f);
        var dark = new Color(0.24f, 0.14f, 0.1f);
        float beamY = pivotY + 0.3f;
        Wood(parent, new Vector2(postL, (floorY + beamY + 0.2f) * 0.5f), new Vector2(0.4f, beamY + 0.2f - floorY), wood, -4);
        Wood(parent, new Vector2(postR, (floorY + beamY + 0.2f) * 0.5f), new Vector2(0.4f, beamY + 0.2f - floorY), wood, -4);
        Wood(parent, new Vector2((postL + postR) * 0.5f, beamY), new Vector2(postR - postL + 0.6f, 0.45f), wood, -3);
        Wood(parent, new Vector2((postL + postR) * 0.5f, beamY - 0.24f), new Vector2(postR - postL + 0.6f, 0.08f), dark, -3);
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

    static GameObject Key(string room, Vector2 at)
    {
        var key = Go("Key (Gió)", R(room), at);
        var ksr = Sr(key, One("Props/Key.png"), "Props", 8);
        Box(key, new Vector2(0.9f, 0.9f), Vector2.zero, true);
        var kp = key.AddComponent<Pickup>();
        kp.kind = PickupKind.Key;
        kp.index = 2;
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
            new Color(0.75f, 0.68f, 0.72f, 0.85f), 1.6f, "FallingDust");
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
    }

    static SpriteRenderer Lamp(Transform parent, Vector2 local)
    {
        var g = Child("Lamp", parent, local);
        g.transform.localScale = Vector3.one * 1.6f;
        return Sr(g, One("Props/Pixel.png"), "Props", 6);
    }


    static void Cushion(string room)
    {
        var rr = Rooms.First(x => x.id == room).r;
        var g = Go("FallCushion", R(room), rr.center);
        Box(g, new Vector2(rr.width - 2f, rr.height - 2f), Vector2.zero, true);
        g.AddComponent<FallCushion>();
    }

    static WindCycle UpFan(string room, float x, float floor, float height, bool cycle, float onTime = 2f, float offTime = 2f, float delay = 0f)
    {
        const float width = 1.8f;
        var g = Go(cycle ? "FanUpdraft (theo nhịp)" : "Updraft", R(room), new Vector2(x, floor));
        var still = One("Props/Mech/Common_Mechanisms/WindFanStill.png");
        var spin = One("Props/Mech/Common_Mechanisms/WindFanSpin.png");
        const float fs = 0.42f;
        var fanArt = ArtRect(still);
        var fan = Child("Fan", g.transform, new Vector2(-fanArt.center.x * fs, 0.4f - fanArt.yMax * fs));
        fan.transform.localScale = Vector3.one * fs;
        var fsr = Sr(fan, still, "Terrain", -1);

        var wind = Child("Wind", g.transform, Vector2.zero);
        var colSprite = One("FX/Wind/WindColumn_00.png");
        var colArt = ArtRect(colSprite);
        float colScale = width / colArt.width;
        var col = Child("Column", wind.transform, new Vector2(-colArt.center.x * colScale, height * 0.5f + 0.2f));
        col.transform.localScale = new Vector3(colScale, 1f, 1f);
        var csr = Sr(col, colSprite, "Effects", -1);
        csr.drawMode = SpriteDrawMode.Tiled;
        csr.size = new Vector2(colSprite.bounds.size.x, height);
        csr.color = new Color(0.85f, 1f, 0.97f, 0.75f);
        var zone = Child("Zone", wind.transform, new Vector2(0f, height * 0.5f));
        Box(zone, new Vector2(width, height), Vector2.zero, true);
        var wz = zone.AddComponent<WindZone>();
        wz.breaksFall = true;
        wz.lift = 45f;
        wz.maxRise = 7f;
        var dust = Bubbles(wind.transform, new Vector2(x, floor + 0.4f), width * 0.8f, floor + height, new Color(1f, 1f, 1f, 0.9f), 9f, "WindWisps");
        dust.riseSpeed = 6f;
        dust.lifetime = height / 6f;
        dust.scale = 0.6f;
        dust.sortingLayer = "Effects";

        var wc = g.AddComponent<WindCycle>();
        wc.wind = wind;
        wc.fan = fsr;
        wc.still = still;
        wc.spin = spin;
        wc.alwaysOn = !cycle;
        wc.warn = 0.8f;
        wc.onTime = onTime;
        wc.offTime = offTime;
        wc.startDelay = delay;
        if (cycle)
        {
            var warn = Bubbles(g.transform, new Vector2(x, floor + 0.4f), width * 0.6f, floor + 1.6f, new Color(1f, 1f, 1f, 0.7f), 5f, "WarnPuffs");
            warn.riseSpeed = 2.5f;
            warn.lifetime = 0.5f;
            warn.scale = 0.45f;
            warn.sortingLayer = "Effects";
            wc.warnFx = warn.gameObject;
            warn.gameObject.SetActive(false);
            wc.shakeTarget = fan.transform;
        }
        return wc;
    }

    static WindCycle Blower(string room, float x, float floor, float dir, float x0, float x1, float y0, float y1,
        float push = 5.5f, float onTime = 1.8f, float offTime = 2.4f, float delay = 0f, float scale = 0.6f, bool sock = true)
    {
        var g = Go("Blower " + (dir < 0f ? "←" : "→"), R(room), new Vector2(x, floor));
        var s = One("Props/Mech/Expansion/Wind_Vent.png");
        var art = ArtRect(s);
        var vis = Child("Vent", g.transform, new Vector2(-art.center.x * scale * (dir < 0f ? -1f : 1f), -art.yMin * scale));
        vis.transform.localScale = Vector3.one * scale;
        var vsr = Sr(vis, s, "Props", 3);
        vsr.flipX = dir < 0f;
        var body = Child("Body", g.transform, new Vector2(0f, art.height * scale * 0.5f));
        body.layer = Layer("Ground");
        Box(body, new Vector2(art.width * scale * 0.9f, art.height * scale), Vector2.zero, false);

        var wind = Child("Wind", g.transform, Vector2.zero);
        var zone = Go("Zone", wind.transform, new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f));
        Box(zone, new Vector2(x1 - x0, y1 - y0), Vector2.zero, true);
        zone.AddComponent<SideWind>().push = push * dir;
        var px = One("Props/Pixel.png");
        var band = Child("WindBand", zone.transform, Vector2.zero);
        Sr(band, px, "Effects", -2).color = new Color(0.85f, 1f, 1f, 0.16f);
        band.transform.localScale = new Vector3((x1 - x0) / px.bounds.size.x, (y1 - y0) / px.bounds.size.y, 1f);
        var gs = zone.AddComponent<GustStreaks>();
        gs.frames = Seq("FX/Wind/GustStreak_", 4);
        gs.size = new Vector2(x1 - x0, y1 - y0);
        gs.direction = dir;
        gs.speed = 14f;
        gs.rate = (x1 - x0) * (y1 - y0) * 0.3f;
        gs.scale = 0.5f;
        gs.color = new Color(1f, 1f, 1f, 0.9f);

        var warn = Go("WarnPuffs", g.transform, new Vector2(x + dir * art.width * scale * 0.5f, floor + art.height * scale * 0.55f));
        var wgs = warn.AddComponent<GustStreaks>();
        wgs.frames = gs.frames;
        wgs.size = new Vector2(1.6f, 0.6f);
        wgs.direction = dir;
        wgs.speed = 5f;
        wgs.rate = 6f;
        wgs.scale = 0.3f;
        warn.SetActive(false);

        if (sock)
        {
        var sockS = One("Props/Mech/Expansion/Wind_Windsock.png");
        var sockArt = ArtRect(sockS);
        var sockGo = Go("Windsock", R(room), new Vector2(x - dir * (art.width * scale * 0.5f + 0.5f), floor - sockArt.yMin * 0.5f));
        sockGo.transform.localScale = Vector3.one * 0.5f;
        Sr(sockGo, sockS, "Props", -2).flipX = dir < 0f;
        }

        var wc = g.AddComponent<WindCycle>();
        wc.wind = wind;
        wc.warnFx = warn;
        wc.shakeTarget = vis.transform;
        wc.warn = 0.8f;
        wc.onTime = onTime;
        wc.offTime = offTime;
        wc.startDelay = delay;
        return wc;
    }

    static GameObject FloatPlatform(string room, float cx, float surface, Vector2 axis, float amplitude, float speed, float w = 3f)
    {
        var g = Go("FloatPlatform", R(room), new Vector2(cx, surface));
        g.layer = Layer("Ground");
        var col = Box(g, new Vector2(w, 0.5f), new Vector2(0f, -0.25f), false);
        col.usedByEffector = true;
        var eff = g.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 160f;
        var rb = Body(g, RigidbodyType2D.Kinematic, 0f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var s = One("Props/Mech/Expansion/Wind_Platform.png");
        var art = ArtRect(s);
        float sc = (w + 0.3f) / art.width;
        var vis = Child("Rock", g.transform, new Vector2(-art.center.x * sc, -art.yMax * sc + 0.08f));
        vis.transform.localScale = Vector3.one * sc;
        Sr(vis, s, "Terrain", 3);
        var mp = g.AddComponent<MovingPlatform>();
        mp.axis = axis;
        mp.amplitude = amplitude;
        mp.speed = speed;
        return g;
    }

    static PhasePlatform PhaseCloud(string room, float x0, float x1, float surface, float period, float solid, float offset)
    {
        float w = x1 - x0 + 1f;
        var g = Go("PhaseCloud", R(room), new Vector2(x0 + w * 0.5f, surface));
        g.layer = Layer("Ground");
        var col = Box(g, new Vector2(w, 0.5f), new Vector2(0f, -0.25f), false);
        var s = One("Props/Mech/Expansion/Wind_Platform.png");
        var art = ArtRect(s);
        float sc = (w + 0.2f) / art.width;
        var vis = Child("Cloud", g.transform, new Vector2(-art.center.x * sc, -art.yMax * sc + 0.08f));
        vis.transform.localScale = Vector3.one * sc;
        var sr = Sr(vis, s, "Terrain", 3);
        sr.color = new Color(0.82f, 0.95f, 1f);
        var pp = g.AddComponent<PhasePlatform>();
        pp.col = col;
        pp.renderers = new[] { sr };
        pp.period = period;
        pp.solidTime = solid;
        pp.offset = offset;
        return pp;
    }

    static StormCloud StormCloudTrap(string room, float x0, float x1, float cloudY, float floor, float rest, float offset, float speed = 1.6f)
    {
        var g = Go("StormCloud", R(room), new Vector2((x0 + x1) * 0.5f, cloudY));
        var cs = One("FX/Wind/StormCloud_00.png");
        var cart = ArtRect(cs);
        const float cscale = 1.2f;
        var cv = Child("Cloud", g.transform, new Vector2(-cart.center.x * cscale, -cart.center.y * cscale));
        cv.transform.localScale = Vector3.one * cscale;
        var csr = Sr(cv, cs, "Props", 6);
        csr.color = new Color(0.85f, 0.85f, 0.95f);
        float top = cloudY - 0.4f;
        float len = top - floor;
        var px = One("Props/Pixel.png");
        var beam = Child("WarnBeam", g.transform, new Vector2(0f, -0.4f - len * 0.5f));
        var bsr = Sr(beam, px, "Effects", -3);
        bsr.color = new Color(1f, 0.95f, 0.6f, 0.2f);
        beam.transform.localScale = new Vector3(1.1f / px.bounds.size.x, len / px.bounds.size.y, 1f);
        var frames = Seq("FX/Wind/Lightning_", 2);
        var bolt = Child("Bolt", g.transform, new Vector2(-0.03f, -0.4f - len * 0.5f));
        var lsr = Sr(bolt, frames[0], "Effects", 4);
        lsr.drawMode = SpriteDrawMode.Tiled;
        lsr.size = new Vector2(frames[0].bounds.size.x, len);
        var zone = Box(bolt, new Vector2(0.8f, len), Vector2.zero, true);
        var sc = g.AddComponent<StormCloud>();
        sc.cloud = csr;
        sc.warnBeam = bsr;
        sc.bolt = lsr;
        sc.zone = zone;
        sc.boltFrames = frames;
        sc.x0 = x0;
        sc.x1 = x1;
        sc.speed = speed;
        sc.rest = rest;
        sc.offset = offset;
        Body(g, RigidbodyType2D.Kinematic, 0f);
        return sc;
    }

    static void BladeFan(string room, Vector2 a, Vector2 b, float speed, float phase, float size = 1.1f)
    {
        var parent = R(room);
        var rail = Go("BladeRail", parent, (a + b) * 0.5f);
        var px = One("Props/Pixel.png");
        Sr(rail, px, "Props", -3).color = new Color(0.22f, 0.2f, 0.26f, 0.9f);
        float len = Vector2.Distance(a, b) + 0.4f;
        rail.transform.localScale = new Vector3(len / px.bounds.size.x, 0.12f / px.bounds.size.y, 1f);
        rail.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        foreach (var end in new[] { a, b })
        {
            var cap = Go("RailCap", parent, end);
            Sr(cap, px, "Props", -2).color = new Color(0.15f, 0.13f, 0.18f);
            cap.transform.localScale = new Vector3(0.3f / px.bounds.size.x, 0.3f / px.bounds.size.y, 1f);
        }
        var g = Go("BladeFan", parent, a);
        var spinS = One("Props/Mech/Common_Mechanisms/WindFanSpin.png");
        var vis = Child("Blade", g.transform, Vector2.zero);
        vis.transform.localScale = Vector3.one * (size / spinS.bounds.size.x);
        Sr(vis, spinS, "Props", 5).color = new Color(1f, 0.82f, 0.78f);
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = size * 0.4f;
        c.isTrigger = true;
        Body(g, RigidbodyType2D.Kinematic, 0f);
        g.AddComponent<Hazard>().damage = 1;
        var pm = g.AddComponent<PathMover>();
        pm.a = a;
        pm.b = b;
        pm.speed = speed;
        pm.phase = phase;
        pm.spinTarget = vis.transform;
        pm.spin = -720f;
    }

    static void Tornado(string room, float x0, float x1, float floor, float speed, float phase)
    {
        var g = Go("Tornado", R(room), new Vector2(x0, floor));
        var frames = Seq("FX/Wind/UpdraftWisp_", 4);
        var wisps = new List<SpriteRenderer>();
        for (int i = 0; i < 3; i++)
        {
            var w = Child("Wisp", g.transform, new Vector2(0f, 0.45f + i * 0.7f));
            w.transform.localScale = new Vector3(0.55f + i * 0.12f, 0.45f, 1f);
            var sr = Sr(w, frames[i % frames.Length], "Effects", 2 + i);
            sr.color = new Color(0.85f, 1f, 0.95f, 0.9f);
            Anim(w, "spin", Clip("spin", frames, 12f + i * 2f, true));
            wisps.Add(sr);
        }
        var dust = Bubbles(g.transform, new Vector2(x0, floor + 0.2f), 1.2f, floor + 2.4f, new Color(0.95f, 0.95f, 1f, 0.8f), 10f, "TornadoDust");
        dust.riseSpeed = 4f;
        dust.lifetime = 0.55f;
        dust.scale = 0.5f;
        dust.sortingLayer = "Effects";
        Box(g, new Vector2(1.1f, 2.2f), new Vector2(0f, 1.1f), true);
        Body(g, RigidbodyType2D.Kinematic, 0f);
        var th = g.AddComponent<TornadoHazard>();
        th.wisps = wisps.ToArray();
        var pm = g.AddComponent<PathMover>();
        pm.a = new Vector2(x0, floor);
        pm.b = new Vector2(x1, floor);
        pm.speed = speed;
        pm.phase = phase;
    }

    static void CloudAbyss(string room, float x0, float x1, float bottom)
    {
        float w = x1 - x0 + 1f;
        var g = Go("CloudAbyss", R(room), new Vector2(x0 + w * 0.5f, bottom + 0.8f));
        Box(g, new Vector2(w - 0.2f, 1.2f), Vector2.zero, true);
        g.AddComponent<KillZone>();
        var px = One("Props/Pixel.png");
        void Band(float y, float h, float alpha, int order)
        {
            var b = Child("Cloud", g.transform, new Vector2(0f, y));
            Sr(b, px, "Foreground", order).color = new Color(0.94f, 0.97f, 1f, alpha);
            b.transform.localScale = new Vector3(w / px.bounds.size.x, h / px.bounds.size.y, 1f);
        }
        Band(-0.3f, 1.6f, 0.95f, -3);
        Band(0.75f, 0.6f, 0.6f, -4);
        Band(1.25f, 0.5f, 0.3f, -5);
        var mist = Bubbles(g.transform, new Vector2(x0 + w * 0.5f, bottom + 1.2f), w - 0.6f, bottom + 3f, new Color(1f, 1f, 1f, 0.75f), w * 0.5f, "CloudMist");
        mist.riseSpeed = 0.7f;
        mist.lifetime = 2.2f;
        mist.scale = 0.9f;
    }


    static void RoomA()
    {
        const string r = "A";
        Hint(r, 5f, 1f, 4f, "Vách Gió: leo lên đỉnh vách tìm Thủ Hộ Gió. Gió ở đây rất mạnh");
        Enemy(P.mushroom, r, 11f, 1f, 1.5f);
        UpFan(r, 18.5f, 1f, 10f, false);
        Hint(r, 15.5f, 1f, 1.5f, "LỖ GIÓ: đứng vào để gió nâng lên. Bệ đá này nhảy đôi cũng không tới");
        Enemy(P.fly, r, 27f, 10f, 2.5f);
        Enemy(P.fly, r, 34f, 11f, 2f);
        Enemy(P.mushroom, r, 31f, 7f, 1.5f);
        BladeFan(r, new Vector2(24f, 7.55f), new Vector2(36f, 7.55f), 2.4f, 0f);
        Coins(r, 7f, 1.6f, 13f, 1.6f, 18.5f, 6f, 18.5f, 9f, 24f, 7.6f, 28f, 7.6f, 36f, 7.6f);
    }

    static void RoomA2()
    {
        const string r = "A2";
        Hint(r, 42.5f, 7f, 2f, "Ván gỗ cao 3 ô: nhảy đôi (bấm nhảy lần nữa trên không). Rơi từ trên cao xuống sẽ MẤT TIM — rơi vào cột gió thì được đỡ");
        Planks(r, 47, 49, 10, 52, 54, 13, 57, 59, 16);
        PhaseCloud(r, 52, 54, 19f, 4f, 2.6f, 0f);
        Hint(r, 58f, 16f, 1.5f, "BỤC MÂY nhạt màu hiện rồi tan theo nhịp: nhấp nháy là sắp tan, bóng mờ là chỗ nó sẽ hiện lại");
        Planks(r, 46, 48, 22);
        UpFan(r, 56f, 1f, 16f, false);
        UpFan(r, 43f, 25f, 7f, true, 3f, 2f, 0.5f);
        Hint(r, 43f, 25f, 2f, "QUẠT THEO NHỊP: đứng yên = tắt · quay chậm, rung = sắp thổi · quay nhanh = đang thổi");
        Hint(r, 41.5f, 25f, 0.8f, "Khối ĐÁ TÍM NỨT bên trái là tường giả: chém hoặc ném bom để mở lối");
        SecretWall(r, new Vector2(40f, 26.5f), 2, 3, "Một hốc mây bí mật!");
        Enemy(P.fly, r, 52f, 24f, 2.5f);
        BladeFan(r, new Vector2(50.9f, 9f), new Vector2(50.9f, 15.5f), 1.8f, 0f);
        Coins(r, 48f, 10.6f, 53f, 13.6f, 58f, 16.6f, 53f, 19.6f, 47f, 22.6f, 42.5f, 25.6f, 52f, 29.6f, 57f, 29.6f);
    }

    static void RoomSA()
    {
        const string r = "SA";
        BladeFan(r, new Vector2(31.5f, 25.55f), new Vector2(37.5f, 25.55f), 2.2f, 0f);
        Chest(r, 29f, 25f, P.potion, P.coin, P.coin, P.coin);
        Coins(r, 31f, 25.6f, 36f, 25.6f, 37f, 25.6f);
    }

    static void RoomA3()
    {
        const string r = "A3";
        Hint(r, 66f, 29f, 2f, "Ống thổi gió: cờ gió chỉ hướng thổi. Ống rung, phụt gió nhỏ là sắp thổi — nhảy qua vực lúc gió nghỉ");
        CloudAbyss(r, 71, 76, 23f);
        Blower(r, 82f, 29f, -1f, 66f, 80.6f, 29f, 33.5f, 5.5f, 1.8f, 2.4f, 0.6f);
        Enemy(P.slime, r, 86f, 29f, 1.2f);
        StormCloudTrap(r, 78f, 87.5f, 34f, 29f, 2.2f, 0.4f);
        Hint(r, 77.5f, 29f, 1.2f, "MÂY GIÔNG: mây sẫm lại, cột sáng chiếu xuống là SÉT sắp đánh đúng chỗ đó — tránh ra ngay");
        CloudAbyss(r, 89, 98, 23f);
        PhaseCloud(r, 91, 93, 29f, 3.6f, 2.2f, 0f);
        PhaseCloud(r, 95, 97, 29f, 3.6f, 2.2f, 1.8f);
        Hint(r, 87.5f, 29f, 1.5f, "Hai bục mây tan lệch nhịp nhau: đứng bục này chờ bục kia hiện rồi nhảy sang");
        Enemy(P.orangeFly, r, 94f, 34f, 3f);
        Enemy(P.bomber, r, 100.5f, 32f, 0.4f);
        Enemy(P.goblin, r, 104.5f, 29f, 1.2f);
        Coins(r, 64f, 29.6f, 68f, 29.6f, 73.5f, 32f, 78f, 29.6f, 86.5f, 30.5f, 91f, 31f, 96f, 31f, 100.5f, 33.6f);
    }

    static Transform fromK, toShop;

    static void RoomJ()
    {
        const string r = "J";
        Checkpoint(r, 112.5f, 29f);
        Hint(r, 111f, 29f, 1.5f, "Ngã ba: ↑ Tháp gió tìm Chìa khóa · → Hành lang đá tìm Thủ Hộ Gió");
        fromK = Go("FromK", R(r), new Vector2(110.5f, 29f)).transform;

        var shop = Go("Shop", R(r), new Vector2(118.5f, 29f));
        shop.AddComponent<MapMarker>().kind = MapMarker.Kind.Shop;
        Sr(Child("Shelves", shop.transform, new Vector2(0f, 2f)), One("Props/Mech/Common_Interactions/ShopShelves.png"), "Props", -4);
        Sr(Child("Counter", shop.transform, new Vector2(0f, 1.5f)), One("Props/Mech/Common_Interactions/ShopCounter.png"), "Props", -2);
        Sr(Child("Awning", shop.transform, new Vector2(0f, 4.6f)), One("Props/Mech/Common_Interactions/ShopAwning.png"), "Props", -1);
        Box(shop, new Vector2(6f, 3f), new Vector2(0f, 1.5f), true);
        shop.AddComponent<Shop>();
        toShop = Go("ToShop", R(r), new Vector2(119.5f, 29f)).transform;

        Planks(r, 122, 124, 32);
        UpFan(r, 129.5f, 35f, 13f, false);
        Hint(r, 125f, 29f, 1.5f, "↑ Tháp gió: lên bệ đá, lỗ gió đưa thẳng lên tháp");

        var door = Go("ExitDoor", R(r), new Vector2(134f, 29f));
        door.AddComponent<MapMarker>().kind = MapMarker.Kind.Exit;
        var v = Child("Visual", door.transform, new Vector2(0f, 1.5f));
        var sr = Sr(v, One("Props/Mech/Common_Interactions/GateClosed.png"), "Props", 3);
        Box(door, new Vector2(2.6f, 3f), new Vector2(0f, 1.5f), true);
        var ed = door.AddComponent<ExitDoor>();
        ed.level = 2;
        ed.nextScene = "Level4";
        ed.sr = sr;
        ed.sigilLamp = Lamp(door.transform, new Vector2(-0.3f, 3.35f));
        ed.keyLamp = Lamp(door.transform, new Vector2(0.3f, 3.35f));
        Hint(r, 132f, 29f, 1f, "Cửa ra cần Ấn Gió và Chìa khóa. Bấm E trước cửa");
        Coins(r, 123f, 32.6f, 129.5f, 37f, 129.5f, 40f);
    }

    static void RoomK1()
    {
        const string r = "K1";
        FloatPlatform(r, 128f, 49f, Vector2.right, 4f, 2f);
        UpFan(r, 141.5f, 51f, 10f, true, 3f, 2f, 0f);
        Hint(r, 140.5f, 51f, 2f, "Quạt dưới chân: chờ quạt quay nhanh rồi mới đứng vào");
        UpFan(r, 119.5f, 60f, 10f, false);
        Hint(r, 128f, 60f, 3f, "Gờ đá rộng giữa tháp: trượt chân từ trên cao rơi xuống đây là mất tim — leo chắc từng bậc");
        FloatPlatform(r, 133f, 71f, Vector2.right, 4f, 2f);
        BladeFan(r, new Vector2(139.2f, 64f), new Vector2(139.2f, 77f), 2.2f, 0f);
        UpFan(r, 142.5f, 73f, 9f, true, 3f, 2f, 1f);
        FloatPlatform(r, 127f, 82f, Vector2.right, 4f, 2f);
        UpFan(r, 118.5f, 84f, 9f, true, 3f, 2f, 0.5f);
        Enemy(P.orangeFly, r, 130f, 64f, 3f);
        Enemy(P.orangeFly, r, 134f, 86f, 3f);
        Enemy(P.orangeFly, r, 124f, 76f, 3f);
        BladeFan(r, new Vector2(123f, 60.55f), new Vector2(134f, 60.55f), 2.2f, 0.3f);
        Coins(r, 124f, 45.6f, 128f, 50.6f, 140f, 51.6f, 141.5f, 56f, 125f, 60.6f, 119.5f, 65f, 125f, 69.6f, 133f, 72.6f,
            142.5f, 77f, 135.5f, 80.6f, 127f, 83.6f, 118.5f, 88f);
    }

    static void RoomK2()
    {
        const string r = "K2";
        var ped = Go("KeyPedestal", R(r), new Vector2(131f, 94f + 0.6f));
        ped.transform.localScale = Vector3.one * 0.6f;
        Sr(ped, One("Props/Mech/Common_Interactions/SigilPedestalOff.png"), "Props", 2);
        Key(r, new Vector2(131f, 95.1f));
        var portal = Go("Portal → J", R(r), new Vector2(124.5f, 91f));
        var pb = Bubbles(portal.transform, new Vector2(124.5f, 91.1f), 1.2f, 94.5f, new Color(0.85f, 1f, 0.95f, 0.95f), 7f, "PortalWisps");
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
        var trig = Go("KeyTrigger", R(r), new Vector2(131f, 95.5f));
        Box(trig, new Vector2(2f, 2f), Vector2.zero, true);
        var te = trig.AddComponent<TriggerEvent>();
        te.onEnter = new UnityEvent();
        UnityEventTools.AddBoolPersistentListener(te.onEnter, portal.SetActive, true);
        Hint(r, 126f, 91f, 2f, "Đỉnh tháp! Chìa khóa trên trụ đá. Có gió lùa qua khối đá tím bên phải…");
        SecretWall(r, new Vector2(136f, 92.5f), 2, 3, "Tổ chim bí mật!");
        Coins(r, 122.5f, 91.6f, 126.5f, 91.6f);
    }

    static void RoomKS()
    {
        const string r = "KS";
        BladeFan(r, new Vector2(139f, 91.55f), new Vector2(143f, 91.55f), 2.6f, 0.3f);
        Chest(r, 145f, 91f, P.potion, P.coin, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 139f, 91.6f, 142f, 91.6f);
    }

    static void RoomB1()
    {
        const string r = "B1";
        Hint(r, 142f, 29f, 2f, "GOBLIN NÉM BOM: bom rơi xuống nằm nháy đỏ trong vòng tròn rồi mới nổ — lăn (L) hoặc chạy ra khỏi vòng");
        Enemy(P.bomber, r, 150.5f, 32f, 0.8f);
        Tornado(r, 154f, 163.5f, 29f, 2.2f, 0f);
        Hint(r, 153.5f, 29f, 1f, "LỐC XOÁY: chạm vào bị hất tung, mất tim. Nhảy đôi qua đầu nó");
        Enemy(P.goblin, r, 160f, 29f, 2.5f);
        Enemy(P.bomber, r, 166.5f, 32f, 0.8f);
        StormCloudTrap(r, 154f, 164f, 34f, 29f, 2.4f, 1.3f, 1.4f);
        CloudAbyss(r, 171, 176, 25f);
        PhaseCloud(r, 171, 172, 29f, 3.2f, 2f, 0f);
        PhaseCloud(r, 175, 176, 29f, 3.2f, 2f, 1.6f);
        Enemy(P.mushroom, r, 176f, 29f, 2f);
        Vase(r, 179.5f, 29f, P.potion);
        Coins(r, 144f, 29.6f, 147f, 29.6f, 150.5f, 33.6f, 153.5f, 29.6f, 158f, 29.6f, 162f, 29.6f, 166.5f, 33.6f, 169.5f, 29.6f, 173.5f, 31f);
    }

    static void RoomB2()
    {
        const string r = "B2";
        Plank(R(r), 187, 211, 29f, false, "Bridge");
        PhaseCloud(r, 212, 214, 29f, 3.2f, 2.2f, 0f);
        Plank(R(r), 215, 216, 29f, false, "Bridge");
        CloudAbyss(r, 187, 216, 18f);
        BladeFan(r, new Vector2(190.5f, 29.55f), new Vector2(198.5f, 29.55f), 3f, 0f);
        BladeFan(r, new Vector2(203.5f, 29.55f), new Vector2(211f, 29.55f), 3.2f, 0.5f);
        Hint(r, 185f, 29f, 2f, "Cầu treo: cánh quạt gai chạy trên ray dọc cầu — nhảy qua · khoảng giữa hai ray là chỗ đứng chờ an toàn");
        Enemy(P.orangeFly, r, 200f, 35f, 3f);
        Enemy(P.orangeFly, r, 213f, 35f, 3f);
        StormCloudTrap(r, 194f, 208f, 34f, 29f, 2.6f, 0.8f, 1.8f);
        Blower(r, 219f, 29f, -1f, 187f, 217.6f, 29f, 32.5f, 5.5f, 1.6f, 3f, 1.2f, 0.6f, false);
        Hint(r, 218f, 29f, 1.5f, "Ống thổi cuối cầu đẩy ngược về phía cánh quạt gai — qua cầu lúc gió nghỉ");
        Coins(r, 188f, 29.6f, 190f, 29.6f, 192f, 29.6f, 200f, 29.6f, 202f, 29.6f, 204f, 29.6f, 213f, 30f, 215.5f, 29.6f);
    }

    static void RoomHB()
    {
        const string r = "HB";
        BladeFan(r, new Vector2(210f, 43.55f), new Vector2(217f, 43.55f), 2.6f, 0f);
        Chest(r, 208.5f, 43f, P.potion, P.potion, P.coin, P.coin, P.coin);
        Coins(r, 210f, 43.6f, 215f, 43.6f, 218f, 43.6f);
    }

    static void RoomBT()
    {
        const string r = "BT";
        UpFan(r, 234.5f, 29f, 12f, false);
        Planks(r, 223, 225, 43);
        Hint(r, 224f, 43f, 1.5f, "Bên trái có khối đá tím nứt… phía sau hình như rỗng");
        SecretWall(r, new Vector2(222f, 44.5f), 2, 3, "Lối bí mật: Hốc gió!");
        PhaseCloud(r, 228, 230, 46f, 3.6f, 2.4f, 0f);
        Planks(r, 232, 234, 49, 228, 230, 52, 232, 234, 55, 227, 229, 58);
        Blower(r, 235.7f, 53f, -1f, 225f, 235f, 53f, 57.2f, 4.5f, 1.8f, 2.4f, 0.3f, 0.5f, false);
        Hint(r, 229f, 52f, 1.5f, "Ống thổi bên phải: nhảy sang ván phải lúc gió NGHỈ");
        Enemy(P.orangeFly, r, 229f, 63f, 2.5f);
        BladeFan(r, new Vector2(228.5f, 40.55f), new Vector2(232.5f, 40.55f), 1.6f, 0f);
        Coins(r, 230f, 40.6f, 224f, 43.6f, 229f, 46.6f, 233f, 49.6f, 229f, 52.6f, 233f, 55.6f, 228f, 58.6f, 234.5f, 61.6f);
    }

    static void RoomB3()
    {
        const string r = "B3";
        Checkpoint(r, 243f, 61f);
        Vase(r, 248.5f, 61f, P.coin, P.potion);
        Hint(r, 245.5f, 61f, 1.5f, "Thủ Hộ Gió ở phía trước. Nghỉ ở chuông (E) trước khi vào");
    }

    static void RoomBA()
    {
        const string r = "BA";
        var boss = Place(P.windBoss, R(r), new Vector2(270f, 67.5f), "Thủ Hộ Gió");
        var gust = boss.GetComponent<BossGust>();
        gust.floorY = 61f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(gust);
        var summon = boss.GetComponent<BossSummon>();
        summon.spawnPoints = new[] { Go("SummonPoint", R(r), new Vector2(258f, 71f)).transform, Go("SummonPoint", R(r), new Vector2(282f, 71f)).transform };
        PrefabUtility.RecordPrefabInstancePropertyModifications(summon);

        Planks(r, 258, 261, 64, 278, 281, 64);

        var gate = ChainGateVisual(R(r), new Vector2(252.5f, 65.5f), 1, 3, "Gate");
        var gt = gate.AddComponent<LeverTarget>();
        gt.offset = new Vector2(0f, -3f);
        gt.speed = 10f;
        var eastBlock = ChainGateVisual(R(r), new Vector2(287.5f, 62.5f), 1, 3, "EastSeal");

        var sigil = Go("Sigil (Ấn Gió)", R(r), new Vector2(270f, 61.8f));
        var ss = Child("Visual", sigil.transform, Vector2.zero);
        ss.transform.localScale = Vector3.one * 0.75f;
        Sr(ss, One("Props/Sigils/Seed_Wind.png"), "Props", 8);
        ss.AddComponent<Bob>();
        var sc = sigil.AddComponent<CircleCollider2D>();
        sc.radius = 0.7f;
        sc.isTrigger = true;
        var sp = sigil.AddComponent<Pickup>();
        sp.kind = PickupKind.Sigil;
        sp.index = 2;

        var exitGate = Go("BossExitGate", R(r), new Vector2(284f, 61f));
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

        var arena = Go("Arena", R(r), new Vector2(270f, 68.5f));
        Box(arena, new Vector2(31f, 14f), Vector2.zero, true);
        arena.AddComponent<MapMarker>().kind = MapMarker.Kind.Boss;
        var ba = arena.AddComponent<BossArena>();
        ba.boss = boss.GetComponent<BossController>();
        ba.gates = new[] { gt };
        ba.reward = sigil;
        ba.enableOnDefeat = new[] { openGo };
        ba.disableOnDefeat = new[] { closedGo, eastBlock };
        ba.rewardCoins = 15;
        ba.introText = "Thủ Hộ Gió! Nó nháy rồi bổ nhào: nhảy qua · đánh khi nó sà thấp, hoặc đứng trên bục để chém khi nó bay cao";
    }

    static void RoomBX()
    {
        const string r = "BX";
        UpFan(r, 299.5f, 61f, 9f, true, 3f, 2f, 0f);
        Blower(r, 309f, 67f, -1f, 302f, 308f, 67f, 70f, 4.5f, 1.6f, 2.6f, 1f, 0.5f, false);
        Hint(r, 296f, 61f, 2f, "Bệ kho báu: quạt dưới chân đưa lên. Trên bệ có ống thổi — mở rương lúc gió nghỉ");
        Chest(r, 302.5f, 67f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin, P.coin, P.coin);
        Enemy(P.orangeFly, r, 294f, 68f, 3f);
        Enemy(P.orangeFly, r, 305f, 72f, 2f);
        Vase(r, 290.5f, 61f, P.coin, P.coin);
        Coins(r, 292f, 61.6f, 295f, 61.6f, 299.5f, 66f, 306f, 67.6f, 307.5f, 67.6f);
    }
}
