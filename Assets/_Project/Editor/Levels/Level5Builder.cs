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

public static class Level5Builder
{
    public const string ScenePath = "Assets/Scenes/Level5.unity";
    public const string ProloguePath = "Assets/Scenes/Prologue.unity";
    public const string EndingPath = "Assets/Scenes/Ending.unity";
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
        new Room("R0", "Rễ cổng", 96, 40, 24, 14),
        new Room("G", "Gốc cây", 120, 40, 44, 26),
        new Room("W", "Nhánh Nước", 24, 54, 96, 18, viewBelow: 3),
        new Room("WS", "Hốc sương bí mật", 8, 54, 16, 10),
        new Room("E", "Nhánh Đất", 164, 40, 64, 18),
        new Room("E2", "Thung rễ đá", 228, 30, 68, 28, viewBelow: 8),
        new Room("N", "Nhánh Gió", 128, 66, 30, 24),
        new Room("S", "Nhánh Lửa", 124, 18, 72, 22),
        new Room("SS", "Hốc than bí mật", 196, 18, 16, 12),
        new Room("S2", "Lò rễ sâu", 140, -8, 72, 26, viewBelow: 9),
        new Room("AR", "Đấu trường Cây Nguồn", 164, 58, 44, 24),
    };

    static readonly string[] SecretRooms = { "WS", "SS" };

    static readonly Color SkyColor = new Color(0.1f, 0.06f, 0.12f);
    static readonly Color TerrainTint = new Color(0.72f, 0.62f, 0.78f);
    static readonly Color CorruptBg = new Color(0.55f, 0.42f, 0.6f);

    static PrefabSet P;
    static Transform levelRoot;
    static readonly Dictionary<string, Transform> roomRoots = new Dictionary<string, Transform>();
    static readonly List<SpriteRenderer> backgrounds = new List<SpriteRenderer>();
    static Transform fromBranch;

    [MenuItem("Tools/Game/7. Dựng Màn 5 (Cội Nguồn) + Mở đầu + Kết", priority = 7)]
    public static void Build()
    {
        if (ProjectSetup.TileAt(13) == null || GameFont == null) ProjectSetup.Prepare();
        FxForge.EnsureAll();
        P = PrefabFactory.LoadExistingPlusLevel5();
        BuildLevel();
        BuildPrologue();
        BuildEnding();
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
    }

    public static void BuildFromCommandLine()
    {
        ProjectSetup.Prepare();
        Build();
        AudioAssigner.Assign(ScenePath);
        AudioAssigner.Assign(ProloguePath);
        AudioAssigner.Assign(EndingPath);
    }

    static UnityEngine.SceneManagement.Scene NewScene(string path)
    {
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        EnsureFolder("Assets/Scenes");
        if (!AssetDatabase.CopyAsset(Template, path))
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single), path);
        return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }

    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath && s.path != ProloguePath && s.path != EndingPath).ToList();
        int l1 = list.FindIndex(s => s.path.EndsWith("/Level1.unity"));
        list.Insert(l1 >= 0 ? l1 : list.Count, new EditorBuildSettingsScene(ProloguePath, true));
        int after = list.FindIndex(s => s.path.EndsWith("/Level4.unity"));
        list.Insert(after >= 0 ? after + 1 : list.Count, new EditorBuildSettingsScene(ScenePath, true));
        list.Insert(list.FindIndex(s => s.path == ScenePath) + 1, new EditorBuildSettingsScene(EndingPath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }


    static StoryPlayer.Page Page(string sprite, Color tint, params string[] lines) =>
        new StoryPlayer.Page { image = sprite == null ? null : One(sprite), tint = tint, lines = lines };

    static readonly Color Dark = new Color(0.8f, 0.7f, 0.85f);

    static StoryPlayer.Page[] ProloguePages() => new[]
    {
        Page("Props/Finale/SourceTreeRestored.png", Color.white,
            "Thuở xưa, Cây Thế Giới mọc lên giữa bốn miền: Nước, Đất, Gió và Lửa.",
            "Rễ cây ôm lấy cả bốn miền — nhờ có cây mà sông chảy, đất vững, gió thuận và lửa ấm."),
        Page("Props/Finale/SourceHeartOpen.png", Color.white,
            "Sự sống của cây đến từ trái tim nơi lõi cây, chốn được gọi là Cội Nguồn.",
            "Trái tim ấy đập được là nhờ bốn ẤN NGUYÊN TỐ — bốn hạt mầm đặt trên bốn bệ đá quanh gốc cây."),
        Page("Props/Finale/AltarWaterOn.png", Color.white,
            "Mỗi Ấn dẫn sức mạnh của một miền về tim cây: Nước cho dòng nhựa, Đất cho cội rễ, Gió cho hơi thở, Lửa cho hơi ấm.",
            "Thiếu dù chỉ một Ấn, trái tim cây sẽ yếu dần… rồi lụi tắt."),
        Page("Props/Finale/SourceTreeCorrupt.png", Dark,
            "Rồi một đêm, bóng tối từ sâu dưới lòng đất trồi lên, quấn chặt lấy lõi cây.",
            "Bốn bệ đá nứt vỡ. Bốn Ấn văng đi, rơi xuống bốn miền xa xôi."),
        Page("Bosses/WaterGuardian/Idle/WaterGuardian_Idle_00.png", Color.white,
            "Bóng tối bám theo bốn Ấn. Bốn Thủ Hộ — linh thú canh giữ bốn miền — chạm vào Ấn và hóa cuồng.",
            "Giờ đây chúng canh giữ Ấn như canh giữ con mồi, không cho bất kỳ ai tới gần."),
        Page("Props/Finale/SourceHeartSealed.png", Dark,
            "Mất bốn Ấn, trái tim cây không còn nguồn sống. Bóng tối bọc kín lõi cây, biến nó thành CÂY NGUỒN HÓA TỐI.",
            "Lá rụng, rễ úa tím. Bốn miền bắt đầu chết theo: sông cạn, đất nứt, gió lặng, lửa tàn."),
        Page("Hero/herochar_idle_anim_strip_4.png", Color.white,
            "Từ hạt mầm cuối cùng còn sót lại, Người Giữ Mầm thức dậy — người duy nhất chạm vào Ấn mà không bị bóng tối nuốt chửng.",
            "Sứ mệnh của bạn: đi qua bốn miền, giải thoát bốn Thủ Hộ và giành lại bốn Ấn…",
            "…mang chúng về đặt lên bốn bệ ở Cội Nguồn để trái tim cây có lại nguồn sống, rồi đánh tan bóng tối nơi lõi cây.",
            "Chỉ như thế, Cây Thế Giới mới hồi sinh."),
    };

    static StoryPlayer.Page[] IntroPages() => new[]
    {
        Page("Props/Finale/SourceTreeCorrupt.png", Dark,
            "Cội Nguồn. Lõi Cây Thế Giới đã hóa tối, rễ cây quấn kín lối vào trái tim cây.",
            "Quanh gốc cây là bốn bệ đá cổ — nơi bốn Ấn từng dẫn sức mạnh bốn miền về tim cây."),
        Page("Props/Finale/RootBarrierClosed.png", Color.white,
            "Mỗi nhánh rễ dẫn tới một bệ, và mỗi nhánh đòi đúng sức mạnh của Ấn ấy.",
            "Đặt đủ bốn Ấn: trái tim cây có lại nguồn sống, rào rễ sẽ mở — và bóng tối nơi lõi cây buộc phải lộ diện."),
    };
    static StoryPlayer.Page[] EpiloguePages() => new[]
    {
        Page("Props/Finale/SourceTreeRestored.png", Color.white,
            "Bóng tối tan đi. Lõi cây đập lại từng nhịp ấm áp.",
            "Rễ cây lan khắp bốn miền: sông lại trong, đất lại vững, gió lại thuận, lửa lại ấm."),
        Page("Props/Finale/SeedCradleFull.png", Color.white,
            "Bốn Thủ Hộ tỉnh lại, trở về canh giữ quê nhà của mình.",
            "Người Giữ Mầm đã hoàn thành sứ mệnh — Cây Thế Giới đã hồi sinh."),
    };

    static StoryPlayer Story(Transform parent, string name, StoryPlayer.Page[] pages, string title)
    {
        var g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        var sp = g.AddComponent<StoryPlayer>();
        sp.pages = pages;
        sp.font = GameFont;
        sp.title = title;
        return sp;
    }


    static void BuildPrologue()
    {
        var scene = NewScene(ProloguePath);
        var cam = Camera.main;
        cam.backgroundColor = Color.black;
        cam.clearFlags = CameraClearFlags.SolidColor;
        var sp = Story(null, "Prologue", ProloguePages(), "ẤN NGUYÊN TỐ · HỒI SINH CÂY THẾ GIỚI");
        sp.nextScene = "Level1";
        sp.lockPlayer = false;
        sp.startDelay = 0.4f;
        var music = new GameObject("Music").AddComponent<MusicPlayer>();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ProloguePath);
        Debug.Log("[Level5] Đã dựng cảnh Mở đầu " + ProloguePath);
    }

    static void BuildEnding()
    {
        var scene = NewScene(EndingPath);
        var cam = Camera.main;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.05f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        var cg = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = cg.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = cg.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var r = (RectTransform)g.transform;
            r.anchorMin = r.anchorMax = anchor;
            r.sizeDelta = size;
            return r;
        }
        var bg = Rect("Back", cg.transform, new Vector2(0.5f, 0.5f), Vector2.zero);
        bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.sizeDelta = Vector2.zero;
        var bgi = bg.gameObject.AddComponent<Image>();
        bgi.sprite = One("FX/Finale/SourceSky_00.png");
        bgi.color = new Color(0.62f, 0.45f, 0.36f);
        bgi.preserveAspect = false;

        var tree = Rect("Tree", cg.transform, new Vector2(0.27f, 0.5f), new Vector2(760f, 760f)).gameObject.AddComponent<Image>();
        tree.sprite = One("Props/Finale/SourceTreeRestored.png");
        tree.preserveAspect = true;
        tree.color = new Color(1f, 1f, 1f, 0f);

        var mask = Rect("Scroll", cg.transform, new Vector2(0.7f, 0.5f), new Vector2(1000f, 1000f));
        mask.gameObject.AddComponent<RectMask2D>();
        var content = Rect("Content", mask, new Vector2(0.5f, 0f), new Vector2(980f, 10f));
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = new Vector2(0f, -40f);
        var body = content.gameObject.AddComponent<TextMeshProUGUI>();
        body.font = GameFont;
        body.fontSize = 34f;
        body.alignment = TextAlignmentOptions.Top;
        body.color = new Color(0.95f, 0.95f, 0.9f);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.overflowMode = TextOverflowModes.Overflow;
        content.sizeDelta = new Vector2(980f, 3200f);
        body.text =
            "<size=64><color=#FFD27A>ẤN NGUYÊN TỐ</color></size>\n<size=42>Hồi Sinh Cây Thế Giới</size>\n\n\n" +
            "Bóng tối đã rời khỏi Cội Nguồn.\nCây Thế Giới xanh trở lại, rễ cây ôm lấy bốn miền.\n\n" +
            "Suối Rêu lại trong vắt.\nHang Rễ lại vững chãi.\nVách Gió lại lộng gió lành.\nHầm Nham lại ấm áp.\n\n" +
            "Và ở nơi gốc cây, một mầm non mới vừa nhú lên…\n\n\n" +
            "<color=#FFD27A>— THỰC HIỆN —</color>\n\n" +
            "<size=28><color=#BFD8A8>Thiết kế & Phát triển</color></size>\nNguyễn Văn Dũng GA04\n\n" +
            "<size=28><color=#BFD8A8>Thiết kế màn chơi</color></size>\nNguyễn Văn Dũng GA04\n\n" +
            "<size=28><color=#BFD8A8>Lập trình</color></size>\nNguyễn Văn Dũng GA04\n\n" +
            "<size=28><color=#BFD8A8>Đồ họa pixel</color></size>\nBộ tài nguyên pixel art của dự án\n(theo giấy phép của từng gói)\n\n" +
            "<size=28><color=#BFD8A8>Âm thanh & nhạc</color></size>\nHiệu ứng và nhạc ngắn: Kenney (kenney.nl), CC0\nNhạc nền: OpenGameArt.org\n\n" +
            "<size=28><color=#BFD8A8>Công cụ</color></size>\nUnity 6\n\n\n" +
            "<color=#FFD27A>— HÀNH TRÌNH CỦA BẠN —</color>\n\n" +
            "Thời gian chơi:  {time}\nXu thu được:  {coins}\nQuái đã hạ:  {kills}\nSố lần gục ngã:  {deaths}\n\n\n" +
            "<size=48><color=#FFD27A>Cảm ơn bạn đã chơi!</color></size>\n";

        var footer = Rect("Footer", cg.transform, new Vector2(0.5f, 0.06f), new Vector2(1400f, 60f)).gameObject.AddComponent<TextMeshProUGUI>();
        footer.font = GameFont;
        footer.fontSize = 28f;
        footer.alignment = TextAlignmentOptions.Center;
        footer.color = new Color(1f, 0.9f, 0.6f);
        footer.text = "Bấm phím bất kỳ để về màn hình chính";

        var roll = cg.AddComponent<CreditsRoll>();
        roll.content = content;
        roll.body = body;
        roll.footer = footer;
        roll.tree = tree;
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, EndingPath);
        Debug.Log("[Level5] Đã dựng cảnh Kết " + EndingPath);
    }


    static void BuildLevel()
    {
        roomRoots.Clear();
        secretCells.Clear();
        backgrounds.Clear();
        restoredBg.Clear();
        bgIndex = 0;
        var scene = NewScene(ScenePath);

        levelRoot = new GameObject("--- Level 5: Cội Nguồn ---").transform;
        foreach (var room in Rooms)
        {
            var g = Go("Room_" + room.id + " " + room.title, levelRoot, Vector2.zero);
            roomRoots[room.id] = g.transform;
            var zone = Child("CameraZone", g.transform, room.zone.center);
            Box(zone, room.zone.size, Vector2.zero, true);
            var cz = zone.AddComponent<CameraZone>();
            cz.music = room.id == "R0" || room.id == "G" ? "bgm_rest" : "";
            cz.roomId = room.id;
            cz.roomName = room.title;
            cz.cave = true;
            cz.secret = SecretRooms.Contains(room.id);
            RoomBackground(room);
        }

        var cam = SetupCamera();
        BuildTerrain();
        OpenSecretPassages();
        fromBranch = Go("FromBranch", R("G"), new Vector2(136f, 41f)).transform;
        RoomR0(); RoomG(); RoomW(); RoomWS(); RoomE(); RoomE2(); RoomN(); RoomS(); RoomSS(); RoomS2();
        var finale = RoomAR();

        ValidatePlacements();
        Lighting(finale);

        var player = Place(P.player, null, new Vector2(99f, 41f), "Player");
        var pcComp = player.GetComponent<PlayerController>();
        pcComp.killY = -14f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(pcComp);
        cam.GetComponent<CameraFollow>().target = player.transform;

        var hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Canvas HUD.prefab"));
        hud.name = "Canvas HUD";
        AltarCounter(hud);
        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var info = new GameObject("LevelInfo").AddComponent<LevelInfo>();
        info.levelIndex = 4;
        info.label = "MÀN 5";
        info.levelName = "CỘI NGUỒN";
        info.displayName = "Màn 5 · Cội Nguồn";
        info.completeTitle = "Cây Thế Giới đã hồi sinh";
        info.nextNote = "Cảm ơn bạn đã chơi!";
        var music = new GameObject("Music").AddComponent<MusicPlayer>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[Level5] Đã dựng xong " + ScenePath + ": " + Rooms.Length + " phòng, "
            + Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length + " quái, "
            + Object.FindObjectsByType<Altar>(FindObjectsSortMode.None).Length + " bệ Ấn, "
            + Object.FindObjectsByType<BouncePad>(FindObjectsSortMode.None).Length + " hoa nảy, "
            + Object.FindObjectsByType<ThornTendril>(FindObjectsSortMode.None).Length + " roi rễ, "
            + Object.FindObjectsByType<SporePod>(FindObjectsSortMode.None).Length + " vỏ bào tử, "
            + Object.FindObjectsByType<SeedMine>(FindObjectsSortMode.None).Length + " mầm nổ, "
            + Object.FindObjectsByType<WaterBud>(FindObjectsSortMode.None).Length + " đài mầm, "
            + Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).Count(b => !b.anySource) + " chướng ngại kỹ năng, "
            + Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Count(p => p.kind == PickupKind.Coin) + " xu.");
    }

    static void AltarCounter(GameObject hud)
    {
        var canvas = hud.GetComponentInChildren<Canvas>();
        var g = new GameObject("AltarCounter", typeof(RectTransform));
        g.transform.SetParent(canvas.transform, false);
        var r = (RectTransform)g.transform;
        r.anchorMin = r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(1f, 1f);
        r.anchoredPosition = new Vector2(-36f, -170f);
        r.sizeDelta = new Vector2(420f, 44f);
        var t = g.AddComponent<TextMeshProUGUI>();
        t.font = GameFont;
        t.fontSize = 28f;
        t.alignment = TextAlignmentOptions.Right;
        t.color = new Color(1f, 0.9f, 0.6f);
        t.outlineWidth = 0.2f;
        g.AddComponent<AltarHud>().label = t;
    }

    static int bgIndex;

    static readonly List<Color> restoredBg = new List<Color>();

    static string Realm(string id) =>
        id == "W" || id == "WS" ? "Water" : id == "E" || id == "E2" ? "Earth" : id == "N" ? "Wind" : id == "S" || id == "S2" || id == "SS" ? "Fire" : "Core";

    static float RealmHeight(string realm)
    {
        float hMax = 0f;
        foreach (var r in Rooms) if (Realm(r.id) == realm) hMax = Mathf.Max(hMax, r.r.height);
        return Mathf.Max(hMax, 12f);
    }

    static void RoomBackground(Room room)
    {
        var rect = room.zone;
        int baseOrder = -400 + bgIndex * 6;
        bgIndex++;
        string realm = Realm(room.id);

        SpriteRenderer Layer(string name, Sprite s, float heightFrac, float bottomFrac, int order, Color corrupt, Color restored, bool tiled)
        {
            if (tiled) return Strip(name, s, heightFrac, bottomFrac, order, corrupt, restored);
            float h = rect.height * heightFrac;
            float sc = h / s.bounds.size.y;
            var g = Go(name, R(room.id), new Vector2(rect.center.x, rect.yMin + rect.height * bottomFrac + h * 0.5f));
            g.transform.localScale = new Vector3(tiled ? sc : rect.width * 1.02f / s.bounds.size.x, sc, 1f);
            var sr = Sr(g, s, "Background", order);
            if (tiled)
            {
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(rect.width * 1.02f / sc, s.bounds.size.y);
            }
            sr.color = corrupt;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            backgrounds.Add(sr);
            restoredBg.Add(restored);
            return sr;
        }
        SpriteRenderer Strip(string name, Sprite s, float heightFrac, float bottomFrac, int order, Color corrupt, Color restored)
        {
            float refH = RealmHeight(realm);
            var art = ArtRect(s);
            float sc = refH * heightFrac / art.height;
            float tw = art.width * sc;
            float floorY = room.r.yMin + 0.5f;
            float pivotY = floorY - art.yMin * sc;
            float follow = name.StartsWith("Far") ? 0.35f : name.StartsWith("Mid") ? 0.2f : 0f;
            var holder = Go(name, R(room.id), Vector2.zero);
            if (follow > 0f)
            {
                var pl = holder.AddComponent<ParallaxLayer>();
                pl.follow = follow;
                pl.period = 2f * tw;
            }
            SpriteRenderer first = null;
            int extra = follow > 0f ? 3 : 1;
            int k0 = Mathf.FloorToInt(rect.xMin / tw) - extra, k1 = Mathf.FloorToInt(rect.xMax / tw) + 1;
            for (int k = k0; k <= k1; k++)
            {
                bool flip = (k & 1) != 0;
                float cx = (k + 0.5f) * tw;
                float px = flip ? cx + art.center.x * sc : cx - art.center.x * sc;
                var t = Go("Tile", holder.transform, new Vector2(px, pivotY));
                t.transform.localScale = new Vector3(sc * 1.003f, sc, 1f);
                var sr = Sr(t, s, "Background", order);
                sr.flipX = flip;
                float v = 1f + 0.07f * Mathf.Sin(k * 1.9f);
                sr.color = new Color(corrupt.r * v, corrupt.g * v, corrupt.b * v, corrupt.a);
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                backgrounds.Add(sr);
                restoredBg.Add(restored);
                if (first == null) first = sr;
            }
            return first;
        }        Sprite L(string el, string ly) => One("Backgrounds/Source/" + el + "_" + ly + "_T.png");

        Layer("Sky", One("FX/Finale/SourceSky_00.png"), 1.02f, -0.01f, baseOrder, new Color(0.45f, 0.26f, 0.58f), new Color(1f, 0.78f, 0.58f), false);
        var corruptFar = new Color(0.36f, 0.22f, 0.45f, 0.9f);
        var corruptMid = new Color(0.55f, 0.38f, 0.62f);
        var corruptNear = new Color(0.45f, 0.3f, 0.5f);
        if (realm == "Core")
        {
            Layer("Far · rễ cổ", L("Earth", "Far"), 0.62f, 0.12f, baseOrder + 1, corruptFar, new Color(0.78f, 0.62f, 0.55f, 0.85f), true);
            Layer("Near · rễ đỏ", L("Fire", "Near"), 1f, 0f, baseOrder + 3, corruptNear, Color.white, true);
            Layer("Near · dây leo", L("Water", "Near"), 1f, 0f, baseOrder + 4, new Color(0.4f, 0.28f, 0.48f, 0.9f), Color.white, true);
        }
        else
        {
            Layer("Far · " + realm, L(realm, "Far"), 0.6f, 0.18f, baseOrder + 1, corruptFar, new Color(0.78f, 0.62f, 0.55f, 0.85f), true);
            Layer("Mid · " + realm, L(realm, "Mid"), 0.5f, 0f, baseOrder + 2, corruptMid, Color.white, true);
            Layer("Near · " + realm, L(realm, "Near"), 1f, 0f, baseOrder + 3, corruptNear, Color.white, true);
        }

        var m = Go("BackgroundMask", R(room.id), rect.center);
        var mask = m.AddComponent<SpriteMask>();
        mask.sprite = One("Props/Pixel.png");
        m.transform.localScale = new Vector3(rect.width / mask.sprite.bounds.size.x, rect.height / mask.sprite.bounds.size.y, 1f);
        mask.isCustomRangeActive = true;
        mask.frontSortingLayerID = SortingLayer.NameToID("Background");
        mask.backSortingLayerID = SortingLayer.NameToID("Background");
        mask.frontSortingOrder = baseOrder + 4;
        mask.backSortingOrder = baseOrder - 1;

        var tint = realm == "Water" ? new Color(0.6f, 0.75f, 1f) : realm == "Earth" ? new Color(0.9f, 0.8f, 0.55f) : realm == "Wind" ? new Color(0.75f, 0.9f, 1f) : realm == "Fire" ? new Color(1f, 0.6f, 0.4f) : new Color(0.9f, 0.55f, 0.95f);
        var px = One("Props/Pixel.png");
        float[] fogAlpha = { 0.11f, 0.075f, 0.045f, 0.02f };
        for (int fi = 0; fi < fogAlpha.Length; fi++)
        {
            var fog = Go("GroundFog", R(room.id), new Vector2(room.r.center.x, room.r.yMin + 1.4f + fi * 0.9f));
            var fsr = Sr(fog, px, "Background", baseOrder + 5);
            fsr.color = new Color(tint.r, tint.g, tint.b, fogAlpha[fi]);
            fog.transform.localScale = new Vector3(room.r.width / px.bounds.size.x, 0.9f / px.bounds.size.y, 1f);
        }
        var spores = Bubbles(R(room.id), new Vector2(room.r.center.x, room.r.yMin + 1.5f), room.r.width - 2f, room.r.yMax - 1.5f,
            new Color(tint.r, tint.g, tint.b, 0.55f), Mathf.Clamp(room.r.width * 0.05f, 2f, 5f), "Spores");
        spores.riseSpeed = 0.45f;
        spores.lifetime = 14f;
        spores.scale = 0.3f;
        spores.sortingLayer = "Background";
        spores.sortingOrder = baseOrder + 5;
    }

    static Light2D globalLight;

    static void Lighting(FinaleSequence finale)
    {
        foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (l.lightType == Light2D.LightType.Global) { l.intensity = 0.8f; l.color = new Color(0.9f, 0.8f, 1f); globalLight = l; }
        LightAllSortingLayers();
        finale.globalLight = globalLight;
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
        cam.transform.position = new Vector3(105f, 46f, -10f);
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
        public const int MinX = 4, MinY = -16, MaxX = 300, MaxY = 108;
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
        L5Carves();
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
    static void OpenSecretPassages() { foreach (var rc in secretCells) map.Carve(rc.xMin, rc.yMin, rc.xMax - 1, rc.yMax - 1); }
    static bool IsSecretCell(int x, int y) { foreach (var rc in secretCells) if (rc.Contains(new Vector2Int(x, y))) return true; return false; }

    static void L5Carves()
    {
        map.Carve(119, 41, 120, 43);
        map.Carve(119, 55, 120, 57);
        map.Carve(140, 65, 143, 66);
        map.Carve(130, 39, 132, 40);
        map.Fill(154, 63, 158, 64);
        map.Carve(163, 59, 164, 61);
        map.Carve(163, 41, 164, 43);
        map.Carve(101, 51, 107, 54);
        map.Carve(80, 51, 86, 54);
        map.Carve(49, 51, 55, 54);
        map.Fill(68, 55, 70, 57);
        SecretCells(23, 55, 24, 57);
        map.Fill(190, 41, 190, 42);
        map.Fill(208, 41, 208, 42);
        map.Fill(147, 69, 156, 69);
        map.Fill(133, 72, 142, 72);
        map.Fill(145, 75, 156, 75);
        map.Fill(131, 78, 142, 78);
        map.Fill(144, 81, 156, 81);
        map.Fill(158, 19, 158, 20);
        SecretCells(195, 19, 196, 21);
        map.Carve(227, 41, 228, 43);
        map.Fill(229, 31, 236, 40);
        map.Carve(246, 27, 252, 30);
        map.Fill(254, 31, 254, 32);
        map.Fill(284, 31, 294, 46);
        map.Carve(188, 17, 190, 18);
        map.Fill(168, -7, 168, -6);
        map.Carve(176, -11, 180, -8);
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
        Debug.Log(bad.Count == 0 ? "[Level5] Kiểm tra đặt đồ: không có gì lọt vào đất" : "[Level5] CẢNH BÁO đồ lọt vào đất: " + string.Join(" | ", bad));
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
        if (drops.Length > 0)
        {
            var lc = c.GetComponent<LootContainer>();
            lc.drops = drops;
            PrefabUtility.RecordPrefabInstancePropertyModifications(lc);
        }
        c.AddComponent<MapMarker>().kind = MapMarker.Kind.Chest;
        return c;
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

    static GameObject ChainGateVisual(Transform parent, Vector2 center, int w, int h, string name)
    {
        var gate = Go(name, parent, center);
        gate.layer = Layer("Ground");
        var bars = Sr(Child("Bars", gate.transform, Vector2.zero), One("Props/Mech/Common_Interactions/SecretGratingClosed.png"), "Terrain", -1);
        bars.drawMode = SpriteDrawMode.Sliced;
        bars.size = new Vector2(w, h);
        var chain = Child("Chain", gate.transform, new Vector2(0f, h * 0.5f + 4f));
        var csr = Sr(chain, One("Props/Mech/Common_Mechanisms/CrusherRail.png"), "Terrain", -2);
        csr.drawMode = SpriteDrawMode.Tiled;
        csr.size = new Vector2(0.5f, 8f);
        Box(gate, new Vector2(w, h), Vector2.zero, false);
        Body(gate, RigidbodyType2D.Kinematic, 0f);
        return gate;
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
                var ssr = Sr(Child("Rock", wall.transform, lp), fill, "Terrain", 1);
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

    static Teleport Portal(string room, Vector2 at, Transform target, string prompt)
    {
        var portal = Go("Portal → " + prompt, R(room), at);
        var pb = Bubbles(portal.transform, new Vector2(at.x, at.y + 0.1f), 1.2f, at.y + 3.5f, new Color(0.75f, 1f, 0.6f, 0.95f), 7f, "PortalWisps");
        pb.riseSpeed = 1.8f;
        pb.lifetime = 1.6f;
        pb.sortingLayer = "Effects";
        Box(portal, new Vector2(1.6f, 2f), new Vector2(0f, 1f), true);
        var tp = portal.AddComponent<Teleport>();
        tp.target = target;
        tp.fxPrefab = P.beamFx;
        tp.pressE = true;
        tp.prompt = prompt;
        PointLight(portal.transform, at + Vector2.up, new Color(0.7f, 1f, 0.6f), 3.5f, 0.8f);
        return tp;
    }


    static void BouncePadAt(string room, float x, float floor, float launch)
    {
        var g = Go("BouncePad", R(room), new Vector2(x, floor));
        var closed = One("FX/Finale/BounceFlower_00.png");
        var open = One("FX/Finale/BounceFlower_01.png");
        var art = ArtRect(closed);
        var v = Child("Flower", g.transform, new Vector2(-art.center.x, -art.yMin));
        var sr = Sr(v, closed, "Props", 4);
        var c = Box(g, new Vector2(1.4f, 0.6f), new Vector2(0f, 0.35f), true);
        var bp = g.AddComponent<BouncePad>();
        bp.launch = launch;
        bp.sr = sr;
        bp.closed = closed;
        bp.open = open;
        PointLight(g.transform, new Vector2(x, floor + 0.6f), new Color(1f, 0.9f, 0.5f), 2.5f, 0.7f);
    }

    static void CorruptPool(string room, float x0, float x1, float bottom, float surface)
    {
        float w = x1 - x0;
        var g = Go("CorruptPool", R(room), new Vector2((x0 + x1) * 0.5f, (bottom + surface) * 0.5f));
        Box(g, new Vector2(w - 0.2f, surface - bottom), Vector2.zero, true);
        g.AddComponent<KillZone>();
        var px = One("Props/Pixel.png");
        var body = Child("Ooze", g.transform, Vector2.zero);
        Sr(body, px, "Foreground", -2).color = new Color(0.28f, 0.08f, 0.32f, 0.95f);
        body.transform.localScale = new Vector3(w / px.bounds.size.x, (surface - bottom) / px.bounds.size.y, 1f);
        var top = Child("Surface", g.transform, new Vector2(0f, (surface - bottom) * 0.5f - 0.08f));
        Sr(top, px, "Foreground", -1).color = new Color(0.85f, 0.45f, 0.95f, 0.9f);
        top.transform.localScale = new Vector3(w / px.bounds.size.x, 0.16f / px.bounds.size.y, 1f);
        Bubbles(g.transform, new Vector2((x0 + x1) * 0.5f, bottom + 0.2f), w - 0.5f, surface - 0.05f, new Color(0.9f, 0.5f, 1f, 0.95f), w * 0.8f, "OozeBubbles");
        PointLight(g.transform, new Vector2((x0 + x1) * 0.5f, surface), new Color(0.8f, 0.35f, 1f), w * 0.6f + 2f, 0.7f);
    }

    static void Bud(string room, float x, float surface)
    {
        var g = Go("WaterBud", R(room), new Vector2(x, surface));
        g.layer = Layer("Interactable");
        var closed = One("Props/Finale/SeedCradleEmpty.png");
        var open = One("Props/Finale/SeedCradleFull.png");
        var art = ArtRect(open);
        const float s = 1.25f;
        var v = Child("Bud", g.transform, new Vector2(-art.center.x * s, -art.yMax * s + 0.15f));
        v.transform.localScale = Vector3.one * s;
        var sr = Sr(v, closed, "Props", 3);
        var dropHint = Child("DropHint", g.transform, new Vector2(0f, 1.25f));
        dropHint.transform.localScale = Vector3.one * 1.3f;
        var dsr = Sr(dropHint, One("FX/Water/Bubble_02.png"), "Props", 6);
        dsr.color = new Color(0.55f, 0.85f, 1f, 0.95f);
        dropHint.AddComponent<Bob>();
        var hitBox = g.AddComponent<CircleCollider2D>();
        hitBox.radius = 1f;
        hitBox.offset = new Vector2(0f, -0.3f);
        hitBox.isTrigger = true;
        var plat = Child("Platform", g.transform, Vector2.zero);
        plat.layer = Layer("Ground");
        var pc = Box(plat, new Vector2(2.2f, 0.5f), new Vector2(0f, -0.25f), false);
        var wb = g.AddComponent<WaterBud>();
        wb.sr = sr;
        wb.dropHint = dropHint;
        wb.closedSprite = closed;
        wb.openSprite = open;
        wb.platform = pc;
        wb.bloomTime = 10f;
    }

    static void Pod(string room, Vector2 at, float range = 9f)
    {
        var g = Go("SporePod", R(room), at);
        g.layer = Layer("Enemy");
        var v = Child("Pod", g.transform, Vector2.zero);
        v.transform.localScale = Vector3.one * 1.3f;
        var sr = Sr(v, One("FX/Finale/SporePod_00.png"), "Props", 5);
        var c = g.AddComponent<CircleCollider2D>();
        c.radius = 0.6f;
        c.isTrigger = true;
        var sp = g.AddComponent<SporePod>();
        sp.sr = sr;
        sp.closedSprite = One("FX/Finale/SporePod_00.png");
        sp.openSprite = One("FX/Finale/SporePod_01.png");
        sp.boltPrefab = P.darkBolt.GetComponent<Projectile>();
        sp.range = range;
        sp.breakFx = P.corePulseFx;
        PointLight(g.transform, at, new Color(0.85f, 0.4f, 1f), 2.5f, 0.6f);
    }

    static void Mine(string room, float x, float floor)
    {
        var g = Go("SeedMine", R(room), new Vector2(x, floor + 0.35f));
        var v = Child("Seed", g.transform, Vector2.zero);
        v.transform.localScale = Vector3.one * 0.9f;
        var sr = Sr(v, One("FX/Finale/CorruptSeed_00.png"), "Props", 4);
        var ringS = One("FX/Wind/DangerRing_00.png");
        var ringGo = Child("Ring", g.transform, Vector2.zero);
        var ring = Sr(ringGo, ringS, "Effects", 1);
        ringGo.transform.localScale = Vector3.one * (1.4f * 2f / ringS.bounds.size.x);
        ring.enabled = false;
        var sm = g.AddComponent<SeedMine>();
        sm.sr = sr;
        sm.ring = ring;
        sm.playerMask = Mask("Player");
        sm.burstFx = P.corePulseFx;
    }

    static void Tendril(string room, Vector2 at, float dir, float length)
    {
        var g = Go("ThornTendril", R(room), at);
        var knot = Sr(Child("Knot", g.transform, Vector2.zero), One("FX/Finale/TendrilKnot_00.png"), "Props", 6);
        var vineGo = Child("Vine", g.transform, Vector2.zero);
        var vine = Sr(vineGo, One("FX/Finale/TendrilSeg_00.png"), "Props", 5);
        vine.drawMode = SpriteDrawMode.Tiled;
        vine.size = new Vector2(0.1f, 0.5f);
        vine.flipX = dir < 0f;
        var hb = g.AddComponent<BoxCollider2D>();
        hb.isTrigger = true;
        var tt = g.AddComponent<ThornTendril>();
        tt.knot = knot;
        tt.vine = vine;
        tt.hitBox = hb;
        tt.direction = dir;
        tt.length = length;
        tt.watch = new Vector2(length + 1.5f, 2f);
    }

    static void SkillBlock(string room, float x, float floor, bool fire)
    {
        var g = Go(fire ? "BrambleWall" : "SealStone", R(room), new Vector2(x, floor + 1.5f));
        g.layer = Layer("Interactable");
        var s = One(fire ? "FX/Finale/Bramble_00.png" : "FX/Finale/SealStone_00.png");
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 3; j++)
                Sr(Child("Cell", g.transform, new Vector2(-0.5f + i, -1f + j)), s, "Terrain", 2);
        if (!fire)
        {
            var rune = Child("Rune", g.transform, new Vector2(0f, 0.2f));
            rune.transform.localScale = Vector3.one * 0.5f;
            Sr(rune, One("Props/Decor/Earth/RuneStone.png"), "Terrain", 3).color = new Color(1f, 0.85f, 0.5f);
            PointLight(g.transform, new Vector2(x, floor + 1.7f), new Color(1f, 0.8f, 0.45f), 2f, 0.6f);
        }
        Box(g, new Vector2(2f, 3f), Vector2.zero, false);
        var br = g.AddComponent<Breakable>();
        br.anySource = false;
        br.requiresFire = fire;
        br.requiredSource = HitSource.Heavy;
        br.hp = 2;
        br.debrisPrefab = fire ? P.emberFx : P.rockBreak;
        br.revealText = fire ? "Bụi gai cháy rụi!" : "Đá phong ấn vỡ tan!";
    }

    static void AltarAt(string room, int element, float x, float floor)
    {
        string[] names = { "Water", "Earth", "Wind", "Fire" };
        string[] seeds = { "Seed_Water", "Seed_Earth", "Seed_Wind", "Seed_Fire" };
        var g = Go("Altar " + names[element], R(room), new Vector2(x, floor));
        var off = One("Props/Finale/Altar" + names[element] + "Off.png");
        var on = One("Props/Finale/Altar" + names[element] + "On.png");
        var art = ArtRect(off);
        var v = Child("Altar", g.transform, new Vector2(-art.center.x, -art.yMin));
        var sr = Sr(v, off, "Props", -2);
        Box(g, new Vector2(2.6f, 3f), new Vector2(0f, 1.5f), true);
        var seed = Child("Seed", g.transform, new Vector2(0f, 1.5f));
        seed.transform.localScale = Vector3.one * 0.55f;
        var ssr = Sr(seed, One("Props/Sigils/" + seeds[element] + ".png"), "Props", 8);
        var beam = Child("Beam", g.transform, new Vector2(0f, 3.4f));
        beam.transform.localScale = new Vector3(1.4f, 2.6f, 1f);
        var bsr = Sr(beam, null, "Effects", 2);
        bsr.color = Color.Lerp(Color.white, Elements.Colors[element], 0.55f);
        Anim(beam, "beam", Clip("beam", Seq("FX/Finale/AltarBeam_", 4), 8f, true));
        PointLight(beam.transform, new Vector2(x, floor + 3f), Elements.Colors[element], 6f, 1.1f);
        beam.SetActive(false);
        var a = g.AddComponent<Altar>();
        a.element = element;
        a.sr = sr;
        a.emptySprite = off;
        a.filledSprite = on;
        a.beam = beam;
        a.seed = ssr;
        ssr.enabled = false;
    }


    static void RoomR0()
    {
        const string r = "R0";
        Checkpoint(r, 103f, 41f);
        Hint(r, 110f, 41f, 2f, "Cội Nguồn: tìm 4 bệ Ấn ở 4 nhánh rễ, đặt đủ 4 Ấn để mở lối vào lõi cây");
        var sp = Story(R(r), "Story · Cội Nguồn", IntroPages(), "MÀN 5 · CỘI NGUỒN");
        sp.onceId = "story_l5_intro";
        sp.startDelay = 3.2f;
        Coins(r, 107f, 41.6f, 113f, 41.6f);
    }

    static void RoomG()
    {
        const string r = "G";
        Checkpoint(r, 124.5f, 41f);
        var tablet = Go("SigilTablet", R(r), new Vector2(137.5f, 41f));
        var px = One("Props/Pixel.png");
        var slab = Child("Slab", tablet.transform, new Vector2(0f, 0.35f));
        Sr(slab, px, "Props", -3).color = new Color(0.35f, 0.3f, 0.38f);
        slab.transform.localScale = new Vector3(5.6f / px.bounds.size.x, 0.7f / px.bounds.size.y, 1f);
        var cr = new List<SpriteRenderer>();
        var empty = One("Props/Finale/SeedCradleEmpty.png");
        var cart = ArtRect(empty);
        for (int i = 0; i < 4; i++)
        {
            var c = Child("Cradle " + i, tablet.transform, new Vector2(-2.05f + i * 1.37f - cart.center.x * 0.6f, 0.7f - cart.yMin * 0.6f));
            c.transform.localScale = Vector3.one * 0.6f;
            cr.Add(Sr(c, empty, "Props", -2));
        }
        var at = tablet.AddComponent<AltarTablet>();
        at.cradles = cr.ToArray();
        at.emptySprite = empty;
        at.fullSprite = One("Props/Finale/SeedCradleFull.png");
        Hint(r, 137.5f, 41f, 3f, "Bảng đá Cội Nguồn: đài nào sáng là bệ ấy đã nhận Ấn");

        Plank(R(r), 121, 126, 55f, true, "LedgeWater");
        Plank(R(r), 121, 124, 48f, true, "StepWater");
        Plank(R(r), 158, 162, 50f, true, "StepArena");
        Plank(R(r), 140, 143, 58f, true, "StepWind1");
        Plank(R(r), 140, 143, 49f, true, "StepWind2");
        Plank(R(r), 152, 162, 59f, true, "LedgeArena");
        BouncePadAt(r, 128f, 41f, 33f);
        Hint(r, 128f, 41f, 1.4f, "HOA NẢY: nhảy lên bông hoa để bật thật cao · ← trên gờ trái: Nhánh Nước");
        Plank(R(r), 130, 132, 41f, true, "DropPlank");
        Hint(r, 131.5f, 41f, 1f, "↓ Đứng trên ván bấm S: xuống Nhánh Lửa");
        BouncePadAt(r, 141.5f, 41f, 45f);
        Hint(r, 141.5f, 41f, 1.4f, "↑ Hoa nảy dưới lỗ trần: lên Nhánh Gió");
        BouncePadAt(r, 149.5f, 41f, 38f);
        Hint(r, 158f, 41f, 2f, "→ Nhánh Đất · ↗ gờ cao bên phải: lối vào lõi cây (rào rễ)");

        var bar = Go("RootBarrier", R(r), new Vector2(156f, 59f));
        var closed = One("Props/Finale/RootBarrierClosed.png");
        var bart = ArtRect(closed);
        float bs = 3.6f / bart.height;
        var bv = Child("Roots", bar.transform, new Vector2(-bart.center.x * bs, -bart.yMin * bs));
        bv.transform.localScale = Vector3.one * bs;
        var bsr = Sr(bv, closed, "Props", 4);
        bar.layer = Layer("Ground");
        var block = Box(bar, new Vector2(1.6f, 4f), new Vector2(0f, 2f), false);
        var glow = PointLight(bar.transform, new Vector2(156f, 61f), new Color(0.75f, 1f, 0.6f), 6f, 1.2f).gameObject;
        glow.SetActive(false);
        var focus = Go("BarrierFocus", R(r), new Vector2(152f, 58f)).transform;
        var reveal = bar.AddComponent<BarrierReveal>();
        reveal.barrier = bsr;
        reveal.openSprite = One("Props/Finale/RootBarrierOpen.png");
        reveal.block = block;
        reveal.focus = focus;
        reveal.lightsOn = new[] { glow };
        var am = Go("AltarManager", R(r), Vector2.zero).AddComponent<AltarManager>();
        am.onAllPlaced = new UnityEvent();
        UnityEventTools.AddPersistentListener(am.onAllPlaced, reveal.Play);
        Coins(r, 128f, 50f, 141.5f, 52f, 149.5f, 53f, 124f, 55.6f, 158f, 59.6f);
    }

    static void RoomW()
    {
        const string r = "W";
        Hint(r, 115f, 55f, 2f, "NHÁNH NƯỚC: đài mầm khép trên đầm hóa tối — ném BOM NƯỚC (K) vào để mầm nở thành bệ đứng (10 giây)");
        CorruptPool(r, 101f, 108f, 51f, 52.6f);
        Bud(r, 106f, 55f);
        Bud(r, 103f, 55f);
        Pod(r, new Vector2(95f, 69.4f), 17f);
        Enemy(P.slime, r, 92f, 55f, 2f);
        Enemy(P.slime, r, 96f, 55f, 1.5f);
        Tendril(r, new Vector2(89.4f, 56f), 1f, 4.5f);
        CorruptPool(r, 80f, 87f, 51f, 52.6f);
        Bud(r, 85f, 55f);
        Bud(r, 82f, 55f);
        Hint(r, 90.5f, 55f, 0.6f, "Đầm hóa tối 7 ô: NHẢY BA qua được — hoặc ném BOM NƯỚC (K) cho đài mầm nở thành bệ đứng rồi bước qua");
        Hint(r, 91f, 55f, 1.2f, "Roi rễ: nút rễ sáng tím là sắp quất — chờ rút về rồi chạy, hoặc nhảy qua");
        Enemy(P.bomber, r, 69f, 58f, 0.5f);
        Enemy(P.armoredGoblin, r, 66f, 55f, 1.5f);
        Enemy(P.orangeFly, r, 84f, 62f, 3f);
        Mine(r, 62f, 55f);
        Hint(r, 64f, 55f, 1.2f, "MẦM NỔ: tới gần là phồng lên rồi nổ — lăn (L) qua thật nhanh");
        Enemy(P.fly, r, 65f, 62f, 2.5f);
        Enemy(P.fly, r, 58f, 63f, 2.5f);
        CorruptPool(r, 49f, 56f, 51f, 52.6f);
        Bud(r, 54f, 55f);
        Bud(r, 51f, 55f);
        Mine(r, 44f, 55f);
        Enemy(P.fly, r, 40f, 62f, 2.5f);
        AltarAt(r, 0, 33f, 55f);
        Portal(r, new Vector2(38.5f, 55f), fromBranch, "Về Gốc cây");
        Hint(r, 27f, 55f, 1.5f, "Vách trái có khối đá tím nứt…");
        SecretWall(r, new Vector2(24f, 56.5f), 2, 3, "Hốc sương bí mật!");
        Coins(r, 112f, 55.6f, 104f, 57f, 98f, 55.6f, 83.5f, 57.2f, 78f, 55.6f, 72f, 55.6f, 69f, 58.6f, 60f, 55.6f, 52f, 57f, 46f, 55.6f);
    }

    static void RoomWS()
    {
        const string r = "WS";
        Mine(r, 16f, 55f);
        Chest(r, 11f, 55f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 14f, 55.6f, 19f, 55.6f);
    }

    static void RoomE()
    {
        const string r = "E";
        Hint(r, 168f, 41f, 2f, "NHÁNH ĐẤT: ĐÁ PHONG ẤN có khắc ấn vàng — kiếm thường không làm gì được, dùng ĐÒN NẶNG (I)");
        Enemy(P.goblin, r, 172f, 41f, 2f);
        SkillBlock(r, 178f, 41f, false);
        Enemy(P.mushroom, r, 182f, 41f, 1.5f);
        Mine(r, 185f, 41f);
        Tendril(r, new Vector2(190.5f, 42f), -1f, 4f);
        Enemy(P.goblin, r, 192f, 41f, 2f);
        SkillBlock(r, 197f, 41f, false);
        Pod(r, new Vector2(203f, 56.4f), 17f);
        Enemy(P.goblin, r, 203f, 41f, 2f);
        Tendril(r, new Vector2(208.5f, 42f), -1f, 4f);
        Enemy(P.mushroom, r, 210f, 41f, 1.5f);
        SkillBlock(r, 214f, 41f, false);
        Mine(r, 218f, 41f);
        Enemy(P.armoredGoblin, r, 222f, 41f, 1.5f);
        Enemy(P.orangeFly, r, 195f, 50f, 3f);
        Hint(r, 223f, 41f, 2f, "→ Thung rễ đá: Bệ Đất ở cuối thung");
        Coins(r, 170f, 41.6f, 175f, 41.6f, 185f, 43f, 194f, 41.6f, 201f, 41.6f, 206f, 41.6f, 212f, 41.6f, 220f, 41.6f);
    }

    static void RoomN()
    {
        const string r = "N";
        Hint(r, 135f, 67f, 2f, "NHÁNH GIÓ: mỗi gờ cao 3 ô — nhảy đôi (bấm nhảy lần nữa trên không) là lên; có Ấn Gió thì nhảy được LẦN THỨ BA cho dễ");
        Plank(R(r), 140, 143, 67f, true, "HoleCover");
        Enemy(P.orangeFly, r, 140f, 71f, 3f);
        Pod(r, new Vector2(129.6f, 76f), 11f);
        Enemy(P.bomber, r, 132f, 79f, 0.3f);
        Enemy(P.orangeFly, r, 145f, 77f, 3f);
        Pod(r, new Vector2(156.4f, 71f), 11f);
        Enemy(P.orangeFly, r, 137f, 84f, 3f);
        AltarAt(r, 2, 153f, 82f);
        Portal(r, new Vector2(147.5f, 82f), fromBranch, "Về Gốc cây");
        Coins(r, 135f, 67.6f, 152f, 70.6f, 139f, 73.6f, 150f, 76.6f, 136f, 79.6f, 141f, 81f, 150f, 82.6f);
    }

    static void RoomS()
    {
        const string r = "S";
        Planks(r, 128, 134, 33, 129, 135, 26);
        Hint(r, 138f, 19f, 2f, "NHÁNH LỬA: BỤI GAI hóa tối chỉ cháy khi chém bằng KIẾM LỬA (Ấn Lửa)");
        Enemy(P.emberSlime, r, 140f, 19f, 2f);
        SkillBlock(r, 146f, 19f, true);
        Mine(r, 151f, 19f);
        Enemy(P.emberSlime, r, 154f, 19f, 2f);
        Tendril(r, new Vector2(158.5f, 20f), 1f, 4.5f);
        SkillBlock(r, 165f, 19f, true);
        Pod(r, new Vector2(172f, 38.4f), 21f);
        Enemy(P.emberSlime, r, 172f, 19f, 2f);
        Enemy(P.orangeFly, r, 160f, 28f, 3f);
        Enemy(P.armoredGoblin, r, 188f, 19f, 1f);
        Mine(r, 177f, 19f);
        SkillBlock(r, 182f, 19f, true);
        Hint(r, 186f, 19f, 1.5f, "↓ Lỗ sàn xuống Lò rễ sâu: Bệ Lửa ở tận đáy");
        Hint(r, 193.5f, 19f, 1f, "Vách phải có khối đá tím nứt…");
        SecretWall(r, new Vector2(196f, 20.5f), 2, 3, "Hốc than bí mật!");
        Coins(r, 131f, 33.6f, 132f, 26.6f, 136f, 19.6f, 150f, 21f, 160f, 19.6f, 170f, 19.6f, 178f, 21f);
    }

    static void RoomE2()
    {
        const string r = "E2";
        Plank(R(r), 237, 240, 36f, true, "Step");
        Plank(R(r), 281, 282, 39f, true, "StepDown");
        Hint(r, 233f, 41f, 2f, "Thung rễ đá: đầm hóa tối rộng 7 ô — nhảy ba qua, coi chừng roi rễ bên kia bờ");
        Enemy(P.mushroom, r, 241f, 31f, 1.5f);
        CorruptPool(r, 246f, 253f, 27f, 28.6f);
        Tendril(r, new Vector2(254.5f, 32f), 1f, 4f);
        Enemy(P.goblin, r, 258f, 31f, 2f);
        SkillBlock(r, 264f, 31f, false);
        Enemy(P.goblin, r, 270f, 31f, 2f);
        Enemy(P.orangeFly, r, 262f, 40f, 3f);
        Mine(r, 274f, 31f);
        Pod(r, new Vector2(283.4f, 40f), 14f);
        Enemy(P.mushroom, r, 277f, 31f, 1f);
        BouncePadAt(r, 279.5f, 31f, 36f);
        Hint(r, 280f, 31f, 1.5f, "Hoa nảy: nhảy lên để bật lên bệ cao");
        AltarAt(r, 1, 290.5f, 47f);
        Portal(r, new Vector2(286.5f, 47f), fromBranch, "Về Gốc cây");
        Coins(r, 233f, 41.6f, 238.5f, 36.6f, 244f, 31.6f, 249.5f, 33f, 260f, 31.6f, 268f, 31.6f, 279.5f, 38f, 279.5f, 43f, 288f, 47.6f);
    }

    static void RoomS2()
    {
        const string r = "S2";
        Planks(r, 186, 192, 12, 178, 192, 6, 186, 192, 0);
        Hint(r, 189f, 12f, 1.5f, "Lò rễ sâu: đi xuống từng ván — Bệ Lửa ở cuối đáy lò, phía trái");
        Enemy(P.emberSlime, r, 186f, -7f, 2f);
        CorruptPool(r, 176f, 181f, -11f, -9.4f);
        Mine(r, 172f, -7f);
        Tendril(r, new Vector2(168.5f, -6f), 1f, 4.5f);
        SkillBlock(r, 162f, -7f, true);
        Pod(r, new Vector2(165f, 16.4f), 25f);
        Enemy(P.emberSlime, r, 157f, -7f, 2f);
        Enemy(P.orangeFly, r, 175f, 4f, 3f);
        Enemy(P.armoredGoblin, r, 151f, -7f, 1.5f);
        AltarAt(r, 3, 144.5f, -7f);
        Portal(r, new Vector2(148.5f, -7f), fromBranch, "Về Gốc cây");
        Coins(r, 189f, 12.6f, 181f, 6.6f, 189f, 0.6f, 183f, -6.4f, 178.5f, -5f, 170f, -6.4f, 160f, -6.4f, 154f, -6.4f);
    }

    static void RoomSS()
    {
        const string r = "SS";
        Tendril(r, new Vector2(198.5f, 20f), 1f, 4f);
        Chest(r, 205f, 19f, P.potion, P.potion, P.coin, P.coin, P.coin, P.coin);
        Coins(r, 202f, 19.6f, 209f, 19.6f);
    }

    static FinaleSequence RoomAR()
    {
        const string r = "AR";
        var treeC = One("Props/Finale/SourceTreeCorrupt.png");
        var treeR = One("Props/Finale/SourceTreeRestored.png");
        var tart = ArtRect(treeC);
        const float ts = 2.4f;
        var treeGo = Go("WorldTree", R(r), new Vector2(184f, 59f));
        var tcGo = Child("Corrupt", treeGo.transform, new Vector2(-tart.center.x * ts, -tart.yMin * ts));
        tcGo.transform.localScale = Vector3.one * ts;
        var tcs = Sr(tcGo, treeC, "Background", -20);
        var trGo = Child("Restored", treeGo.transform, new Vector2(-tart.center.x * ts, -tart.yMin * ts));
        trGo.transform.localScale = Vector3.one * ts;
        var trs = Sr(trGo, treeR, "Background", -19);
        trs.color = new Color(1f, 1f, 1f, 0f);
        var heartGo = Child("Heart", treeGo.transform, new Vector2(0f, tart.height * ts * 0.42f));
        heartGo.transform.localScale = Vector3.one * 0.9f;
        var heart = Sr(heartGo, One("Props/Finale/SourceHeartSealed.png"), "Background", -18);
        var treeLight = PointLight(treeGo.transform, new Vector2(184f, 59f + tart.height * ts * 0.42f), new Color(1f, 0.4f, 0.8f), 12f, 0.5f);

        var boss = Place(P.sourceBoss, R(r), new Vector2(199f, 59f), "Cây Nguồn Hóa Tối");
        foreach (var fp in boss.GetComponents<BossFirePillars>()) { fp.floorY = 59f; PrefabUtility.RecordPrefabInstancePropertyModifications(fp); }
        foreach (var gw in boss.GetComponents<BossGroundWaves>()) { gw.floorY = 59f; PrefabUtility.RecordPrefabInstancePropertyModifications(gw); }
        foreach (var gu in boss.GetComponents<BossGust>()) { gu.floorY = 59f; PrefabUtility.RecordPrefabInstancePropertyModifications(gu); }
        var summon = boss.GetComponent<BossSummon>();
        summon.spawnPoints = new[] { Go("SummonPoint", R(r), new Vector2(170f, 70f)).transform, Go("SummonPoint", R(r), new Vector2(190f, 74f)).transform };
        PrefabUtility.RecordPrefabInstancePropertyModifications(summon);

        Planks(r, 171, 174, 62, 178, 181, 65, 185, 188, 62);

        var gate = ChainGateVisual(R(r), new Vector2(164.5f, 63f), 1, 3, "Gate");
        var gt = gate.AddComponent<LeverTarget>();
        gt.offset = new Vector2(0f, -3f);
        gt.speed = 10f;

        var arena = Go("Arena", R(r), new Vector2(186f, 68.5f));
        Box(arena, new Vector2(38f, 19f), Vector2.zero, true);
        arena.AddComponent<MapMarker>().kind = MapMarker.Kind.Boss;
        var ba = arena.AddComponent<BossArena>();
        ba.boss = boss.GetComponent<BossController>();
        ba.gates = new[] { gt };
        ba.enableOnDefeat = new GameObject[0];
        ba.disableOnDefeat = new GameObject[0];
        ba.rewardCoins = 50;
        ba.introText = "Cây Nguồn Hóa Tối! LÕI TIM chỉ mở khi nó nghỉ giữa hai đòn — đó là lúc duy nhất đánh được";

        var fin = Go("FinaleSequence", R(r), Vector2.zero).AddComponent<FinaleSequence>();
        fin.treeCorrupt = tcs;
        fin.treeRestored = trs;
        fin.heart = heart;
        fin.heartOpen = One("Props/Finale/SourceHeartOpen.png");
        fin.focus = Go("FinaleFocus", R(r), new Vector2(184f, 67f)).transform;
        fin.burstFrames = Seq("FX/Finale/RestorationBurst_", 4);
        fin.treeLight = treeLight;
        fin.backgrounds = backgrounds.ToArray();
        fin.restoredColors = restoredBg.ToArray();
        var leaves = new List<BubbleEmitter>();
        foreach (var x in new[] { 172f, 184f, 196f })
        {
            var lf = Bubbles(R(r), new Vector2(x, 60f), 10f, 80f, new Color(0.65f, 1f, 0.45f, 0.95f), 9f, "Leaves");
            lf.riseSpeed = 2f;
            lf.lifetime = 6f;
            lf.scale = 0.8f;
            lf.sortingLayer = "Effects";
            leaves.Add(lf);
        }
        fin.leaves = leaves.ToArray();
        var beams = new List<GameObject>();
        for (int i = 0; i < 4; i++)
        {
            var b = Go("ElementBeam " + i, R(r), new Vector2(172f + i * 8f, 59f));
            var bsr = Sr(Child("Beam", b.transform, new Vector2(0f, 2.6f)), null, "Effects", 3);
            bsr.transform.localScale = new Vector3(1.3f, 2.4f, 1f);
            bsr.color = Color.Lerp(Color.white, Elements.Colors[i], 0.6f);
            Anim(bsr.gameObject, "beam", Clip("beam", Seq("FX/Finale/AltarBeam_", 4), 8f, true));
            PointLight(b.transform, new Vector2(172f + i * 8f, 62f), Elements.Colors[i], 6f, 1f);
            b.SetActive(false);
            beams.Add(b);
        }
        fin.beams = beams.ToArray();
        fin.epilogue = Story(R(r), "Story · Lời kết", EpiloguePages(), "CÂY THẾ GIỚI HỒI SINH");
        fin.epilogue.playOnStart = false;
        fin.epilogue.lockPlayer = true;
        var bc = boss.GetComponent<BossController>();
        bc.onDefeated = bc.onDefeated ?? new UnityEvent();
        UnityEventTools.AddPersistentListener(bc.onDefeated, fin.Run);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bc);
        Coins(r, 172.5f, 62.6f, 179.5f, 65.6f, 186.5f, 62.6f);
        return fin;
    }

    public static void ShootFromCommandLine()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var args = System.Environment.GetCommandLineArgs();
        int ai = System.Array.IndexOf(args, "-shotDir");
        string dir = ai >= 0 ? args[ai + 1] : Path.GetFullPath("Library/LevelShots5");
        Directory.CreateDirectory(dir);
        var cam = new GameObject("ShotCam").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyColor;
        var render = typeof(LevelSnapshot).GetMethod("Render", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        foreach (var room in Rooms)
            render.Invoke(null, new object[] { cam, new Rect(room.zone.x, room.zone.y, room.zone.width, room.zone.height), 24, Path.Combine(dir, "room_" + room.id + ".png") });
        render.Invoke(null, new object[] { cam, new Rect(4f, -14f, 296f, 122f), 6, Path.Combine(dir, "overview.png") });
        Object.DestroyImmediate(cam.gameObject);
        EditorApplication.Exit(0);
    }
}
