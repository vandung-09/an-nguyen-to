using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine;
using static BuildKit;

public static class Level1Patch
{
    const string HudPrefab = PrefabDir + "/Canvas HUD.prefab";
    const string TitleMatPath = "Assets/_Project/Art/UI/Fonts/Unifont Pixel - Title.mat";
    const string GateClosed = "Props/Mech/Common_Interactions/GateClosed.png";
    const string GateOpen = "Props/Mech/Common_Interactions/GateOpenGlow.png";

    [MenuItem("Tools/Game/Vá Màn 1 (giữ chỉnh sửa tay)", priority = 3)]
    public static void Apply()
    {
        PatchHudPrefab();
        var scene = EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        PatchScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Patch] Đã vá Level1 + Canvas HUD");
    }

    public static void ApplyFromCommandLine()
    {
        Apply();
        EditorApplication.Exit(0);
    }

    public static void FillShaftFromCommandLine()
    {
        var scene = EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        FillBossShaft();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Patch] Đã lấp hố cuối phòng boss");
        EditorApplication.Exit(0);
    }

    public static void ShootBossEnd()
    {
        EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-shotDir");
        string dir = i >= 0 ? args[i + 1] : System.IO.Path.GetFullPath("Library/LevelShots");
        System.IO.Directory.CreateDirectory(dir);
        var cam = new GameObject("ShotCam").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.6f, 0.51f, 0.5f);
        var render = typeof(LevelSnapshot).GetMethod("Render", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        render.Invoke(null, new object[] { cam, new Rect(262f, 10f, 16f, 14f), 32, System.IO.Path.Combine(dir, "boss_end.png") });
        Object.DestroyImmediate(cam.gameObject);
        EditorApplication.Exit(0);
    }

    public static void EnableHudFromCommandLine()
    {
        var scene = EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        int n = 0;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.name == "Canvas HUD" && !c.gameObject.activeSelf) { c.gameObject.SetActive(true); n++; }
        if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
        Debug.Log("[Patch] Bật lại Canvas HUD: " + n);
        EditorApplication.Exit(0);
    }

    public static void CheckShaftCollider()
    {
        EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        var tm = Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(m => m.name == "Terrain");
        var sb = new StringBuilder();
        Physics2D.SyncTransforms();
        for (int y = 12; y <= 17; y++)
        {
            sb.Append("y=" + y + ": ");
            for (int x = 271; x <= 276; x++)
            {
                bool tile = tm.HasTile(new Vector3Int(x, y, 0));
                bool col = Physics2D.OverlapPoint(new Vector2(x + 0.5f, y + 0.5f), 1 << LayerMask.NameToLayer("Ground")) != null;
                var cell = new Vector3Int(x, y, 0);
                sb.Append(x + (tile ? "T" : "-") + (col ? "C" : "_") + "[" + (tile ? tm.GetTile(cell).name + "/" + tm.GetColliderType(cell) + "/" + tm.GetTileFlags(cell) : "") + "] ");
            }
            sb.AppendLine();
        }
        Debug.Log("[Patch] SHAFT\n" + sb);
        EditorApplication.Exit(0);
    }

    public static void FixBombBagTextFromCommandLine()
    {
        var root = PrefabUtility.LoadPrefabContents(HudPrefab);
        int n = 0;
        foreach (var tx in root.GetComponentsInChildren<TMP_Text>(true))
            if (tx.text.Contains("quả bom")) { tx.text = "Ném 2 quả bom mỗi lần thay vì 1."; n++; }
        PrefabUtility.SaveAsPrefabAsset(root, HudPrefab);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("[Patch] Sửa mô tả Túi bom lớn: " + n);
        EditorApplication.Exit(n > 0 ? 0 : 1);
    }

    public static void SecretsVsCrumbleFromCommandLine()
    {
        var scene = EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        ApplySecretsVsCrumble();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorApplication.Exit(0);
    }

    public static void ApplySecretsVsCrumble()
    {
        FxForge.EnsureAll();
        var crumble = One("Props/Mech/Expansion/Earth_Crumble.png");
        int nc = 0, nw = 0;
        foreach (var cb in Object.FindObjectsByType<CrumbleBlock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var sr = cb.GetComponent<SpriteRenderer>();
            sr.sprite = crumble;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = Vector2.one;
            EditorUtility.SetDirty(sr);
            nc++;
        }
        var crack = One("FX/Earth/WallCrack_00.png");
        var dustFrames = Seq("FX/Water/Bubble_", 4);
        foreach (var br in Object.FindObjectsByType<Breakable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!br.anySource || br.transform.Find("Crack") != null) continue;
            var tile = ProjectSetup.TileAt(br.transform.position.y < 0f ? 49 : 13) as UnityEngine.Tilemaps.Tile;
            foreach (var s in br.GetComponentsInChildren<SpriteRenderer>())
            {
                if (tile != null) s.sprite = tile.sprite;
                var c = new GameObject("Crack");
                c.transform.SetParent(br.transform, false);
                c.transform.position = s.transform.position;
                var csr = c.AddComponent<SpriteRenderer>();
                csr.sprite = crack;
                csr.sortingLayerName = s.sortingLayerName;
                csr.sortingOrder = s.sortingOrder + 1;
                EditorUtility.SetDirty(s);
            }
            var box = br.GetComponent<BoxCollider2D>();
            float w = box != null ? box.size.x : 1f, h = box != null ? box.size.y : 3f;
            var d = new GameObject("FallingDust");
            d.transform.SetParent(br.transform, false);
            d.transform.position = br.transform.position + new Vector3(0f, h * 0.5f - 0.2f, 0f);
            var be = d.AddComponent<BubbleEmitter>();
            be.frames = dustFrames;
            be.width = w * 0.9f;
            be.color = new Color(0.75f, 0.62f, 0.5f, 0.85f);
            be.rate = 1.6f;
            be.riseSpeed = -0.9f;
            be.lifetime = 1.6f;
            be.scale = 0.55f;
            be.sortingLayer = "Terrain";
            be.sortingOrder = 6;
            nw++;
        }
        Debug.Log("[Patch] Màn 1: " + nc + " ô sàn sụt → đá cam nứt vỡ; " + nw + " tường bí mật → vách + vết nứt + bụi rơi");
    }

    public static void DumpHud()
    {
        EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        var sb = new StringBuilder();
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine("Canvas " + c.name + " active=" + c.gameObject.activeInHierarchy + " prefab=" + PrefabUtility.IsPartOfPrefabInstance(c));
        sb.AppendLine("Hud=" + (Object.FindFirstObjectByType<Hud>(FindObjectsInactive.Include) != null) + " active Hud=" + (Object.FindFirstObjectByType<Hud>() != null));
        var at = Object.FindFirstObjectByType<AreaTitle>(FindObjectsInactive.Include);
        sb.AppendLine("AreaTitle=" + (at != null) + (at != null ? " active=" + at.isActiveAndEnabled + " title=" + at.levelName + " card=" + (at.card != null) : ""));
        foreach (var w in Object.FindObjectsByType<WaterCannon>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine("Cannon " + w.transform.position);
        sb.AppendLine("Players=" + Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        Debug.Log("[Patch] HUD\n" + sb);
        EditorApplication.Exit(0);
    }

    public static void PatchScene()
    {
        PatchExitDoor();
        PatchBossExitGate();
        FillBossShaft();
    }

    public static void PatchExitDoor()
    {
        var closed = One(GateClosed);
        var open = One(GateOpen);
        foreach (var d in Object.FindObjectsByType<ExitDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (d.anim != null) { Object.DestroyImmediate(d.anim); d.anim = null; }
            d.closedSprite = closed;
            d.openSprite = open;
            d.sr.sprite = closed;
            d.sr.color = Color.white;
            d.sr.transform.localPosition = new Vector3(0f, -closed.bounds.min.y, 0f);
            d.sr.transform.localScale = Vector3.one;
            float top = closed.bounds.size.y;
            if (d.sigilLamp != null) { d.sigilLamp.transform.localPosition = new Vector3(-0.45f, top - 0.85f, 0f); d.sigilLamp.transform.localScale = Vector3.one * 1.3f; }
            if (d.keyLamp != null) { d.keyLamp.transform.localPosition = new Vector3(0.45f, top - 0.85f, 0f); d.keyLamp.transform.localScale = Vector3.one * 1.3f; }
            var box = d.GetComponent<BoxCollider2D>();
            if (box != null) { box.offset = new Vector2(0f, 1.5f); box.size = new Vector2(2.6f, 3f); }
            EditorUtility.SetDirty(d);
        }
    }

    public static void PatchBossExitGate()
    {
        var arena = Object.FindFirstObjectByType<BossArena>(FindObjectsInactive.Include);
        if (arena == null) return;
        var room = arena.transform.parent;

        var enable = arena.enableOnDefeat.Where(g => g != null).ToList();
        var disable = arena.disableOnDefeat.Where(g => g != null).ToList();
        GameObject fx = null;
        foreach (var old in enable.Where(g => g.name.StartsWith("Shortcut")).ToList())
        {
            var t = old.GetComponent<Teleport>();
            if (t != null) fx = t.fxPrefab;
            enable.Remove(old);
            Object.DestroyImmediate(old);
        }
        foreach (var lid in disable.Where(g => g.name == "ShortcutLid").ToList())
            disable.Remove(lid);

        var shop = Object.FindFirstObjectByType<Shop>(FindObjectsInactive.Include);
        var targetName = "ToShop";
        var target = shop != null ? shop.transform.parent.Find(targetName) : null;
        if (shop != null && target == null)
        {
            target = new GameObject(targetName).transform;
            target.SetParent(shop.transform.parent, false);
            target.position = shop.transform.position + new Vector3(1f, 0f, 0f);
        }

        var gate = room.Find("BossExitGate");
        if (gate != null) Object.DestroyImmediate(gate.gameObject);
        enable.RemoveAll(g => g == null);
        disable.RemoveAll(g => g == null);

        gate = new GameObject("BossExitGate").transform;
        gate.SetParent(room, false);
        gate.position = new Vector3(272.5f, 17f, 0f);

        var closedSprite = One(GateClosed);
        var closedGo = new GameObject("Closed");
        closedGo.transform.SetParent(gate, false);
        closedGo.transform.localPosition = new Vector3(0f, -closedSprite.bounds.min.y, 0f);
        Sr(closedGo, closedSprite, "Props", 2);

        var openSprite = One(GateOpen);
        var openGo = new GameObject("Open → Quầy hàng");
        openGo.transform.SetParent(gate, false);
        var vis = new GameObject("Visual");
        vis.transform.SetParent(openGo.transform, false);
        vis.transform.localPosition = new Vector3(0f, -openSprite.bounds.min.y, 0f);
        Sr(vis, openSprite, "Props", 2);
        Box(openGo, new Vector2(1.6f, 2.6f), new Vector2(0f, 1.3f), true);
        var tp = openGo.AddComponent<Teleport>();
        tp.target = target;
        tp.fxPrefab = fx != null ? fx : AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/BeamFx.prefab");
        tp.pressE = false;
        tp.prompt = "Về quầy hàng";
        openGo.SetActive(false);

        enable.Add(openGo);
        disable.Add(closedGo);
        arena.enableOnDefeat = enable.ToArray();
        arena.disableOnDefeat = disable.ToArray();
        EditorUtility.SetDirty(arena);
    }

    static readonly RectInt BossShaft = new RectInt(273, 13, 2, 4);

    public static void FillBossShaft()
    {
        var tm = Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(m => m.name == "Terrain");
        if (tm == null) return;
        for (int x = BossShaft.xMin; x < BossShaft.xMax; x++)
            for (int y = BossShaft.yMin; y < BossShaft.yMax; y++)
                tm.SetTile(new Vector3Int(x, y, 0), ProjectSetup.TileAt(13));
        for (int x = BossShaft.xMin - 2; x < BossShaft.xMax + 2; x++)
            for (int y = BossShaft.yMin - 2; y < BossShaft.yMax + 2; y++)
            {
                var p = new Vector3Int(x, y, 0);
                if (!tm.HasTile(p)) continue;
                tm.SetTile(p, ProjectSetup.TileAt(AutoTile(tm, x, y, y < 0)));
            }
        tm.CompressBounds();
        RebuildCollider(tm);
        foreach (var lid in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .Where(tr => tr.name == "ShortcutLid").Select(tr => tr.gameObject).ToList())
            Object.DestroyImmediate(lid);
        EditorUtility.SetDirty(tm);
    }

    public static void RebuildCollider(UnityEngine.Tilemaps.Tilemap tm)
    {
        tm.RefreshAllTiles();
        var tc = tm.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>();
        if (tc != null)
        {
            tc.enabled = false;
            tc.enabled = true;
            tc.ProcessTilemapChanges();
            EditorUtility.SetDirty(tc);
        }
        var comp = tm.GetComponent<CompositeCollider2D>();
        if (comp != null) { comp.GenerateGeometry(); EditorUtility.SetDirty(comp); }
        Physics2D.SyncTransforms();
    }

    public static void RebuildTerrainColliderFromCommandLine()
    {
        var scene = EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        var tm = Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(m => m.name == "Terrain");
        RebuildCollider(tm);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Patch] Đã tính lại va chạm địa hình");
        EditorApplication.Exit(0);
    }

    static int AutoTile(UnityEngine.Tilemaps.Tilemap tm, int x, int y, bool cave)
    {
        bool Air(int ax, int ay) => !tm.HasTile(new Vector3Int(ax, ay, 0));
        bool u = Air(x, y + 1), d = Air(x, y - 1), l = Air(x - 1, y), r = Air(x + 1, y);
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

    public static void PatchMainMenuTitleFromCommandLine()
    {
        var scene = EditorSceneManager.OpenScene(MainMenuBuilder.ScenePath, OpenSceneMode.Single);
        var title = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Title" && r.Find("Name") != null);
        if (title != null)
        {
            StyleLogo(title.Find("Name").GetComponent<TMP_Text>(), title.Find("Subtitle")?.GetComponent<TMP_Text>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Patch] Đã làm rõ tên game ở Menu chính");
        }
        EditorApplication.Exit(title != null ? 0 : 1);
    }

    public static void StyleLogo(TMP_Text title, TMP_Text sub)
    {
        var mat = TitleMaterial();
        title.fontSharedMaterial = mat;
        title.color = Color.white;
        title.enableVertexGradient = true;
        title.colorGradient = new VertexGradient(new Color(1f, 0.98f, 0.9f), new Color(1f, 0.98f, 0.9f), new Color(1f, 0.82f, 0.4f), new Color(1f, 0.82f, 0.4f));
        EditorUtility.SetDirty(title);
        if (sub != null)
        {
            sub.fontSharedMaterial = mat;
            sub.color = new Color(1f, 0.85f, 0.4f);
            EditorUtility.SetDirty(sub);
        }
        var holder = title.transform.parent;
        if (holder.Find("TitleShade") == null)
        {
            var shade = new GameObject("TitleShade", typeof(RectTransform), typeof(Image));
            shade.transform.SetParent(holder, false);
            shade.transform.SetAsFirstSibling();
            var rt = (RectTransform)shade.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(-150f, 70f);
            rt.sizeDelta = new Vector2(1300f, 420f);
            var img = shade.GetComponent<Image>();
            img.sprite = SoftBlob();
            img.raycastTarget = false;
        }
        holder.Find("TitleShade").GetComponent<Image>().color = new Color(0.07f, 0.02f, 0.03f, 0.72f);
    }

    static Sprite SoftBlob()
    {
        const string path = "Assets/_Project/Art/UI/SoftBlob.png";
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.2f, 1f, d))));
            }
        System.IO.File.WriteAllBytes(System.IO.Path.GetFullPath(path), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = FilterMode.Bilinear;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    public static void PatchHudPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents(HudPrefab);
        PatchHud(root);
        PrefabUtility.SaveAsPrefabAsset(root, HudPrefab);
        PrefabUtility.UnloadPrefabContents(root);
    }

    public static void PatchHud(GameObject root)
    {
        AddPauseKeyHint(root);
        ReadableAreaTitle(root);
    }

    static void AddPauseKeyHint(GameObject root)
    {
        var kh = root.GetComponentInChildren<KeyHints>(true);
        if (kh == null) return;
        var bar = kh.transform.Find("KeyHints");
        if (bar == null || bar.Find("Key Dừng") != null) return;
        var capSrc = bar.Find("Key Bản đồ");
        var labSrc = bar.Find("Bản đồ");
        if (capSrc == null || labSrc == null) return;
        var cap = Object.Instantiate(capSrc.gameObject, bar);
        cap.name = "Key Dừng";
        var lab = Object.Instantiate(labSrc.gameObject, bar);
        lab.name = "Dừng";
        var labText = lab.GetComponent<TMP_Text>();
        labText.text = "Dừng";
        ((RectTransform)lab.transform).sizeDelta = new Vector2(4 * 11f + 16f, 36f);
        var keys = kh.keys.ToList();
        keys.Add(cap.GetComponentInChildren<TMP_Text>());
        kh.keys = keys.ToArray();
        EditorUtility.SetDirty(kh);
    }

    static void ReadableAreaTitle(GameObject root)
    {
        var at = root.GetComponentInChildren<AreaTitle>(true);
        if (at == null) return;
        var band = at.card.transform.Find("Band");
        if (band != null) band.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.8f);
        var mat = TitleMaterial();
        at.cardTitle.fontSharedMaterial = mat;
        at.cardTitle.color = new Color(1f, 0.96f, 0.86f);
        at.cardTop.fontSharedMaterial = mat;
        at.roomText.fontSharedMaterial = mat;
        EditorUtility.SetDirty(at.cardTitle);
        EditorUtility.SetDirty(at.cardTop);
        EditorUtility.SetDirty(at.roomText);
    }

    public static Material TitleMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(TitleMatPath);
        if (mat == null)
        {
            mat = new Material(GameFont.material) { name = "Unifont Pixel - Title" };
            AssetDatabase.CreateAsset(mat, TitleMatPath);
        }
        mat.EnableKeyword("OUTLINE_ON");
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetFloat("_OutlineWidth", 0.32f);
        mat.SetColor("_OutlineColor", new Color(0.08f, 0.04f, 0.06f, 1f));
        mat.SetFloat("_FaceDilate", 0.12f);
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.85f));
        mat.SetFloat("_UnderlayOffsetX", 0.9f);
        mat.SetFloat("_UnderlayOffsetY", -0.9f);
        mat.SetFloat("_UnderlaySoftness", 0f);
        mat.SetFloat("_UnderlayDilate", 0.3f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void FitPromptText(GameObject root)
    {
        var ip = root.GetComponentInChildren<InteractPrompt>(true);
        if (ip == null) return;
        var action = ip.actionText.transform.parent as RectTransform;
        if (action == null) return;
        var hl = action.GetComponent<HorizontalLayoutGroup>() ?? action.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.padding = new RectOffset(16, 16, 4, 4);
        hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childControlWidth = hl.childControlHeight = true;
        hl.childForceExpandWidth = hl.childForceExpandHeight = false;
        var fit = action.GetComponent<ContentSizeFitter>() ?? action.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        EditorUtility.SetDirty(action);
    }
}

public static class Level5Repair
{
    public static void InspectStorm()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level3.unity", OpenSceneMode.Single);
        foreach (var sc in Object.FindObjectsByType<StormCloud>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var z = sc.zone;
            Debug.Log("[Repair5] storm at " + sc.transform.position + " zone=" + (z != null) + (z != null ? " trigger=" + z.isTrigger + " enabled=" + z.enabled + " layer=" + LayerMask.LayerToName(z.gameObject.layer) + " bounds=" + z.bounds.min + ".." + z.bounds.max : "")
                + " rb=" + (sc.GetComponent<Rigidbody2D>() != null) + " bolt=" + (sc.bolt != null) + " beam=" + (sc.warnBeam != null) + " cloud=" + (sc.cloud != null) + " hazards=" + sc.GetComponentsInChildren<Component>(true).Count(c => c is Collider2D));
        }
    }

    public static void InspectBuds()
    {
        EditorSceneManager.OpenScene(Level5Builder.ScenePath, OpenSceneMode.Single);
        foreach (var wb in Object.FindObjectsByType<WaterBud>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var names = new System.Text.StringBuilder();
            foreach (Transform c in wb.transform) names.Append(c.name + (c.GetComponent<SpriteRenderer>() != null ? "(sr)" : "") + " ");
            Debug.Log("[Repair5] bud " + wb.transform.position + " sr=" + (wb.sr != null) + " drop=" + (wb.dropHint != null) + " children: " + names);
        }
    }

    public static void FixBuds()
    {
        var scene = EditorSceneManager.OpenScene(Level5Builder.ScenePath, OpenSceneMode.Single);
        int fixedSr = 0, addedHint = 0;
        var drop = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/FX/Water/Bubble_02.png").OfType<Sprite>().FirstOrDefault()
                   ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/FX/Water/Bubble_02.png");
        foreach (var wb in Object.FindObjectsByType<WaterBud>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (wb.sr == null)
            {
                var v = wb.transform.Find("Bud");
                if (v == null)
                {
                    var art = BuildKit.ArtRect(wb.openSprite);
                    const float s = 1.25f;
                    var go = new GameObject("Bud");
                    go.transform.SetParent(wb.transform, false);
                    go.transform.localPosition = new Vector3(-art.center.x * s, -art.yMax * s + 0.15f, 0f);
                    go.transform.localScale = Vector3.one * s;
                    var r = go.AddComponent<SpriteRenderer>();
                    r.sprite = wb.closedSprite;
                    r.sortingLayerName = "Props";
                    r.sortingOrder = 3;
                    v = go.transform;
                }
                wb.sr = v.GetComponent<SpriteRenderer>();
                if (wb.sr != null) fixedSr++;
            }
            if (wb.dropHint == null)
            {
                var existing = wb.transform.Find("DropHint");
                GameObject go = existing != null ? existing.gameObject : null;
                if (go == null)
                {
                    go = new GameObject("DropHint");
                    go.transform.SetParent(wb.transform, false);
                    go.transform.localPosition = new Vector3(0f, 1.25f, 0f);
                    go.transform.localScale = Vector3.one * 1.3f;
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = drop;
                    sr.sortingLayerName = "Props";
                    sr.sortingOrder = 6;
                    sr.color = new Color(0.55f, 0.85f, 1f, 0.95f);
                    go.AddComponent<Bob>();
                    addedHint++;
                }
                wb.dropHint = go;
            }
            EditorUtility.SetDirty(wb);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Repair5] Đã nối lại hình cho " + fixedSr + " đài mầm, thêm " + addedHint + " giọt nước báo hiệu");
    }
}

public static class Level5BackgroundDrop
{
    const string ScenePath = "Assets/Scenes/Level5.unity";

    [MenuItem("Tools/Game/Hạ nền Màn 5 (2.5 ô)", priority = 40)]
    public static void RunMenu() => Apply(2.5f, null);

    public static void Run()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-drop");
        float drop = i >= 0 ? float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture) : 2.5f;
        int j = System.Array.IndexOf(a, "-shotDir");
        Apply(drop, j >= 0 ? a[j + 1] : null);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Apply(float drop, string shotDir)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (shotDir != null) Shots(shotDir, "truoc");

        if (drop <= 0f) { Debug.Log("[Level5BackgroundDrop] drop<=0: chỉ chụp ảnh, không sửa scene"); return; }
        int moved = 0, holders = 0;
        foreach (var go in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList())
        {
            string n = go.name;
            if (!(n.StartsWith("Far") || n.StartsWith("Mid") || n.StartsWith("Near"))) continue;
            if (go.GetComponentInChildren<SpriteRenderer>(true) == null) continue;
            if (go.transform.Cast<Transform>().Any(c => c.name.StartsWith("BgDrop_"))) continue;
            holders++;
            foreach (Transform c in go.transform)
            {
                if (c.name != "Tile") continue;
                c.position += Vector3.down * drop;
                moved++;
            }
            var mark = new GameObject("BgDrop_" + drop.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
            mark.transform.SetParent(go.transform, false);
        }
        Debug.Log("[Level5BackgroundDrop] đã hạ " + moved + " ô nền thuộc " + holders + " lớp, " + drop + " ô");
        if (moved > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if (shotDir != null) Shots(shotDir, "sau");
    }

    static void Shots(string dir, string tag)
    {
        Directory.CreateDirectory(dir);
        var masks = Object.FindObjectsByType<SpriteMask>(FindObjectsSortMode.None)
            .Where(m => m.gameObject.name == "BackgroundMask").OrderBy(m => m.transform.position.x).ToList();
        var camGo = new GameObject("TmpShotCam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 8f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        int k = 0;
        foreach (var m in masks)
        {
            if (k >= 6) break;
            var b = m.transform.position;
            var size = new Vector2(m.sprite.bounds.size.x * m.transform.localScale.x, m.sprite.bounds.size.y * m.transform.localScale.y);
            float floor = b.y - size.y * 0.5f;
            camGo.transform.position = new Vector3(b.x, floor + 6.5f, -10f);
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, tag + "_phong" + k + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            k++;
        }
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(camGo);
    }
}

public static class CreditsFix
{
    public static void Run()
    {
        const string now = "Hiệu ứng và nhạc ngắn: Kenney (kenney.nl), CC0\nNhạc nền: OpenGameArt.org";
        foreach (var path in new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Ending.unity" })
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int n = 0;
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var s = t.text.Replace("Tổng hợp nguyên bản bởi đội ngũ phát triển", now).Replace("Tổng hợp riêng cho trò chơi", now);
                if (s == t.text) continue;
                t.text = s;
                UnityEditor.EditorUtility.SetDirty(t);
                n++;
            }
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new UnityEditor.SerializedObject(mb);
                var it = so.GetIterator();
                bool changed = false;
                while (it.NextVisible(true))
                {
                    if (it.propertyType != UnityEditor.SerializedPropertyType.String) continue;
                    var s = it.stringValue.Replace("Tổng hợp nguyên bản bởi đội ngũ phát triển", now).Replace("Tổng hợp riêng cho trò chơi", now);
                    if (s != it.stringValue) { it.stringValue = s; changed = true; n++; }
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            Debug.Log("[Credits] " + path + ": sửa " + n + " chỗ");
        }
    }
}
