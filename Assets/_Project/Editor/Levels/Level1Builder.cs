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

public static class Level1Builder
{
    public const string ScenePath = "Assets/Scenes/Level1.unity";
    const string Template = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

    public static bool Decorations = false;

    struct Room
    {
        public string id, title;
        public RectInt r;
        public RectInt zone;
        public bool cave;
        public Room(string id, string title, int x, int y, int w, int h, bool cave = false, int viewBelow = 0)
        {
            this.id = id; this.title = title; r = new RectInt(x, y, w, h); this.cave = cave;
            zone = new RectInt(x, y - viewBelow, w, h + viewBelow);
        }
    }

    static readonly Room[] Rooms =
    {
        new Room("SA", "Hốc bí mật rêu", -14, 0, 14, 8, true),
        new Room("A1", "Bìa suối", 0, 0, 40, 14),
        new Room("SN", "Suối ngầm", 12, -18, 34, 17, true),
        new Room("A2", "Bãi tuần tra", 40, 0, 34, 14),
        new Room("AC", "Hầm bình", 48, -14, 22, 14, true),
        new Room("A3", "Lối rêu", 74, 0, 30, 14),
        new Room("KS", "Hốc dưới sàn mục", 84, -12, 20, 12, true),
        new Room("J", "Ngã ba", 104, 0, 34, 16),
        new Room("K1", "Hang suối", 104, -20, 46, 20, true),
        new Room("K2", "Giếng sâu", 150, -46, 20, 38, true),
        new Room("K3", "Hồ cống", 170, -46, 32, 16, true),
        new Room("HB", "Hốc cành cao", 96, 22, 14, 9),
        new Room("B1", "Rừng tán", 110, 16, 50, 16),
        new Room("B2", "Thác nước", 160, 16, 36, 20, viewBelow: 6),
        new Room("BT", "Tháp cây", 186, 36, 14, 24),
        new Room("B3", "Vách rêu", 196, 16, 40, 16, viewBelow: 3),
        new Room("B4", "Phòng nghỉ", 236, 16, 12, 10),
        new Room("BA", "Đấu trường Nước", 248, 16, 28, 14, viewBelow: 4),
    };

    public static IEnumerable<(string id, RectInt rect)> RoomRects() => Rooms.Select(r => (r.id, r.zone));

    static readonly Color SkyColor = new Color(203f / 255f * 0.75f, 145f / 255f * 0.9f, 128f / 255f);
    static readonly Color ForestTint = new Color(0.75f, 0.9f, 1f);

    static PrefabSet P;
    static Transform levelRoot;
    static readonly Dictionary<string, Transform> roomRoots = new Dictionary<string, Transform>();
    static System.Random rng;

    [MenuItem("Tools/Game/2. Dựng Màn 1 (Suối Rêu)", priority = 1)]
    public static void Build()
    {
        if (ProjectSetup.TileAt(13) == null || GameFont == null) ProjectSetup.Prepare();
        FxForge.EnsureAll();
        rng = new System.Random(7);
        roomRoots.Clear();

        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        EnsureFolder("Assets/Scenes");
        if (!AssetDatabase.CopyAsset(Template, ScenePath))
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single), ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        if (File.Exists(PrefabDir + "/WaterShot.prefab")) AssetDatabase.DeleteAsset(PrefabDir + "/WaterShot.prefab");
        P = PrefabFactory.BuildAll();

        levelRoot = new GameObject("--- Level 1: Suối Rêu ---").transform;
        foreach (var room in Rooms)
        {
            var g = Go("Room_" + room.id + " " + room.title, levelRoot, Vector2.zero);
            roomRoots[room.id] = g.transform;
            var zone = Child("CameraZone", g.transform, room.zone.center);
            Box(zone, room.zone.size, Vector2.zero, true);
            var cz = zone.AddComponent<CameraZone>();
            cz.music = room.cave ? "bgm_cave" : (room.id == "B4" || room.id == "BA") ? "bgm_rest" : "";
            cz.roomId = room.id;
            cz.roomName = room.title;
            cz.cave = room.cave;
            cz.secret = room.id == "SA" || room.id == "SN" || room.id == "KS" || room.id == "HB";
            RoomBackground(room);
        }

        var cam = SetupCamera();
        BuildTerrain();
        RoomSA(); RoomA1(); RoomSN(); RoomA2(); RoomAC(); RoomA3(); RoomKS(); RoomJ(); RoomHB();
        RoomK1(); RoomK2(); RoomK3(); RoomB1(); RoomB2(); RoomBT(); RoomB3(); RoomB4(); RoomBA();

        var player = Place(P.player, null, new Vector2(3f, 1f), "Player");
        cam.GetComponent<CameraFollow>().target = player.transform;
        HudBuilder.Build("MÀN 1", "SUỐI RÊU");
        new GameObject("Music").AddComponent<MusicPlayer>();
        Level1Patch.PatchScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("[Level1] Đã dựng xong " + ScenePath + ": " + Rooms.Length + " phòng, "
            + Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length + " quái, "
            + Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).Count(l => l.openWithE) + " rương, "
            + Object.FindObjectsByType<TrapSpikes>(FindObjectsSortMode.None).Length + " bẫy gai, "
            + Object.FindObjectsByType<Pendulum>(FindObjectsSortMode.None).Length + " chùy, "
            + Object.FindObjectsByType<CrumbleBlock>(FindObjectsSortMode.None).Length + " ô sàn mục, "
            + Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Count(p => p.kind == PickupKind.Coin) + " xu.");
    }

    public static void BuildFromCommandLine()
    {
        ProjectSetup.Prepare();
        Build();
    }

    static void AddToBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s.path == ScenePath || s.path.EndsWith("SampleScene.unity")) continue;
            list.Add(s);
        }
        int menuIndex = list.FindIndex(s => s.path.EndsWith("/MainMenu.unity"));
        list.Insert(menuIndex >= 0 ? menuIndex + 1 : 0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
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

    static void RoomBackground(Room room)
    {
        float shade = room.cave ? 0.72f : 1f;
        var sky = Go("Sky", R(room.id), room.zone.center);
        var ssr = Sr(sky, One("Props/Pixel.png"), "Background", -12);
        ssr.color = SkyColor * shade + new Color(0, 0, 0, 1f - shade);
        sky.transform.localScale = new Vector3(room.zone.width / 0.25f, room.zone.height / 0.25f, 1f);

        var forest = Go("Forest", R(room.id), new Vector2(room.r.center.x, room.r.yMin + 5f));
        var fsr = Sr(forest, One("Backgrounds/bg_0.png"), "Background", -10);
        fsr.drawMode = SpriteDrawMode.Tiled;
        fsr.tileMode = SpriteTileMode.Continuous;
        fsr.size = new Vector2(room.r.width, 10f);
        fsr.color = new Color(ForestTint.r * shade, ForestTint.g * shade, ForestTint.b * shade);
    }


    class Map
    {
        public const int MinX = -16, MinY = -50, MaxX = 280, MaxY = 64;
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

        map.Carve(-1, 1, 0, 3);
        map.Carve(10, 0, 11, 0); map.Carve(18, 0, 20, 0);
        map.Carve(27, -2, 30, 0);
        map.Fill(33, 1, 38, 3);
        map.Carve(39, 4, 40, 6);
        map.Fill(24, -8, 26, -6);
        map.Fill(40, -8, 44, -7);
        map.Carve(58, -1, 60, 0);
        map.Fill(62, 1, 68, 1);
        map.Carve(73, 1, 74, 3);
        map.Carve(81, 0, 83, 0);
        map.Carve(91, -1, 95, 0);
        map.Fill(99, 1, 102, 2);
        map.Carve(103, 3, 104, 5);
        map.Fill(98, -11, 102, -7);
        map.Carve(103, -6, 104, -4);
        map.Carve(109, -1, 113, 0);
        map.Carve(116, 15, 122, 16);
        map.Fill(105, -19, 116, -7);
        map.Fill(117, -19, 124, -9);
        map.Fill(125, -19, 132, -11);
        map.Fill(133, -19, 140, -13);
        map.Fill(141, -19, 148, -15);
        map.Carve(149, -14, 150, -12);
        map.Fill(151, -15, 155, -15);
        map.Fill(163, -19, 168, -19);
        map.Fill(151, -23, 156, -23);
        map.Fill(162, -27, 168, -27);
        map.Fill(151, -31, 156, -31);
        map.Fill(162, -35, 168, -35);
        map.Fill(151, -39, 155, -39);
        map.Fill(151, -45, 168, -43);
        map.Carve(169, -42, 170, -40);
        map.Fill(171, -45, 177, -43);
        map.Fill(188, -45, 189, -43);
        map.Fill(192, -45, 200, -40);
        map.Fill(111, 22, 114, 22);
        map.Carve(109, 23, 110, 25);
        map.Fill(125, 17, 129, 18);
        map.Fill(133, 17, 140, 18);
        map.Carve(149, 16, 152, 16);
        map.Fill(153, 17, 158, 18);
        map.Carve(159, 19, 160, 21);
        map.Fill(161, 17, 164, 18);
        map.Fill(173, 17, 175, 18);
        map.Carve(176, 11, 185, 16);
        map.Fill(186, 17, 188, 18);
        map.Carve(195, 17, 196, 19);
        map.Carve(189, 35, 193, 36);
        map.Fill(194, 54, 198, 54);
        map.Carve(217, 14, 224, 16);
        map.Fill(226, 17, 228, 19);
        map.Carve(235, 17, 236, 19);
        map.Carve(247, 17, 248, 19);

        var grid = new GameObject("Grid").AddComponent<Grid>();
        grid.cellSize = new Vector3(1f, 1f, 0f);
        var terrain = MakeTilemap(grid.transform, "Terrain", "Terrain", 0);
        terrain.gameObject.layer = Layer("Ground");

        var positions = new List<Vector3Int>();
        var tiles = new List<TileBase>();
        for (int x = Map.MinX; x <= Map.MaxX; x++)
            for (int y = Map.MinY; y <= Map.MaxY; y++)
            {
                if (!map.Solid(x, y)) continue;
                if (!map.NearAir(x, y, 3) && !InsideAnyRoom(x, y)) continue;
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
        return y < 0;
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
        var wall = StoneBlock(R(room), center, w, h, "CrackedWall", "Terrain", 4, "Tiles/Water/Water_CrackedFloor.png");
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
            Sr(g, One("Tiles/Water/Water_CrackedFloor.png"), "Terrain", 3);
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


    static void RoomSA()
    {
        const string r = "SA";
        CrackedWall(r, new Vector2(0.5f, 2.5f), 1, 3, "Một hốc bí mật sau vách rêu!");
        Chest(r, -11f, 1f, P.potion, P.coin, P.coin, P.coin);
        Coins(r, -9f, 1.6f, -8f, 1.6f, -7f, 1.6f, -5f, 2.6f, -4f, 2.6f);
    }

    static void RoomA1()
    {
        const string r = "A1";
        Hint(r, 3.5f, 1f, 5f, "A / D hoặc ← / → để chạy · Space để nhảy");
        Hint(r, 8.5f, 1f, 1.5f, "Nước độc xanh lục: rơi xuống là gục ngã! Giữ Space lâu để nhảy xa hơn");
        PoisonWater(r, 10f, 12f, 0f, 0.8f, true);
        PoisonWater(r, 18f, 21f, 0f, 0.8f, true);
        Hint(r, 25.5f, 1f, 1.2f, "Nước trong thì bơi được: rơi xuống suối ngầm, bấm Space để bơi lên");
        Hint(r, 31.5f, 1f, 1.5f, "Bấm Space lần nữa khi đang ở trên không để NHẢY ĐÔI");
        Coins(r, 6.5f, 1.6f, 8f, 1.6f, 11f, 3.2f, 15f, 1.6f, 19.5f, 3.4f, 23.5f, 1.6f, 29f, 2.6f, 34.5f, 4.6f, 36.5f, 4.6f, 32f, 5.6f);
    }

    static void RoomSN()
    {
        const string r = "SN";
        SwimWater(r, 13f, 45f, -17f, -8f, true);
        Plank(R(r), 28, 29, -2f, true, "Ledge");
        GeyserJet(r, 28.5f, -17f, 16.5f, 0f);
        Chest(r, 15.5f, -17f, P.potion, P.coin, P.coin, P.coin);
        Chest(r, 42.5f, -6f, P.coin, P.coin, P.coin);
        Spikes(r, 33, 35, -17f, 0.5f);
        Spikes(r, 19, 20, -17f, 1.4f);
        Urchin(r, new Vector2(37f, -16f), new Vector2(0f, 6.5f), 3.4f, 0f);
        Urchin(r, new Vector2(15.5f, -12.5f), new Vector2(6f, 0f), 4f, 0.5f);
        Hint(r, 16.5f, -17f, 2f, "Nhím biển trôi theo nhịp, chậm lại ở hai đầu: bơi qua lúc nó quay đầu");
        Coins(r, 18f, -15f, 20f, -12f, 22f, -16f, 31f, -14f, 37f, -11f, 39f, -16f, 25f, -4.4f);
        Hint(r, 25f, -5f, 2.5f, "Cột nước phun theo nhịp: đứng vào lúc phun để vọt lên A1");
    }

    static void RoomA2()
    {
        const string r = "A2";
        Hint(r, 43f, 1f, 1.5f, "J để đánh (bấm liên tiếp ra combo 3 đòn) · K ném bom · L hoặc Shift để lăn né");
        Hint(r, 52f, 1f, 1.5f, "Chém vỡ bình để lấy đồ · Q để uống thuốc (hồi 2 tim)");
        Hint(r, 56.5f, 1f, 1.2f, "Có hầm bên dưới… thử xuống xem");
        Enemy(P.slime, r, 48f, 1f, 3f);
        Enemy(P.worm, r, 65f, 2f, 2f);
        Enemy(P.slime, r, 71f, 1f, 1.5f);
        Vase(r, 44.5f, 1f, P.potion);
        Vase(r, 72.3f, 1f, P.coin, P.coin);
        Coins(r, 46f, 1.6f, 53f, 1.6f, 63f, 2.6f, 65f, 2.6f, 67f, 2.6f, 70f, 1.6f);
    }

    static void RoomAC()
    {
        const string r = "AC";
        Planks(r, 60, 62, -11, 56, 58, -9, 60, 62, -7, 56, 58, -5, 60, 62, -3, 57, 59, -1);
        Spikes(r, 54, 55, -13f, 0f);
        Chest(r, 50.5f, -13f, P.potion, P.coin, P.coin);
        Cannon(r, 49.4f, -11.3f, true, 0.5f, 3f);
        Hint(r, 62f, -13f, 1.5f, "Vòi nước bắn ngang tầm nhảy: chờ tia nước bay qua rồi mới nhảy qua gai");
        Enemy(P.mushroom, r, 65f, -13f, 2f);
        Vase(r, 67.5f, -13f, P.coin, P.coin);
        Coins(r, 55f, -12.4f, 57f, -8.4f, 61f, -6.4f, 57f, -4.4f, 61f, -2.4f);
    }

    static void RoomA3()
    {
        const string r = "A3";
        Hint(r, 78.5f, 1f, 1.2f, "Gai nhô theo nhịp: chờ gai thụt xuống rồi đi qua");
        Spikes(r, 81, 83, 0f, 0f);
        Enemy(P.slime, r, 86.5f, 1f, 1.5f);
        Spikes(r, 89, 90, 1f, 0.9f);
        Crumble(r, 91, 95, 0);
        Hint(r, 90.5f, 1f, 0.8f, "Sàn mục! Chạy nhanh qua, đứng lại là sụp");
        CrusherTrap(r, 97f, 13f, 1f, 0.6f);
        Hint(r, 85f, 1f, 1f, "Khối nghiền rung là sắp rơi: chạy qua lúc nó đang kéo lên");
        Chest(r, 101f, 3f, P.potion, P.coin);
        Coins(r, 77f, 1.6f, 82f, 2.8f, 85f, 1.6f, 93f, 2.2f, 97f, 1.6f);
    }

    static void RoomKS()
    {
        const string r = "KS";
        Planks(r, 93, 95, -9, 96, 97, -7);
        Spikes(r, 88, 89, -11f, 0.5f);
        Chest(r, 86.5f, -11f, P.potion, P.coin, P.coin, P.coin);
        Enemy(P.worm, r, 91.5f, -11f, 1.2f);
        Coins(r, 92f, -10.4f, 99f, -5.4f, 101f, -5.4f);
    }

    static Transform fromK, fromB;

    static void RoomJ()
    {
        const string r = "J";
        Planks(r, 109, 110, -4, 112, 113, -2, 109, 110, 0);
        Planks(r, 115, 117, 3, 119, 121, 5, 115, 117, 7, 119, 121, 9, 115, 117, 11, 119, 121, 13, 116, 118, 15);
        Checkpoint(r, 106.5f, 1f);
        Hint(r, 108f, 1f, 1.2f, "Ngã ba: ↓ Hang Suối tìm Chìa khóa · ↑ Rừng Tán tìm Thủ Hộ Nước");
        Hint(r, 131.5f, 1f, 1.5f, "Cửa ra cần Ấn Nước và Chìa khóa. Bấm E trước cửa");
        fromB = Go("FromB", R(r), new Vector2(130.5f, 1f)).transform;
        fromK = Go("FromK", R(r), new Vector2(132.5f, 1f)).transform;

        var shop = Go("Shop", R(r), new Vector2(126.5f, 1f));
        shop.AddComponent<MapMarker>().kind = MapMarker.Kind.Shop;
        Sr(Child("Shelves", shop.transform, new Vector2(0f, 2f)), One("Props/Mech/Common_Interactions/ShopShelves.png"), "Props", -4);
        Sr(Child("Counter", shop.transform, new Vector2(0f, 1.5f)), One("Props/Mech/Common_Interactions/ShopCounter.png"), "Props", -2);
        Sr(Child("Awning", shop.transform, new Vector2(0f, 4.6f)), One("Props/Mech/Common_Interactions/ShopAwning.png"), "Props", -1);
        Box(shop, new Vector2(6f, 3f), new Vector2(0f, 1.5f), true);
        shop.AddComponent<Shop>();

        var door = Go("ExitDoor", R(r), new Vector2(134.5f, 1f));
        door.AddComponent<MapMarker>().kind = MapMarker.Kind.Exit;
        var v = Child("Visual", door.transform, new Vector2(0f, 1.5f));
        var closed = Frames("Props/strange_door_closed_anim_strip_10.png");
        var opening = Frames("Props/strange_door_opening_anim_strip_14.png");
        var sr = Sr(v, closed[0], "Props", 3);
        var anim = Anim(v, "closed", Clip("closed", closed, 8f, true), Clip("open", opening, 14f, false));
        Box(door, new Vector2(2.4f, 3f), new Vector2(-0.4f, 1.5f), true);
        var ed = door.AddComponent<ExitDoor>();
        ed.level = 0;
        ed.nextScene = "Level2";
        ed.sr = sr;
        ed.anim = anim;
        ed.closedSprite = closed[0];
        ed.openSprite = opening[opening.Length - 1];
        ed.sigilLamp = Lamp(door.transform, new Vector2(-0.3f, 3.35f));
        ed.keyLamp = Lamp(door.transform, new Vector2(0.3f, 3.35f));
    }

    static SpriteRenderer Lamp(Transform parent, Vector2 local)
    {
        var g = Child("Lamp", parent, local);
        g.transform.localScale = Vector3.one * 1.6f;
        return Sr(g, One("Props/Pixel.png"), "Props", 6);
    }

    static void RoomK1()
    {
        const string r = "K1";
        Enemy(P.mushroom, r, 120.5f, -8f, 2.5f);
        Enemy(P.worm, r, 127f, -10f, 1.5f);
        Spikes(r, 130, 131, -10f, 0.3f);
        Enemy(P.mushroom, r, 136.5f, -12f, 2.5f);
        Enemy(P.slime, r, 145f, -14f, 2.5f);
        CrusherTrap(r, 121f, -1f, -8f, 0f);
        CrusherTrap(r, 137f, -1f, -12f, 1.1f);
        Stalactite(r, 114f, -1f);
        Stalactite(r, 129f, -1f);
        Hint(r, 111f, -6f, 1f, "Thạch nhũ rung là sắp rơi: chạy tiếp, đừng đứng lại");
        Coins(r, 113f, -5.4f, 115f, -5.4f, 121f, -7.4f, 130.5f, -8.2f, 137f, -11.4f, 146f, -13.4f);
    }

    static void RoomK2()
    {
        const string r = "K2";
        Hint(r, 153f, -14f, 1.5f, "Giếng Sâu: thả xuống từng tầng gờ · bục gỗ đứng được từ trên, nhảy xuyên lên được từ dưới");
        Planks(r, 158, 161, -16, 158, 160, -20, 158, 160, -24, 157, 159, -28, 158, 160, -32, 157, 159, -36, 157, 159, -40);
        Spikes(r, 164, 165, -18f, 0f);
        Chest(r, 167.5f, -18f, P.potion, P.coin, P.coin);
        Enemy(P.mushroom, r, 153.5f, -22f, 1.5f);
        Enemy(P.slime, r, 165f, -26f, 2f);
        Spikes(r, 153, 154, -30f, 1f);
        Enemy(P.worm, r, 164.5f, -34f, 2f);
        Chest(r, 167.5f, -34f, P.coin, P.coin, P.coin, P.coin);
        Enemy(P.goblin, r, 162f, -42f, 3f);
        Checkpoint(r, 153f, -42f);
        Cannon(r, 151.4f, -20.4f, true, 0f, 2.8f);
        Cannon(r, 151.4f, -36.4f, true, 1.4f, 2.8f);
        Coins(r, 159.5f, -15.4f, 152.5f, -21.4f, 159f, -23.4f, 163.5f, -25.4f, 152.5f, -29.4f, 159f, -31.4f, 152.5f, -37.4f, 166f, -41.4f);
    }

    static void RoomK3()
    {
        const string r = "K3";
        PoisonWater(r, 178f, 188f, -45f, -42.6f);
        PoisonWater(r, 190f, 192f, -45f, -42.6f);
        Hint(r, 176.5f, -42f, 1f, "Nước độc màu xanh lục: rơi xuống mất 1 tim. Tìm cách bắc lối qua hồ");
        Chest(r, 197f, -39f, P.potion, P.coin, P.coin, P.coin);
        Hint(r, 189f, -42f, 1.5f, "Bệ đá bên phải cao 3 ô: nhảy đôi để lên");

        var stones = new List<LeverTarget>();
        foreach (float cx in new[] { 180f, 183f, 186f })
        {
            var s = StoneBlock(R(r), new Vector2(cx, -44.5f), 2, 1, "FloatingStone", "Props", -3);
            Box(s, new Vector2(2f, 1f), Vector2.zero, false);
            Body(s, RigidbodyType2D.Kinematic, 0f);
            var lt = s.AddComponent<LeverTarget>();
            lt.offset = new Vector2(0f, 2f);
            lt.speed = 2.5f;
            stones.Add(lt);
        }

        var lever = Go("Lever", R(r), new Vector2(173.5f, -42f));
        var lv = Child("Visual", lever.transform, new Vector2(0f, 0.5f));
        var lsr = Sr(lv, One("Props/lever_turned_left.png"), "Props", 3);
        Box(lever, new Vector2(2f, 2f), new Vector2(0f, 1f), true);
        var lc = lever.AddComponent<Lever>();
        lc.sr = lsr;
        lc.offSprite = One("Props/lever_turned_left.png");
        lc.onSprite = One("Props/lever_turned_right.png");
        lc.targets = stones.ToArray();
        lc.oneShot = true;
        lc.persistent = true;
        lc.onMessage = "Ba bậc đá đã nổi lên khỏi mặt hồ!";
        Enemy(P.goblin, r, 176f, -42f, 1.2f);

        var key = Go("Key (Nước)", R(r), new Vector2(189f, -41.1f));
        var ksr = Sr(key, One("Props/Key.png"), "Props", 8);
        Box(key, new Vector2(0.9f, 0.9f), Vector2.zero, true);
        var kp = key.AddComponent<Pickup>();
        kp.kind = PickupKind.Key;
        kp.index = 0;
        kp.tintTarget = ksr;
        key.AddComponent<Bob>();

        var portal = Go("Portal → J", R(r), new Vector2(189f, -42f));
        var pb = Bubbles(portal.transform, new Vector2(189f, -41.9f), 1.2f, -38.5f, new Color(0.75f, 0.95f, 1f, 0.95f), 7f, "PortalBubbles");
        pb.riseSpeed = 1.8f;
        pb.lifetime = 1.8f;
        pb.sortingLayer = "Effects";
        Box(portal, new Vector2(2f, 2f), new Vector2(0f, 1f), true);
        var tp = portal.AddComponent<Teleport>();
        tp.target = fromK;
        tp.fxPrefab = P.beamFx;
        tp.pressE = true;
        tp.prompt = "Về Ngã ba";
        portal.SetActive(false);

        var pedestal = Go("PedestalTrigger", R(r), new Vector2(189f, -41f));
        Box(pedestal, new Vector2(2f, 2f), Vector2.zero, true);
        var te = pedestal.AddComponent<TriggerEvent>();
        te.onEnter = new UnityEvent();
        UnityEventTools.AddBoolPersistentListener(te.onEnter, portal.SetActive, true);
        Coins(r, 172f, -41.4f);
    }

    static void RoomHB()
    {
        const string r = "HB";
        Chest(r, 99.5f, 23f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin);
        Stalactite(r, 102f, 30f);
        Stalactite(r, 105.5f, 30f);
        Cannon(r, 97.4f, 24.7f, true, 0.8f, 2.4f);
        Coins(r, 101f, 23.6f, 103f, 23.6f, 104.5f, 23.6f, 106f, 23.6f, 107.5f, 23.6f);
    }

    static void RoomB1()
    {
        const string r = "B1";
        Spikes(r, 130, 132, 17f, 0f);
        Plank(R(r), 143, 146, 19f, true, "BranchA");
        Plank(R(r), 148, 151, 21f, true, "BranchB");
        Spikes(r, 149, 152, 16f, 1.1f);
        Chest(r, 150f, 21f, P.potion, P.coin, P.coin);
        Enemy(P.slime, r, 137f, 19f, 2.5f);
        Enemy(P.goblin, r, 144.5f, 17f, 2.5f);
        Enemy(P.slime, r, 156f, 19f, 1.5f);
        Hint(r, 141.5f, 17f, 1f, "Goblin nháy vàng là sắp chém: lùi ra hoặc lăn qua, đánh khi nó đứng thở");
        Plank(R(r), 115, 117, 20f, true, "HighBranch");
        CrackedWall(r, new Vector2(110.5f, 24.5f), 1, 3, "Lối bí mật: Hốc cành cao!");
        Coins(r, 116f, 20.6f, 112.5f, 23.6f);
        Coins(r, 112f, 17.6f, 126f, 19.6f, 128f, 19.6f, 131f, 20.6f, 144f, 19.6f, 145.5f, 19.6f, 154f, 19.6f);
    }

    static void RoomB2()
    {
        const string r = "B2";
        PoisonWater(r, 176f, 186f, 11f, 13.5f);
        Plank(R(r), 176, 185, 19f, false, "Bridge");
        Plank(R(r), 165, 171, 21f, true, "UpperLedge");
        Mace(r, 181f, 22f, 0f, 175.4f, 186.6f, 19f, 19f);
        Hint(r, 174f, 19f, 1.5f, "Chùy treo! Đứng ở hốc chờ nhịp, hoặc lăn (L / Shift) xuyên qua");
        Planks(r, 191, 193, 21, 187, 189, 23, 191, 193, 25, 187, 189, 27, 191, 193, 29, 187, 189, 31, 191, 193, 33, 190, 192, 35);
        Hint(r, 190.5f, 17f, 1.5f, "↑ Thang gỗ lên Tháp Cây");
        Enemy(P.goblin, r, 168.5f, 17f, 3f);
        Enemy(P.mushroom, r, 168f, 21f, 2.5f);
        Enemy(P.goblin, r, 192f, 17f, 2f);
        Coins(r, 166f, 21.6f, 168f, 21.6f, 170f, 21.6f, 181f, 20.2f, 188f, 23.6f, 192f, 29.6f);
    }

    static void RoomBT()
    {
        const string r = "BT";
        Hint(r, 191f, 37f, 2f, "Tháp Cây: leo từng bậc bằng nhảy đôi. Sàn nứt sẽ sụp!");
        Planks(r, 195, 197, 40, 187, 189, 46, 188, 190, 52);
        Crumble(r, 190, 192, 43);
        Crumble(r, 191, 193, 49);
        Stalactite(r, 190.5f, 59f);
        Chest(r, 196.5f, 55f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 196f, 40.6f, 191f, 43.6f, 188f, 46.6f, 192f, 49.6f, 189f, 52.6f, 195f, 55.6f, 197.5f, 55.6f);
    }

    static void RoomB3()
    {
        const string r = "B3";
        Mace(r, 205.5f, 20f, 0f, 202.6f, 216.4f, 17f, 17f);
        Mace(r, 213.5f, 20f, 1.2f, 0f, 0f, 0f, 0f, false);
        Hint(r, 200f, 17f, 1.5f, "Hai chùy lệch nhịp: đứng giữa hai chùy để chờ");
        Crumble(r, 217, 224, 16);
        SpikePit(r, 217, 224, 14f);
        Hint(r, 224.5f, 17f, 0.8f, "Tường cao 3 ô: nhảy đôi để vượt");
        Enemy(P.goblin, r, 232.5f, 17f, 1.2f);
        Spikes(r, 230, 231, 17f, 0.4f);
        Chest(r, 234f, 17f, P.potion, P.coin, P.coin);
        Coins(r, 199f, 17.6f, 209.5f, 17.6f, 218.5f, 18.4f, 220.5f, 18.4f, 222.5f, 18.4f, 227f, 20.6f);
    }

    static void RoomB4()
    {
        const string r = "B4";
        Checkpoint(r, 240.5f, 17f);
        Vase(r, 244.5f, 17f, P.coin, P.potion);
        Hint(r, 238.5f, 17f, 1.5f, "Thủ Hộ Nước ở phía trước. Nghỉ ở chuông (E) trước khi vào");
    }

    static void RoomBA()
    {
        const string r = "BA";
        var boss = Place(P.waterBoss, R(r), new Vector2(263f, 17f), "Thủ Hộ Nước");

        var gate = StoneBlock(R(r), new Vector2(248.5f, 22f), 1, 4, "Gate", "Terrain", -1);
        Box(gate, new Vector2(1f, 4f), Vector2.zero, false);
        Body(gate, RigidbodyType2D.Kinematic, 0f);
        var gt = gate.AddComponent<LeverTarget>();
        gt.offset = new Vector2(0f, -3f);
        gt.speed = 10f;

        var sigil = Go("Sigil (Ấn Nước)", R(r), new Vector2(262f, 18.3f));
        var ss = Child("Visual", sigil.transform, Vector2.zero);
        ss.transform.localScale = Vector3.one * 0.75f;
        Sr(ss, One("Props/Sigils/Seed_Water.png"), "Props", 8);
        ss.AddComponent<Bob>();
        var sc = sigil.AddComponent<CircleCollider2D>();
        sc.radius = 0.7f;
        sc.isTrigger = true;
        var sp = sigil.AddComponent<Pickup>();
        sp.kind = PickupKind.Sigil;
        sp.index = 0;

        var lid = StoneBlock(R(r), new Vector2(274f, 16.5f), 2, 1, "ShortcutLid", "Terrain", 1);
        Box(lid, new Vector2(2f, 1f), Vector2.zero, false);
        var drop = Go("Shortcut → J", R(r), new Vector2(274f, 14f));
        Box(drop, new Vector2(2f, 2f), Vector2.zero, true);
        var tp = drop.AddComponent<Teleport>();
        tp.target = fromB;
        tp.fxPrefab = P.beamFx;
        tp.pressE = false;
        drop.SetActive(false);

        var arena = Go("Arena", R(r), new Vector2(263f, 23f));
        Box(arena, new Vector2(24f, 12f), Vector2.zero, true);
        arena.AddComponent<MapMarker>().kind = MapMarker.Kind.Boss;
        var ba = arena.AddComponent<BossArena>();
        ba.boss = boss.GetComponent<BossController>();
        ba.gates = new[] { gt };
        ba.reward = sigil;
        ba.enableOnDefeat = new[] { drop };
        ba.disableOnDefeat = new[] { lid };
        ba.rewardCoins = 10;
        ba.introText = "Thủ Hộ Nước! Né khi nó nháy cam · đánh khi nó nằm nghỉ sau cú nhảy";
    }

}
