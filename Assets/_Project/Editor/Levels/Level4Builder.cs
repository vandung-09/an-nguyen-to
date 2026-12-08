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

public static class Level4Builder
{
    public const string ScenePath = "Assets/Scenes/Level4.unity";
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
        new Room("A", "Cửa hầm", 0, 70, 40, 16, viewBelow: 4),
        new Room("AS", "Hốc tro bí mật", 40, 77, 16, 10),
        new Room("SA", "Hầm than bí mật", 22, 54, 18, 12),
        new Room("A2", "Dốc tro", 40, 56, 40, 21),
        new Room("J", "Ngã ba", 80, 56, 40, 16),
        new Room("K1", "Đường lửa", 76, 14, 44, 42),
        new Room("K2", "Sảnh Goblin Giáp", 40, 14, 36, 18),
        new Room("KS", "Lò ngầm bí mật", 22, 14, 18, 12),
        new Room("B1", "Mạch dung nham", 120, 36, 52, 24),
        new Room("B2", "Cầu lửa", 172, 40, 36, 22),
        new Room("B3", "Ống khói", 208, 40, 16, 50),
        new Room("B4", "Phòng nghỉ", 224, 84, 14, 10),
        new Room("BA", "Đấu trường Lửa", 238, 84, 36, 16),
        new Room("BX", "Lò rèn", 274, 84, 22, 16),
    };

    static readonly string[] SecretRooms = { "AS", "SA", "KS" };

    static readonly Color SkyColor = new Color(0.12f, 0.06f, 0.06f);
    static readonly Color TerrainTint = new Color(0.7f, 0.5f, 0.5f);

    static PrefabSet P;
    static Transform levelRoot;
    static readonly Dictionary<string, Transform> roomRoots = new Dictionary<string, Transform>();

    [MenuItem("Tools/Game/6. Dựng Màn 4 (Hầm Nham)", priority = 6)]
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

        P = PrefabFactory.LoadExistingPlusLevel4();

        levelRoot = new GameObject("--- Level 4: Hầm Nham ---").transform;
        foreach (var room in Rooms)
        {
            var g = Go("Room_" + room.id + " " + room.title, levelRoot, Vector2.zero);
            roomRoots[room.id] = g.transform;
            var zone = Child("CameraZone", g.transform, room.zone.center);
            Box(zone, room.zone.size, Vector2.zero, true);
            var cz = zone.AddComponent<CameraZone>();
            cz.music = room.id == "B4" || room.id == "J" ? "bgm_rest" : "";
            cz.roomId = room.id;
            cz.roomName = room.title;
            cz.cave = true;
            cz.secret = SecretRooms.Contains(room.id);
            RoomBackground(room);
        }

        var cam = SetupCamera();
        BuildTerrain();
        OpenSecretPassages();
        RoomA(); RoomAS(); RoomSA(); RoomA2(); RoomJ(); RoomK1(); RoomK2(); RoomKS();
        RoomB1(); RoomB2(); RoomB3(); RoomB4(); RoomBA(); RoomBX();

        ValidatePlacements();
        CaveLighting();

        var player = Place(P.player, null, new Vector2(3f, 71f), "Player");
        var pcComp = player.GetComponent<PlayerController>();
        pcComp.killY = 4f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(pcComp);
        cam.GetComponent<CameraFollow>().target = player.transform;

        var hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Canvas HUD.prefab"));
        hud.name = "Canvas HUD";
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var info = new GameObject("LevelInfo").AddComponent<LevelInfo>();
        info.levelIndex = 3;
        info.label = "MÀN 4";
        info.levelName = "HẦM NHAM";
        info.displayName = "Màn 4 · Hầm Nham";
        info.completeTitle = "Lửa đã được thuần phục";
        info.nextNote = "Hẹn gặp lại ở Màn 5 · Cội Nguồn";
        var music = new GameObject("Music").AddComponent<MusicPlayer>();
        Level1Patch.PatchExitDoor();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level4] Đã dựng xong " + ScenePath + ": " + Rooms.Length + " phòng, "
            + Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length + " quái, "
            + Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(l => l.openWithE) + " rương, "
            + Object.FindObjectsByType<LavaTide>(FindObjectsSortMode.None).Length + " hồ dung nham, "
            + Object.FindObjectsByType<LavaBall>(FindObjectsSortMode.None).Length + " cầu lửa nhảy, "
            + Object.FindObjectsByType<FireBar>(FindObjectsSortMode.None).Length + " thanh lửa xoay, "
            + Object.FindObjectsByType<HeatPlate>(FindObjectsSortMode.None).Length + " sàn nung, "
            + Object.FindObjectsByType<LavaFall>(FindObjectsSortMode.None).Length + " thác dung nham, "
            + Object.FindObjectsByType<CoolingValve>(FindObjectsSortMode.None).Count(v => v.linked == null) + " cổng nhiệt, "
            + Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(p => p.kind == PickupKind.Coin) + " xu.");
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
        string dir = ai >= 0 ? args[ai + 1] : Path.GetFullPath("Library/LevelShots4");
        Directory.CreateDirectory(dir);
        var cam = new GameObject("ShotCam").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyColor;
        foreach (var f in Object.FindObjectsByType<LavaFall>(FindObjectsSortMode.None)) f.column.SetActive(true);
        var render = typeof(LevelSnapshot).GetMethod("Render", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        foreach (var room in Rooms)
            render.Invoke(null, new object[] { cam, new Rect(room.zone.x, room.zone.y, room.zone.width, room.zone.height), 24, Path.Combine(dir, "room_" + room.id + ".png") });
        render.Invoke(null, new object[] { cam, new Rect(-2f, 8f, 300f, 94f), 6, Path.Combine(dir, "overview.png") });
        Object.DestroyImmediate(cam.gameObject);
        EditorApplication.Exit(0);
    }

    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        int after = list.FindIndex(s => s.path.EndsWith("/Level3.unity"));
        if (after < 0) after = list.FindIndex(s => s.path.EndsWith("/Level2.unity"));
        list.Insert(after >= 0 ? after + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }


    static int bgIndex;

    static void RoomBackground(Room room)
    {
        var back = One("Backgrounds/V4/Fire_Background.png");
        var rect = room.zone;
        float s = Mathf.Max(rect.width / back.bounds.size.x, rect.height / back.bounds.size.y) * 1.02f;
        int order = -200 + bgIndex * 2;
        bgIndex++;
        var g = Go("Background", R(room.id), rect.center);
        g.transform.localScale = Vector3.one * s;
        var sr = Sr(g, back, "Background", order);
        float depth = Mathf.InverseLerp(95f, 10f, rect.center.y);
        sr.color = Color.Lerp(new Color(0.8f, 0.68f, 0.66f), new Color(0.55f, 0.42f, 0.42f), depth);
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

    static void CaveLighting()
    {
        foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (l.lightType == Light2D.LightType.Global) { l.intensity = 0.72f; l.color = new Color(1f, 0.86f, 0.8f); }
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

    static readonly Color LavaGlow = new Color(1f, 0.55f, 0.25f);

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
        cam.transform.position = new Vector3(10f, 75f, -10f);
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
        public const int MinX = -4, MinY = 6, MaxX = 300, MaxY = 104;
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
        L4Carves();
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
        const int TL = 36, T = 37, TR = 38, L = 48, C = 49, R = 50, BL = 60, B = 61, BR = 62, PL = 36, PM = 37, PR = 38;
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

    static void L4Carves()
    {
        map.Carve(14, 66, 19, 70);
        map.Fill(16, 66, 17, 68);
        map.Carve(39, 71, 40, 73);
        map.Fill(36, 76, 38, 76);
        SecretCells(39, 77, 40, 79);
        SecretCells(30, 69, 31, 70);
        map.Carve(30, 65, 31, 68);
        map.Fill(41, 57, 52, 70);
        map.Fill(53, 57, 60, 66);
        map.Fill(61, 57, 68, 62);
        map.Fill(53, 73, 79, 76);
        map.Fill(61, 69, 79, 72);
        map.Carve(79, 57, 80, 59);
        map.Carve(97, 55, 99, 56);
        map.Carve(119, 57, 120, 59);
        map.Fill(77, 47, 112, 47);
        map.Fill(96, 44, 98, 46);
        map.Fill(109, 44, 111, 46);
        map.Fill(83, 38, 118, 38);
        map.Fill(77, 29, 112, 29);
        map.Fill(105, 15, 118, 17);
        map.Carve(84, 10, 102, 14);
        map.Fill(98, 10, 99, 14);
        map.Fill(92, 10, 93, 14);
        map.Fill(86, 10, 87, 14);
        map.Carve(75, 15, 76, 17);
        map.Fill(48, 15, 50, 17);
        map.Fill(65, 15, 67, 17);
        SecretCells(39, 15, 40, 17);
        map.Fill(121, 37, 125, 56);
        map.Fill(129, 37, 131, 52);
        map.Fill(135, 37, 137, 48);
        map.Fill(141, 37, 143, 44);
        map.Fill(147, 37, 149, 40);
        map.Fill(153, 37, 155, 43);
        map.Fill(159, 37, 161, 46);
        map.Fill(165, 37, 170, 49);
        map.Carve(171, 50, 172, 52);
        map.Fill(173, 41, 177, 49);
        map.Fill(178, 52, 201, 52);
        map.Fill(202, 41, 206, 52);
        map.Fill(189, 55, 189, 55);
        map.Fill(182, 58, 184, 60);
        map.Fill(193, 58, 195, 60);
        map.Fill(198, 55, 200, 55);
        map.Carve(207, 53, 208, 55);
        map.Fill(209, 41, 212, 52);
        map.Fill(218, 84, 222, 84);
        map.Carve(223, 85, 224, 87);
        map.Carve(237, 85, 238, 87);
        map.Carve(273, 85, 274, 87);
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
        Debug.Log(bad.Count == 0 ? "[Level4] Kiểm tra đặt đồ: không có gì lọt vào đất" : "[Level4] CẢNH BÁO đồ lọt vào đất: " + string.Join(" | ", bad));
    }


    static Transform R(string id) => roomRoots[id];

    static void Coins(string room, params float[] xy)
    {
        for (int i = 0; i + 1 < xy.Length; i += 2) Place(P.coin, R(room), new Vector2(xy[i], xy[i + 1]), "Coin");
    }

    static GameObject Enemy(GameObject prefab, string room, float x, float floor, float patrolRange, Transform parent = null)
    {
        var g = Place(prefab, parent != null ? parent : R(room), new Vector2(x, floor), prefab.name);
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
            Sr(p, One(s), "Terrain", 2).color = new Color(0.85f, 0.7f, 0.65f);
        }
        return g;
    }

    static void Planks(string room, params int[] x0x1s)
    {
        for (int i = 0; i + 2 < x0x1s.Length; i += 3) Plank(R(room), x0x1s[i], x0x1s[i + 1], x0x1s[i + 2], true, "Ledge");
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

    static GameObject Key(Transform parent, Vector2 at)
    {
        var key = Go("Key (Lửa)", parent, at);
        var ksr = Sr(key, One("Props/Key.png"), "Props", 8);
        Box(key, new Vector2(0.9f, 0.9f), Vector2.zero, true);
        var kp = key.AddComponent<Pickup>();
        kp.kind = PickupKind.Key;
        kp.index = 3;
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

    static Teleport Portal(string room, Vector2 at, Transform target, string prompt, bool active)
    {
        var portal = Go("Portal → " + prompt, R(room), at);
        var pb = Bubbles(portal.transform, new Vector2(at.x, at.y + 0.1f), 1.2f, at.y + 3.5f, new Color(1f, 0.7f, 0.4f, 0.95f), 7f, "PortalEmbers");
        pb.riseSpeed = 1.8f;
        pb.lifetime = 1.6f;
        pb.sortingLayer = "Effects";
        Box(portal, new Vector2(1.6f, 2f), new Vector2(0f, 1f), true);
        var tp = portal.AddComponent<Teleport>();
        tp.target = target;
        tp.fxPrefab = P.beamFx;
        tp.pressE = true;
        tp.prompt = prompt;
        PointLight(portal.transform, at + Vector2.up, new Color(1f, 0.7f, 0.45f), 3.5f, 0.8f);
        portal.SetActive(active);
        return tp;
    }


    static LavaTide Lava(string room, float x0, float x1, float bottom, float low, float high, float offset = 0f, Vector2? safe = null, float[] bubbleAt = null)
    {
        float w = x1 - x0;
        var g = Go("LavaTide", R(room), new Vector2((x0 + x1) * 0.5f, bottom));
        var px = One("Props/Pixel.png");
        var body = Child("Body", g.transform, Vector2.zero);
        Sr(body, px, "Terrain", -3).color = new Color(0.95f, 0.32f, 0.08f, 0.96f);
        body.transform.localScale = new Vector3(w / px.bounds.size.x, 1f, 1f);
        var surf = Child("Surface", g.transform, Vector2.zero);
        var band = Child("Glow", surf.transform, new Vector2(0f, -0.12f));
        Sr(band, px, "Terrain", -2).color = new Color(1f, 0.82f, 0.35f);
        band.transform.localScale = new Vector3(w / px.bounds.size.x, 0.25f / px.bounds.size.y, 1f);
        var bubbleA = One("FX/Fire/LavaBubble_00.png");
        var bubbleB = One("FX/Fire/LavaBubble_02.png");
        var art = ArtRect(bubbleA);
        var xs = new List<float>();
        if (bubbleAt != null) foreach (var bx in bubbleAt) xs.Add(bx - (x0 + x1) * 0.5f);
        else for (float x = -w * 0.5f + 1f; x < w * 0.5f - 0.5f; x += 2.6f) xs.Add(x);
        foreach (float x in xs)
        {
            float wx = (x0 + x1) * 0.5f + x;
            if (map.Solid(Mathf.FloorToInt(wx - 0.7f), Mathf.FloorToInt(low)) || map.Solid(Mathf.FloorToInt(wx + 0.7f), Mathf.FloorToInt(low))) continue;
            var b = Child("Bubble", surf.transform, new Vector2(x, -0.3f - art.yMin * 0.45f));
            b.transform.localScale = Vector3.one * 0.45f;
            Sr(b, bubbleA, "Terrain", -1);
            var a = Anim(b, "boil", Clip("boil", new[] { bubbleA, bubbleA, bubbleB, bubbleA }, 3f + (x % 3f + 3f) * 0.3f, true));
            a.randomStartFrame = true;
        }
        for (float x = -w * 0.5f + 3f; x < w * 0.5f; x += 7f)
            PointLight(surf.transform, Vector2.zero, LavaGlow, 5.5f, 1.1f).transform.localPosition = new Vector3(x, 0.6f, 0f);
        var zone = Child("Zone", g.transform, Vector2.zero);
        zone.AddComponent<BoxCollider2D>().isTrigger = true;
        var kin = zone.AddComponent<Rigidbody2D>();
        kin.bodyType = RigidbodyType2D.Kinematic;
        var lt = g.AddComponent<LavaTide>();
        zone.AddComponent<LavaZone>().lava = lt;
        lt.body = body.transform;
        lt.surface = surf.transform;
        lt.zone = zone.GetComponent<BoxCollider2D>();
        lt.bottomY = bottom;
        lt.lowY = low;
        lt.highY = high;
        lt.width = w;
        lt.offset = offset;
        var be = Bubbles(surf.transform, new Vector2((x0 + x1) * 0.5f, low), w - 0.6f, high + 0.5f, new Color(1f, 0.65f, 0.25f, 0.9f), w * 0.25f, "Embers");
        be.riseSpeed = 1.6f;
        be.lifetime = 1.2f;
        be.scale = 0.45f;
        be.sortingLayer = "Effects";
        lt.bubbles = be;
        if (safe.HasValue) lt.safePoint = Go("LavaSafePoint", R(room), safe.Value).transform;
        lt.Snap();
        return lt;
    }

    static void LavaBallTrap(string room, float x, LavaTide lava, float height, float interval, float offset)
    {
        var g = Go("LavaBall", R(room), new Vector2(x, lava.lowY));
        var ball = Child("Ball", g.transform, Vector2.zero);
        var frames = Seq("FX/Fire/FireProjectile_", 4);
        var art = ArtRect(frames[0]);
        var vis = Child("Visual", ball.transform, new Vector2(-(art.xMax - 0.3f) * 0.6f, -art.center.y * 0.6f));
        vis.transform.localScale = Vector3.one * 0.6f;
        var bsr = Sr(vis, frames[0], "Effects", 4);
        Anim(vis, "fly", Clip("fly", frames, 14f, true));
        var c = ball.AddComponent<CircleCollider2D>();
        c.radius = 0.35f;
        c.isTrigger = true;
        Body(ball, RigidbodyType2D.Kinematic, 0f);
        ball.AddComponent<Hazard>().damage = 1;
        PointLight(ball.transform, Vector2.zero, LavaGlow, 3f, 1f).transform.localPosition = Vector3.zero;
        var warn = Child("Warn", g.transform, Vector2.zero);
        warn.transform.localScale = Vector3.one * 0.55f;
        var wsr = Sr(warn, One("FX/Fire/LavaBubble_02.png"), "Effects", 3);
        var lb = g.AddComponent<LavaBall>();
        lb.ball = ball.transform;
        lb.ballSr = bsr;
        lb.warnSr = wsr;
        lb.warnFrames = new[] { One("FX/Fire/LavaBubble_00.png"), One("FX/Fire/LavaBubble_02.png") };
        lb.height = height;
        lb.interval = interval;
        lb.offset = offset;
        lb.lava = lava;
    }

    static void FireBarTrap(string room, Vector2 pivot, int balls, float speed, float startAngle, bool pivotBlock = true)
    {
        var g = Go("FireBar", R(room), pivot);
        if (pivotBlock)
        {
            var blk = Child("Pivot", g.transform, Vector2.zero);
            Sr(blk, One("Tiles/Fire/Fire_WallFill.png"), "Props", 4).color = new Color(0.75f, 0.6f, 0.6f);
        }
        var arm = Child("Arm", g.transform, Vector2.zero);
        Body(arm, RigidbodyType2D.Kinematic, 0f);
        var orb = Seq("FX/Fire/Fireball_", 2);
        for (int i = 0; i < balls; i++)
        {
            var b = Child("Fireball", arm.transform, new Vector2(0.85f + i * 0.8f, 0f));
            b.transform.localScale = Vector3.one * 0.75f;
            Sr(b, orb[0], "Effects", 3);
            var a = Anim(b, "burn", Clip("burn", orb, 10f, true));
            a.randomStartFrame = true;
            var c = b.AddComponent<CircleCollider2D>();
            c.radius = 0.36f;
            c.isTrigger = true;
            b.AddComponent<Hazard>().damage = 1;
        }
        PointLight(g.transform, pivot, LavaGlow, 2.5f + balls * 0.8f, 0.9f);
        var fb = g.AddComponent<FireBar>();
        fb.arm = arm.transform;
        fb.speed = speed;
        fb.startAngle = startAngle;
    }

    static void HeatPlates(string room, int x0, int x1, float floor)
    {
        int w = x1 - x0 + 1;
        var g = Go("HeatPlate", R(room), new Vector2(x0 + w * 0.5f, floor));
        var tile = One("FX/Fire/HeatPlate_00.png");
        var list = new List<SpriteRenderer>();
        for (int i = 0; i < w; i++)
        {
            var t = Child("Plate", g.transform, new Vector2(-w * 0.5f + 0.5f + i, -0.5f));
            var psr = Sr(t, tile, "Terrain", 2);
            psr.color = new Color(0.62f, 0.58f, 0.56f);
            list.Add(psr);
        }
        var px = One("Props/Pixel.png");
        foreach (float dx in new[] { -w * 0.5f, w * 0.5f })
        {
            var e = Child("Rim", g.transform, new Vector2(dx, -0.5f));
            Sr(e, px, "Terrain", 3).color = new Color(0.2f, 0.14f, 0.16f);
            e.transform.localScale = new Vector3(0.1f / px.bounds.size.x, 1f / px.bounds.size.y, 1f);
        }
        var hp = g.AddComponent<HeatPlate>();
        hp.tiles = list.ToArray();
        hp.size = new Vector2(w, 0.3f);
    }

    static LavaFall LavaFallTrap(string room, float x, float topY, float bottomY, float offset, float onTime = 1.6f, float offTime = 2.2f)
    {
        var g = Go("LavaFall", R(room), new Vector2(x, topY));
        var px = One("Props/Pixel.png");
        var slit = Child("Slit", g.transform, new Vector2(0f, -0.08f));
        Sr(slit, px, "Terrain", 4).color = new Color(1f, 0.55f, 0.2f);
        slit.transform.localScale = new Vector3(1.2f / px.bounds.size.x, 0.16f / px.bounds.size.y, 1f);
        float h = topY - bottomY;
        var col = Child("Column", g.transform, Vector2.zero);
        var body = Child("Lava", col.transform, new Vector2(0f, -h * 0.5f));
        Sr(body, px, "Effects", 1).color = new Color(1f, 0.42f, 0.1f, 0.95f);
        body.transform.localScale = new Vector3(0.9f / px.bounds.size.x, h / px.bounds.size.y, 1f);
        var core = Child("Core", col.transform, new Vector2(0f, -h * 0.5f));
        Sr(core, px, "Effects", 2).color = new Color(1f, 0.85f, 0.4f, 0.9f);
        core.transform.localScale = new Vector3(0.3f / px.bounds.size.x, h / px.bounds.size.y, 1f);
        var drops = Bubbles(col.transform, new Vector2(x, topY - 0.2f), 0.6f, bottomY, new Color(1f, 0.92f, 0.55f, 0.95f), 14f, "Flow");
        drops.riseSpeed = -9f;
        drops.lifetime = h / 9f;
        drops.scale = 0.5f;
        drops.sortingLayer = "Effects";
        drops.sortingOrder = 3;
        var splash = Child("Splash", col.transform, new Vector2(0f, -h + 0.3f));
        splash.transform.localScale = Vector3.one * 0.5f;
        Sr(splash, null, "Effects", 4);
        Anim(splash, "burst", Clip("burst", Seq("FX/Fire/EmberBurst_", 3), 14f, true));
        var zone = Child("Zone", col.transform, new Vector2(0f, -h * 0.5f));
        Box(zone, new Vector2(0.9f, h), Vector2.zero, true);
        Body(zone, RigidbodyType2D.Kinematic, 0f);
        zone.AddComponent<Hazard>().damage = 1;
        PointLight(col.transform, new Vector2(x, bottomY + h * 0.5f), LavaGlow, h * 0.6f + 2f, 1f);
        col.SetActive(false);
        var drip = Child("Drip", g.transform, Vector2.zero);
        var dsr = Sr(drip, px, "Effects", 3);
        dsr.color = new Color(1f, 0.6f, 0.2f);
        drip.transform.localScale = new Vector3(0.2f / px.bounds.size.x, 0.35f / px.bounds.size.y, 1f);
        var mark = Go("FloorMark", g.transform, new Vector2(x, bottomY + 0.07f));
        var msr = Sr(mark, px, "Effects", 2);
        msr.color = new Color(1f, 0.45f, 0.15f, 0.35f);
        mark.transform.localScale = new Vector3(1.4f / px.bounds.size.x, 0.14f / px.bounds.size.y, 1f);
        var lf = g.AddComponent<LavaFall>();
        lf.floorMark = msr;
        lf.column = col;
        lf.drip = dsr;
        lf.topY = topY;
        lf.bottomY = bottomY;
        lf.offset = offset;
        lf.onTime = onTime;
        lf.offTime = offTime;
        return lf;
    }

    static CoolingValve ValveGate(string room, float gateX, float floor, float valveX, float valve2X, float openTime)
    {
        var gate = Go("HeatGate", R(room), new Vector2(gateX, floor));
        gate.layer = Layer("Ground");
        var gs = One("Props/Mech/Expansion/Fire_HeatGate.png");
        var art = ArtRect(gs);
        float sc = 3.1f / art.height;
        var vis = Child("Gate", gate.transform, new Vector2(-art.center.x * sc, -art.yMin * sc));
        vis.transform.localScale = Vector3.one * sc;
        var gsr = Sr(vis, gs, "Props", 2);
        var blocker = Box(gate, new Vector2(1f, 3f), new Vector2(0f, 1.5f), false);
        PointLight(gate.transform, new Vector2(gateX, floor + 1.5f), LavaGlow, 3.5f, 0.9f);

        CoolingValve MakeValve(float x, CoolingValve master)
        {
            var v = Go(master == null ? "CoolingValve" : "CoolingValve (phụ)", R(room), new Vector2(x, floor));
            var vs = One("Props/Mech/Expansion/Fire_CoolingValve.png");
            var va = ArtRect(vs);
            const float s = 0.42f;
            var body = Child("Valve", v.transform, new Vector2(-va.center.x * s, -va.yMin * s));
            body.transform.localScale = Vector3.one * s;
            Sr(body, vs, "Props", 1);
            Box(v, new Vector2(1.8f, 2f), new Vector2(0f, 1f), true);
            var cv = v.AddComponent<CoolingValve>();
            cv.wheel = null;
            cv.openTime = openTime;
            var steam = Bubbles(v.transform, new Vector2(x, floor + 1.4f), 0.8f, floor + 4f, new Color(0.85f, 0.95f, 1f, 0.8f), 6f, "Steam");
            steam.riseSpeed = 2.2f;
            steam.lifetime = 1.2f;
            steam.sortingLayer = "Effects";
            cv.steam = steam;
            if (master == null)
            {
                cv.gateBlocker = blocker;
                cv.gateSr = gsr;
            }
            else cv.linked = master;
            return cv;
        }
        var main = MakeValve(valveX, null);
        if (!float.IsNaN(valve2X)) MakeValve(valve2X, main);
        return main;
    }


    static void RoomA()
    {
        const string r = "A";
        Hint(r, 5f, 71f, 4f, "Hầm Nham: dung nham ở khắp nơi. Chạm vào dung nham là mất tim");
        var pit = Lava(r, 14f, 20f, 66f, 67.4f, 68.2f, 0f, new Vector2(11.5f, 71f), new float[0]);
        LavaBallTrap(r, 15f, pit, 6.5f, 3f, 0f);
        LavaBallTrap(r, 19f, pit, 6.5f, 3f, 1.5f);
        Hint(r, 11.5f, 71f, 1.5f, "Hố rộng 6 ô: NHẢY ĐÔI qua. Dung nham sủi bùng là cầu lửa sắp vọt lên");
        Enemy(P.emberSlime, r, 26f, 71f, 2f);
        Enemy(P.emberSlime, r, 32f, 71f, 2f);
        Enemy(P.orangeFly, r, 20f, 76f, 3f);
        Enemy(P.emberSlime, r, 37f, 71f, 1f);
        Hint(r, 29f, 71f, 1.5f, "SLIME LỬA chết để lại vệt lửa — đừng đứng lên chỗ nó vừa chết");
        Planks(r, 32, 34, 74);
        Hint(r, 37f, 77f, 1f, "Khối ĐÁ TÍM NỨT bên phải: chém hoặc ném bom để mở");
        SecretWall(r, new Vector2(40f, 78.5f), 2, 3, "Hốc tro bí mật!");
        SecretWall(r, new Vector2(31f, 70f), 2, 2, "Sàn đá vỡ: lối xuống hầm bí mật!");
        Hint(r, 31f, 71f, 1.2f, "Sàn chỗ này là khối đá tím nứt… ném bom (K) xuống thử? Xuống giếng: bấm ↓ (S) để nhảy xuyên ván gỗ");
        Coins(r, 7f, 71.6f, 16.5f, 72.5f, 17.5f, 69.6f, 23f, 71.6f, 29f, 71.6f, 33f, 74.6f, 37f, 77.6f);
    }

    static void RoomAS()
    {
        const string r = "AS";
        FireBarTrap(r, new Vector2(47.5f, 80.5f), 3, 110f, 0f);
        Chest(r, 50.5f, 78f, P.potion, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 43f, 78.6f, 50f, 78.6f);
    }

    static void RoomSA()
    {
        const string r = "SA";
        Planks(r, 24, 27, 58);
        Planks(r, 28, 33, 61);
        Plank(R(r), 30, 31, 64f, true, "ShaftStep");
        Plank(R(r), 30, 31, 67f, true, "ShaftStep");
        Plank(R(r), 30, 31, 70f, true, "ShaftStep");
        HeatPlates(r, 31, 35, 55f);
        Chest(r, 37f, 55f, P.potion, P.coin, P.coin, P.coin);
        Coins(r, 25f, 58.6f, 27f, 55.6f, 33f, 55.6f);
        Hint(r, 25.5f, 55f, 1.5f, "Leo ván gỗ (mỗi bậc nhảy đôi) lên giếng để quay lại Cửa hầm");
    }

    static void RoomA2()
    {
        const string r = "A2";
        HeatPlates(r, 45, 50, 71f);
        Hint(r, 43f, 71f, 1.5f, "SÀN NUNG: đứng lâu là đỏ rực rồi bỏng. Cứ đi tiếp, đừng đứng yên");
        LavaFallTrap(r, 56.5f, 73f, 67f, 0f);
        Hint(r, 53.5f, 67f, 1f, "Thác dung nham: giọt rơi lách tách là sắp đổ. Chạy qua lúc ngừng");
        HeatPlates(r, 61, 64, 63f);
        LavaFallTrap(r, 66.5f, 69f, 63f, 1.6f);
        Enemy(P.orangeFly, r, 57f, 71f, 3f);
        Enemy(P.bomber, r, 51f, 71f, 0.6f);
        Enemy(P.emberSlime, r, 73.5f, 57f, 1.2f);
        ValveGate(r, 75.5f, 57f, 71f, 77.8f, 5f);
        Hint(r, 69f, 57f, 1.5f, "CỔNG NHIỆT đỏ rực CHẮN LỐI sang Ngã ba (chạm là bỏng). Đứng cạnh VAN LÀM MÁT bấm E → cổng nguội 5 giây → chạy qua ngay");
        Hint(r, 78.5f, 57f, 0.8f, "Quay lại Dốc tro: vặn van bên này (E) để cổng nguội");
        Coins(r, 44f, 71.6f, 52f, 71.6f, 56.5f, 68.6f, 59f, 67.6f, 63f, 63.6f, 67.5f, 63.6f, 72.5f, 57.6f);
    }

    static Transform fromK, toShop;

    static void RoomJ()
    {
        const string r = "J";
        Checkpoint(r, 84f, 57f);
        Hint(r, 83f, 57f, 1.5f, "Ngã ba: ↓ lỗ sàn xuống Đường lửa tìm Chìa · → Mạch dung nham tìm Thủ Hộ Lửa");
        fromK = Go("FromK", R(r), new Vector2(86.5f, 57f)).transform;
        var shop = Go("Shop", R(r), new Vector2(90.5f, 57f));
        shop.AddComponent<MapMarker>().kind = MapMarker.Kind.Shop;
        Sr(Child("Shelves", shop.transform, new Vector2(0f, 2f)), One("Props/Mech/Common_Interactions/ShopShelves.png"), "Props", -4);
        Sr(Child("Counter", shop.transform, new Vector2(0f, 1.5f)), One("Props/Mech/Common_Interactions/ShopCounter.png"), "Props", -2);
        Sr(Child("Awning", shop.transform, new Vector2(0f, 4.6f)), One("Props/Mech/Common_Interactions/ShopAwning.png"), "Props", -1);
        Box(shop, new Vector2(6f, 3f), new Vector2(0f, 1.5f), true);
        shop.AddComponent<Shop>();
        toShop = Go("ToShop", R(r), new Vector2(91.5f, 57f)).transform;
        PointLight(R(r), new Vector2(90.5f, 61f), new Color(1f, 0.8f, 0.6f), 7f, 0.8f);
        Hint(r, 98f, 57f, 1f, "↓ Đường lửa (nhánh Chìa)");

        var door = Go("ExitDoor", R(r), new Vector2(112.5f, 57f));
        door.AddComponent<MapMarker>().kind = MapMarker.Kind.Exit;
        var v = Child("Visual", door.transform, new Vector2(0f, 1.5f));
        var sr = Sr(v, One("Props/Mech/Common_Interactions/GateClosed.png"), "Props", 3);
        Box(door, new Vector2(2.6f, 3f), new Vector2(0f, 1.5f), true);
        var ed = door.AddComponent<ExitDoor>();
        ed.level = 3;
        ed.nextScene = "Level5";
        ed.sr = sr;
        ed.sigilLamp = Lamp(door.transform, new Vector2(-0.3f, 3.35f));
        ed.keyLamp = Lamp(door.transform, new Vector2(0.3f, 3.35f));
        Hint(r, 110f, 57f, 1f, "Cửa ra cần Ấn Lửa và Chìa khóa. Bấm E trước cửa");
        Coins(r, 95f, 57.6f, 104f, 57.6f, 116f, 57.6f);
    }

    static void RoomK1()
    {
        const string r = "K1";
        HeatPlates(r, 101, 104, 48f);
        FireBarTrap(r, new Vector2(108.5f, 51f), 3, 120f, 0f);
        Hint(r, 99f, 48f, 1.5f, "THANH LỬA XOAY: canh lúc thanh quay lên trên rồi chạy qua dưới trục");
        LavaFallTrap(r, 110.5f, 44f, 39f, 0f);
        Enemy(P.emberSlime, r, 104f, 39f, 2f);
        LavaFallTrap(r, 97.5f, 44f, 39f, 1.5f);
        HeatPlates(r, 86, 89, 39f);
        FireBarTrap(r, new Vector2(88.5f, 33f), 3, 120f, 90f);
        HeatPlates(r, 94, 97, 30f);
        FireBarTrap(r, new Vector2(102.5f, 33f), 3, -120f, 270f);
        Enemy(P.orangeFly, r, 105f, 35f, 3f);
        Enemy(P.orangeFly, r, 95f, 52f, 3f);
        Enemy(P.emberSlime, r, 98f, 30f, 2f);
        Plank(R(r), 114, 117, 24f, true, "Ledge");
        var pool = Lava(r, 84f, 103f, 10f, 12f, 14.6f, 0f, new Vector2(106f, 18f), new[] { 85f, 102f });
        LavaBallTrap(r, 96f, pool, 5.5f, 3.2f, 0f);
        LavaBallTrap(r, 90f, pool, 5.5f, 3.2f, 1.6f);
        Hint(r, 104f, 15f, 1.5f, "Hồ dung nham dâng theo nhịp: nhảy qua các đá bước, canh cầu lửa");
        Portal(r, new Vector2(116f, 18f), fromK, "Về Ngã ba", true);
        Hint(r, 112f, 18f, 1.5f, "Cổng đỏ: quay về Ngã ba bất cứ lúc nào");
        Hint(r, 80f, 15f, 1.5f, "← Sảnh Goblin Giáp: vào là cửa đóng sập, hạ hết 3 đợt quái");
        Coins(r, 90f, 48.6f, 106f, 48.6f, 115.5f, 42.5f, 112f, 39.6f, 101f, 39.6f, 92f, 39.6f, 80f, 33.5f, 91.5f, 30.6f,
            98f, 30.6f, 108f, 30.6f, 115.5f, 24.6f, 98.5f, 15.6f, 92.5f, 15.6f, 86.5f, 15.6f);
    }

    static void RoomK2()
    {
        const string r = "K2";
        var gate = ChainGateVisual(R(r), new Vector2(75.5f, 19.5f), 1, 3, "Gate K2");
        var gt = gate.AddComponent<LeverTarget>();
        gt.offset = new Vector2(0f, -3f);
        gt.speed = 10f;
        GameObject Wave(string name) { var w = Go(name, R(r), Vector2.zero); return w; }
        var w1 = Wave("Wave 1");
        Enemy(P.emberSlime, r, 55f, 15f, 3f, w1.transform);
        Enemy(P.emberSlime, r, 62f, 15f, 3f, w1.transform);
        var w2 = Wave("Wave 2");
        Enemy(P.bomber, r, 49f, 18f, 0.5f, w2.transform);
        Enemy(P.bomber, r, 66f, 18f, 0.5f, w2.transform);
        Enemy(P.emberSlime, r, 58f, 15f, 3f, w2.transform);
        var w3 = Wave("Wave 3");
        Enemy(P.armoredGoblin, r, 58f, 15f, 4f, w3.transform);
        w1.SetActive(false); w2.SetActive(false); w3.SetActive(false);

        var key = Key(R(r), new Vector2(58f, 16.2f));
        key.SetActive(false);
        var portal = Portal(r, new Vector2(44f, 15f), fromK, "Về Ngã ba", false);

        var room = Go("WaveRoom", R(r), Vector2.zero);
        var wr = room.AddComponent<WaveRoom>();
        wr.gates = new[] { gt };
        wr.waves = new[] { w1, w2, w3 };
        wr.reward = key;
        wr.keyIndex = 3;
        wr.onCleared = new UnityEvent();
        UnityEventTools.AddBoolPersistentListener(wr.onCleared, portal.gameObject.SetActive, true);
        var trig = Go("WaveTrigger", R(r), new Vector2(70f, 17f));
        Box(trig, new Vector2(2f, 4f), Vector2.zero, true);
        var te = trig.AddComponent<TriggerEvent>();
        te.onEnter = new UnityEvent();
        UnityEventTools.AddPersistentListener(te.onEnter, wr.Begin);
        Hint(r, 72.5f, 15f, 1f, "GOBLIN GIÁP không bị đẩy lùi, không bị ngắt đòn, chém mất 2 tim — đánh rồi lùi ra ngay");
        Hint(r, 43f, 15f, 1.5f, "Vách trái có khối đá tím nứt…");
        SecretWall(r, new Vector2(40f, 16.5f), 2, 3, "Lò ngầm bí mật!");
        PointLight(R(r), new Vector2(58f, 24f), new Color(1f, 0.7f, 0.5f), 12f, 0.7f);
        Coins(r, 49f, 18.6f, 66f, 18.6f, 58f, 18.5f);
    }

    static void RoomKS()
    {
        const string r = "KS";
        FireBarTrap(r, new Vector2(31.5f, 17.5f), 3, -100f, 0f);
        HeatPlates(r, 26, 28, 15f);
        Chest(r, 24.5f, 15f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 36f, 15.6f, 34f, 15.6f);
    }

    static void RoomB1()
    {
        const string r = "B1";
        var lava = Lava(r, 126f, 165f, 37f, 38.6f, 42.2f, 0f, new Vector2(123f, 57f), new[] { 127.5f, 133.5f, 145.5f, 157.5f, 163.5f });
        lava.lowTime = 3.4f; lava.warnTime = 1.2f; lava.riseTime = 1.2f; lava.highTime = 2.6f; lava.fallTime = 1.2f;
        LavaBallTrap(r, 139.5f, lava, 9f, 3.4f, 0.5f);
        LavaBallTrap(r, 151.5f, lava, 8f, 3.4f, 2.2f);
        Hint(r, 123f, 57f, 2f, "Dung nham DÂNG THEO NHỊP: sủi mạnh + đất rung là sắp dâng. Đảo thấp giữa hồ sẽ bị nhấn chìm — đứng đảo cao chờ rút");
        Enemy(P.orangeFly, r, 133f, 56f, 3f);
        Enemy(P.orangeFly, r, 157f, 56f, 3f);
        Enemy(P.orangeFly, r, 145f, 55f, 3f);
        Enemy(P.bomber, r, 160f, 47f, 0.3f);
        Coins(r, 123f, 57.6f, 130f, 53.6f, 136f, 49.6f, 142f, 45.6f, 148f, 41.6f, 154f, 44.6f, 160f, 48.6f, 167f, 50.6f);
    }

    static void RoomB2()
    {
        const string r = "B2";
        Lava(r, 177f, 202f, 41f, 43.5f, 44.3f, 0f);
        HeatPlates(r, 178, 181, 53f);
        LavaFallTrap(r, 183.5f, 58f, 53f, 0f);
        FireBarTrap(r, new Vector2(189.5f, 55.5f), 3, 110f, 0f);
        LavaFallTrap(r, 194.5f, 58f, 53f, 1.3f);
        HeatPlates(r, 196, 200, 53f);
        Enemy(P.bomber, r, 199f, 56f, 0.5f);
        Enemy(P.bomber, r, 204.5f, 53f, 0.6f);
        Hint(r, 175f, 50f, 1.5f, "Cầu lửa: sàn nung, thác dung nham, thanh lửa xoay và goblin ném bom cùng lúc — canh nhịp từng đoạn");
        Coins(r, 175f, 50.6f, 186.5f, 53.6f, 192f, 53.6f, 197f, 53.6f, 199f, 56.6f, 204f, 53.6f);
    }

    static void RoomB3()
    {
        const string r = "B3";
        var lava = Lava(r, 209f, 223f, 41f, 48f, 86f, 0f, new Vector2(210.5f, 53f));
        lava.chase = true;
        lava.chaseSpeed = 1.8f;
        lava.triggerY = 55f;
        lava.exitY = 85f;
        lava.triggerMinX = 208.5f;
        lava.triggerMaxX = 223.5f;
        Planks(r, 215, 220, 56, 210, 215, 59, 216, 221, 62, 210, 215, 65, 216, 221, 68, 210, 215, 71, 216, 221, 74, 210, 215, 77, 216, 221, 80, 210, 215, 83);
        Hint(r, 210.5f, 53f, 2f, "ỐNG KHÓI: leo lên là DUNG NHAM DÂNG ĐUỔI theo! Nhảy đôi liên tục, đừng dừng lại");
        Coins(r, 217.5f, 56.6f, 212.5f, 59.6f, 218.5f, 62.6f, 212.5f, 65.6f, 218.5f, 68.6f, 212.5f, 71.6f, 218.5f, 74.6f, 212.5f, 77.6f, 218.5f, 80.6f, 212.5f, 83.6f);
    }

    static void RoomB4()
    {
        const string r = "B4";
        Checkpoint(r, 228f, 85f);
        Vase(r, 234f, 85f, P.coin, P.potion);
        PointLight(R(r), new Vector2(230f, 89f), new Color(1f, 0.8f, 0.6f), 7f, 0.8f);
        Hint(r, 231f, 85f, 1.5f, "Thủ Hộ Lửa ở phía trước. Nghỉ ở chuông (E) trước khi vào");
    }

    static void RoomBA()
    {
        const string r = "BA";
        var boss = Place(P.fireBoss, R(r), new Vector2(262f, 85f), "Thủ Hộ Lửa");
        foreach (var fp in boss.GetComponents<BossFirePillars>())
        {
            fp.floorY = 85f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(fp);
        }
        var summon = boss.GetComponent<BossSummon>();
        summon.spawnPoints = new[] { Go("SummonPoint", R(r), new Vector2(244f, 86f)).transform, Go("SummonPoint", R(r), new Vector2(268f, 86f)).transform };
        PrefabUtility.RecordPrefabInstancePropertyModifications(summon);

        Planks(r, 244, 247, 88, 264, 267, 88);

        var gate = ChainGateVisual(R(r), new Vector2(238.5f, 89f), 1, 3, "Gate");
        var gt = gate.AddComponent<LeverTarget>();
        gt.offset = new Vector2(0f, -3f);
        gt.speed = 10f;
        var eastBlock = ChainGateVisual(R(r), new Vector2(273.5f, 86f), 1, 3, "EastSeal");

        var sigil = Go("Sigil (Ấn Lửa)", R(r), new Vector2(256f, 85.8f));
        var ss = Child("Visual", sigil.transform, Vector2.zero);
        ss.transform.localScale = Vector3.one * 0.75f;
        Sr(ss, One("Props/Sigils/Seed_Fire.png"), "Props", 8);
        ss.AddComponent<Bob>();
        var sc = sigil.AddComponent<CircleCollider2D>();
        sc.radius = 0.7f;
        sc.isTrigger = true;
        var sp = sigil.AddComponent<Pickup>();
        sp.kind = PickupKind.Sigil;
        sp.index = 3;

        var exitGate = Go("BossExitGate", R(r), new Vector2(270f, 85f));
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

        var arena = Go("Arena", R(r), new Vector2(256f, 91f));
        Box(arena, new Vector2(32f, 13f), Vector2.zero, true);
        arena.AddComponent<MapMarker>().kind = MapMarker.Kind.Boss;
        var ba = arena.AddComponent<BossArena>();
        ba.boss = boss.GetComponent<BossController>();
        ba.gates = new[] { gt };
        ba.reward = sigil;
        ba.enableOnDefeat = new[] { openGo };
        ba.disableOnDefeat = new[] { closedGo, eastBlock };
        ba.rewardCoins = 20;
        ba.introText = "Thủ Hộ Lửa! Nó cào chân rồi lao: nhảy lên ván cao né · nó đâm tường thì choáng — chém ngay";
        PointLight(R(r), new Vector2(256f, 93f), new Color(1f, 0.65f, 0.45f), 18f, 0.7f);
    }

    static void RoomBX()
    {
        const string r = "BX";
        ValveGate(r, 286.5f, 85f, 276.5f, 288.2f, 4.5f);
        HeatPlates(r, 278, 282, 85f);
        Hint(r, 276.5f, 85f, 1.5f, "Lò rèn: cổng nhiệt chỉ nguội 4,5 giây — vặn van rồi chạy thật nhanh");
        Enemy(P.armoredGoblin, r, 292f, 85f, 1f);
        Chest(r, 290.5f, 85f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 279f, 85.6f, 281f, 85.6f, 283.5f, 85.6f);
    }
}
