using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Linq;
using System;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

[InitializeOnLoad]
public static class LevelAudit
{
    const string Flag = "LAudit.Running";
    const string ErrKey = "LAudit.Errors";
    const string BackupKey = "LAudit.SaveBackup";

    static IEnumerator routine;
    static float waitUntil;

    static LevelAudit()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
    }

    public static void RunFromCommandLine()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-auditScene");
        string scene = i >= 0 && i + 1 < args.Length ? args[i + 1] : Level4Builder.ScenePath;
        SessionState.SetString(BackupKey, PlayerPrefs.HasKey("save_test_v1") ? PlayerPrefs.GetString("save_test_v1") : "");
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Log(string s) => Debug.Log("[Audit] " + s);
    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Log((ok ? "OK   " : "FAIL ") + what);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (routine == null) { routine = Test(); waitUntil = Time.realtimeSinceStartup + 1.5f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        bool more;
        try { more = routine.MoveNext(); }
        catch (System.Exception e) { Check(false, "Ngoại lệ: " + e.Message); more = false; }
        if (!more) { Finish(); return; }
        waitUntil = Time.realtimeSinceStartup + (routine.Current is float f ? f : 0f);
    }

    static string P(Vector2 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";
    static int Ground => LayerMask.GetMask("Ground");
    static bool InSolid(Vector2 p) => Physics2D.OverlapPointAll(p, Ground).Any(c => !c.isTrigger && c.GetComponent<PlatformEffector2D>() == null);

    static IEnumerator Test()
    {
        PlayerController.Instance.GetComponent<PlayerHealth>().SetInvulnerable(9999f);
        Physics2D.SyncTransforms();

        var winds = Object.FindObjectsByType<WindZone>(FindObjectsSortMode.None).Select(w => w.GetComponent<Collider2D>().bounds).ToArray();
        var coins = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Where(p => p.kind == PickupKind.Coin).ToArray();
        int bad = 0;
        int lvl = LevelInfo.Current != null ? LevelInfo.Current.levelIndex : 0;
        float reach = lvl >= 4 ? 6.3f : 4.3f;
        foreach (var c in coins)
        {
            Vector2 p = c.transform.position;
            if (InSolid(p)) { bad++; Check(false, "Xu lọt trong đất " + P(p)); continue; }
            float h = 99f;
            for (float dx = -3f; dx <= 3.01f; dx += 0.5f)
            {
                var hit = Physics2D.Raycast(p + new Vector2(dx, 0f), Vector2.down, 30f, Ground);
                if (hit.collider != null && hit.distance > 0.05f) h = Mathf.Min(h, p.y - hit.point.y);
            }
            foreach (var mp in Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None))
            {
                var c0 = (Vector2)mp.transform.position;
                if (Mathf.Abs(p.x - c0.x) <= mp.amplitude + 2f && p.y > c0.y) h = Mathf.Min(h, p.y - c0.y);
            }
            foreach (var bud in Object.FindObjectsByType<WaterBud>(FindObjectsSortMode.None))
                if (Mathf.Abs(p.x - bud.transform.position.x) <= 3f && p.y > bud.transform.position.y) h = Mathf.Min(h, p.y - bud.transform.position.y - 0.5f);
            bool overPad = Object.FindObjectsByType<BouncePad>(FindObjectsSortMode.None).Any(bp => Mathf.Abs(p.x - bp.transform.position.x) <= 1.5f && p.y > bp.transform.position.y);
            bool inWind = winds.Any(b => b.Contains(new Vector3(p.x, p.y, b.center.z)));
            bool swim = Object.FindObjectsByType<WaterVolume>(FindObjectsSortMode.None).Select(w => w.GetComponent<Collider2D>().bounds)
                .Any(b => p.x >= b.min.x - 1.5f && p.x <= b.max.x + 1.5f && p.y >= b.min.y && p.y <= b.max.y + 2.5f);
            if (h > reach && !inWind && !overPad && !swim) { bad++; Check(false, "Xu treo cao " + h.ToString("0.0") + " ô so với chỗ đứng bên dưới " + P(p)); }
        }
        Check(bad == 0, "Đã soát " + coins.Length + " xu đặt sẵn: " + bad + " xu lỗi");

        var boxes = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).ToArray();
        foreach (var b in boxes) b.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword, origin = b.transform.position });
        yield return 2.5f;
        Physics2D.SyncTransforms();
        var drops = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Where(p => p.name.Contains("(Clone)")).ToArray();
        int badDrop = 0;
        foreach (var d in drops)
            if (InSolid(d.transform.position)) { badDrop++; Check(false, "Đồ rơi lọt vào tường " + d.name + " " + P(d.transform.position)); }
        Check(badDrop == 0 && drops.Length > 0, "Mở " + boxes.Length + " rương / bình, " + drops.Length + " món rơi ra: " + badDrop + " món lọt tường");
        Log("Số quái trong màn: " + Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length);
    }

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Log(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        SessionState.SetBool(Flag, false);
        routine = null;
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            var backup = SessionState.GetString(BackupKey, "");
            if (string.IsNullOrEmpty(backup)) PlayerPrefs.DeleteKey("save_test_v1"); else PlayerPrefs.SetString("save_test_v1", backup);
            PlayerPrefs.Save();
            EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
        EditorApplication.delayCall += Restore;
    }
}

public static class LevelSnapshot
{
    [MenuItem("Tools/Game/Chụp ảnh Màn 1 (kiểm tra bố cục)", priority = 20)]
    public static void Shoot()
    {
        string dir = Arg("-shotDir") ?? Path.GetFullPath("Library/LevelShots");
        Directory.CreateDirectory(dir);
        EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);

        var go = new GameObject("ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.09f, 0.12f, 0.18f);

        Render(cam, new Rect(-16f, -48f, 294f, 110f), 6, Path.Combine(dir, "00_overview.png"));
        int i = 1;
        foreach (var room in Level1Builder.RoomRects())
            Render(cam, new Rect(room.rect.x, room.rect.y, room.rect.width, room.rect.height), 20, Path.Combine(dir, i++.ToString("00") + "_" + room.id + ".png"));

        UnityEngine.Object.DestroyImmediate(go);
        Debug.Log("[Snapshot] Đã lưu ảnh vào " + dir);
    }

    public static void ShootHud()
    {
        string dir = Arg("-shotDir") ?? Path.GetFullPath("Library/LevelShots");
        Directory.CreateDirectory(dir);
        EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        var go = new GameObject("ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.6f, 0.51f, 0.5f);
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;

        var banner = canvas.transform.Find("Banner");
        banner.GetComponent<CanvasGroup>().alpha = 1f;
        banner.GetComponentInChildren<TMPro.TMP_Text>().text = "Ấn Nước: bom thành Bom Nước (K), kích hoạt được pha lê";
        canvas.transform.Find("BossBar/Root").gameObject.SetActive(true);
        canvas.transform.Find("BossBar/Root/Name").GetComponent<TMPro.TMP_Text>().text = "Thủ Hộ Nước";
        var shop = canvas.transform.Find("ShopPanel").gameObject;
        var pause = canvas.transform.Find("PausePanel").gameObject;

        shop.SetActive(true); pause.SetActive(false);
        RenderScreen(cam, canvas, Path.Combine(dir, "hud_shop.png"));
        shop.SetActive(false); pause.SetActive(true);
        RenderScreen(cam, canvas, Path.Combine(dir, "hud_pause.png"));
        shop.SetActive(false); pause.SetActive(false);
        RenderScreen(cam, canvas, Path.Combine(dir, "hud_play.png"));
        UnityEngine.Object.DestroyImmediate(go);
        Debug.Log("[Snapshot] Đã chụp HUD vào " + dir);
    }

    public static void RenderScreen(Camera cam, Canvas canvas, string path)
    {
        const int w = 1920, h = 1080;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.aspect = (float)w / h;
        Canvas.ForceUpdateCanvases();
        foreach (var t in canvas.GetComponentsInChildren<TMPro.TMP_Text>(true)) t.ForceMeshUpdate();
        var req = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
        else cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
    }

    static void Render(Camera cam, Rect r, int ppu, string path)
    {
        int w = Mathf.RoundToInt(r.width * ppu), h = Mathf.RoundToInt(r.height * ppu);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.orthographicSize = r.height * 0.5f;
        cam.aspect = r.width / r.height;
        cam.transform.position = new Vector3(r.center.x, r.center.y, -10f);

        var req = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
        else cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
    }

    static string Arg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }
}

[InitializeOnLoad]
public static class BombBagTest
{
    const string Flag = "BombT.Running";
    static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
    static bool started;
    static float waitUntil;

    static BombBagTest() { if (SessionState.GetBool(Flag, false)) EditorApplication.update += Tick; }

    public static void RunFromCommandLine()
    {
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (!started) { started = true; stack.Push(Play()); waitUntil = Time.realtimeSinceStartup + 2f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        while (stack.Count > 0)
        {
            var top = stack.Peek();
            bool more;
            try { more = top.MoveNext(); }
            catch (System.Exception e) { Log("Ngoại lệ: " + e); stack.Clear(); break; }
            if (!more) { stack.Pop(); continue; }
            if (top.Current is IEnumerator child) { stack.Push(child); continue; }
            waitUntil = Time.realtimeSinceStartup + (top.Current is float f ? f : 0f);
            return;
        }
        SessionState.SetBool(Flag, false);
        PlayerPrefs.DeleteKey("save_test_v1");
        EditorApplication.Exit(0);
    }

    static void Log(string s) => Debug.Log("[BombT] " + s);
    static PlayerController PC => PlayerController.Instance;

    static IEnumerator Count(string what, Vector2? at = null, int facing = 1)
    {
        for (int i = 0; i < 30 && (PC == null || PC.Locked); i++)
        {
            foreach (var s in Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None))
                typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(s, true);
            yield return 0.3f;
        }
        PC.GetComponent<PlayerHealth>().SetInvulnerable(30f);
        if (at.HasValue) { var rb = PC.GetComponent<Rigidbody2D>(); rb.linearVelocity = Vector2.zero; PC.Respawn(at.Value); rb.position = at.Value; }
        yield return 1.5f;
        GameInput.SimulateHorizontal(facing, 0.05f);
        yield return 0.4f;
        var before = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Where(p => p.fromPlayer).Select(p => p.GetInstanceID()).ToHashSet();
        var seen = new HashSet<int>();
        GameInput.SimulateBomb();
        float t0 = Time.time;
        while (Time.time - t0 < 0.5f)
        {
            foreach (var p in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                if (p.fromPlayer && !before.Contains(p.GetInstanceID())) seen.Add(p.GetInstanceID());
            yield return 0f;
        }
        var d = GameManager.Instance.Data;
        Log(what + " → ném " + seen.Count + " quả (bombBag=" + d.bombBag + " bombLevel=" + d.bombLevel + " màn " + SceneManager.GetActiveScene().name + ")");
        yield return 1.5f;
    }

    static IEnumerator WaitScene(string name)
    {
        float t = Time.realtimeSinceStartup;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup - t < 20f) yield return 0.3f;
        yield return 2.5f;
    }

    static IEnumerator Shot(string name)
    {
        var dir = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-shotDir").Skip(1).FirstOrDefault();
        if (dir == null) yield break;
        System.IO.Directory.CreateDirectory(dir);
        var cam = Camera.main;
        var rt = new RenderTexture(1280, 720, 24);
        var old = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        cam.targetTexture = old;
        RenderTexture.active = null;
    }

    static IEnumerator Volleys(string what, float seconds, float every, bool move, bool jump)
    {
        var known = new HashSet<int>(Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Select(p => p.GetInstanceID()));
        var sizes = new List<int>();
        float t0 = Time.time, nextK = 0f, nextMove = 0f, nextJump = 0.4f, dir = 1f;
        int presses = 0;
        while (Time.time - t0 < seconds)
        {
            float t = Time.time - t0;
            if (t >= nextK) { GameInput.SimulateBomb(); presses++; nextK += every; }
            if (move && t >= nextMove) { dir = -dir; GameInput.SimulateHorizontal(dir, 0.5f); nextMove += 0.8f; }
            if (jump && t >= nextJump) { GameInput.SimulateJump(); nextJump += 0.9f; }
            int fresh = 0;
            foreach (var p in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                if (p.fromPlayer && known.Add(p.GetInstanceID())) fresh++;
            if (fresh > 0) sizes.Add(fresh);
            yield return 0f;
        }
        Log(what + ": bấm K " + presses + " lần → " + sizes.Count + " lượt ném, số quả mỗi lượt: " + string.Join(" ", sizes) + (sizes.Any(s => s < 2) ? "   <<< CÓ LƯỢT CHỈ 1 QUẢ" : ""));
        yield return 2f;
    }

    static IEnumerator Mash()
    {
        yield return Count("Chưa mua");
        GameManager.Instance.Data.coins = 500;
        ShopUI.Instance.Open();
        yield return 0.3f;
        ShopUI.Instance.Buy(1);
        yield return 0.3f;
        ShopUI.Instance.Close();
        yield return 1f;
        PC.GetComponent<PlayerHealth>().SetInvulnerable(999f);
        var start = (Vector2)PC.transform.position;
        yield return Volleys("A. đứng yên, bấm K dồn dập (0,1 s)", 6f, 0.1f, false, false);
        yield return Volleys("B. bấm K đều tay (0,7 s)", 5f, 0.7f, false, false);
        yield return Volleys("C. vừa chạy vừa ném", 6f, 0.25f, true, false);
        yield return Volleys("D. vừa nhảy vừa ném", 6f, 0.25f, true, true);
        GameInput.SimulateHorizontal(1f, 0.05f);
        yield return 1.5f;
        GameInput.SimulateBomb();
        yield return 0.38f;
        yield return Shot("bom_2_qua_dang_bay");
        yield return 2f;
        GameInput.SimulateHorizontal(-1f, 4f);
        yield return 4.2f;
        yield return Volleys("E. đứng sát tường trái, ném vào tường", 3f, 0.7f, false, false);
        GameInput.SimulateHorizontal(-1f, 0.05f);
        yield return 0.3f;
        GameInput.SimulateBomb();
        yield return 0.2f;
        yield return Shot("bom_sat_tuong");
    }

    static IEnumerator Play()
    {
        if (System.Environment.GetCommandLineArgs().Contains("-mash")) { yield return Mash(); yield break; }
        yield return Count("1. Chưa mua");
        var d = GameManager.Instance.Data;
        d.coins = 500;
        ShopUI.Instance.Open();
        yield return 0.3f;
        ShopUI.Instance.Buy(1);
        yield return 0.3f;
        ShopUI.Instance.Close();
        yield return Count("2. Vừa mua Túi bom lớn");
        var start = (Vector2)PC.transform.position;
        yield return Count("3. Quay sang trái", start, -1);

        PC.GetComponent<PlayerHealth>().SetInvulnerable(0f);
        typeof(PlayerHealth).GetField("invulnerableUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(PC.GetComponent<PlayerHealth>(), 0f);
        PC.GetComponent<PlayerHealth>().TakeHit(new HitInfo { damage = 99, source = HitSource.Enemy, origin = PC.transform.position });
        yield return 6f;
        yield return Count("4. Chết rồi hồi sinh");

        GameManager.Instance.Go(GameManager.MenuScene, false);
        yield return WaitScene(GameManager.MenuScene);
        GameManager.Instance.Continue();
        yield return WaitScene("Level1");
        yield return Count("5. Về menu rồi Tiếp tục");

        for (int lv = 2; lv <= 5; lv++)
        {
            d = GameManager.Instance.Data;
            for (int i = 0; i < lv - 1; i++) d.sigils[i] = true;
            GameManager.Instance.Go("Level" + lv, false);
            yield return WaitScene("Level" + lv);
            yield return Count("6. Sang Màn " + lv + " (có Ấn Nước, bom nước)");
        }
        for (int i = 1; i <= 4; i++) yield return Count("7. Ném lượt liên tiếp " + i);
    }
}

[InitializeOnLoad]
public static class BossPlayTest
{
    const string Flag = "BossT.Running", ErrKey = "BossT.Errors", BackupKey = "BossT.Save", LevelKey = "BossT.Level";
    static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
    static bool started;
    static float waitUntil;

    static BossPlayTest()
    {
        if (SessionState.GetBool(Flag, false)) EditorApplication.update += Tick;
    }

    public static void RunFromCommandLine()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-level");
        int level = i >= 0 ? int.Parse(args[i + 1]) : 1;
        SessionState.SetInt(LevelKey, level);
        SessionState.SetString(BackupKey, PlayerPrefs.HasKey("save_test_v1") ? PlayerPrefs.GetString("save_test_v1") : "");
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene("Assets/Scenes/Level" + level + ".unity", OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Log(string s) => Debug.Log("[BossT] M" + SessionState.GetInt(LevelKey, 0) + " " + s);
    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Log((ok ? "OK   " : "FAIL ") + what);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (!started) { started = true; stack.Clear(); stack.Push(Play()); waitUntil = Time.realtimeSinceStartup + 1.5f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        while (stack.Count > 0)
        {
            var top = stack.Peek();
            bool more;
            try { more = top.MoveNext(); }
            catch (System.Exception e) { Check(false, "Ngoại lệ: " + e.Message); stack.Clear(); break; }
            if (!more) { stack.Pop(); continue; }
            waitUntil = Time.realtimeSinceStartup + (top.Current is float f ? f : 0f);
            return;
        }
        Finish();
    }

    static PlayerController PC => PlayerController.Instance;
    static PlayerHealth HP => PC.GetComponent<PlayerHealth>();
    static string P(Vector2 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";
    static readonly System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

    static int lost, rescues, lastHp;
    static void TrackHp()
    {
        int c = HP.Current;
        if (c < lastHp) lost += lastHp - c;
        if (c <= 2 && !HP.Dead) { rescues++; HP.Heal(HP.Max); c = HP.Current; }
        lastHp = c;
    }

    static IEnumerator Play()
    {
        int level = SessionState.GetInt(LevelKey, 1);
        var data = GameManager.Instance.Data;
        for (int i = 0; i < 4; i++) data.sigils[i] = i < level - 1;
        data.potions = 3;
        data.bombBag = true;
        data.bombLevel = 1;
        var skip = typeof(StoryPlayer).GetField("skipAll", Priv);
        for (int i = 0; i < 20; i++)
        {
            foreach (var s in Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None)) skip.SetValue(s, true);
            yield return 0.3f;
            if (i > 12 && !PC.Locked) break;
        }

        var arena = Object.FindFirstObjectByType<BossArena>();
        if (arena == null || arena.boss == null) { Check(false, "Không tìm thấy đấu trường / boss"); yield break; }
        var boss = arena.boss;
        var area = arena.GetComponent<BoxCollider2D>().bounds;
        float sx = area.min.x + 4f;
        var hit = Physics2D.Raycast(new Vector2(sx, area.center.y), Vector2.down, 20f, LayerMask.GetMask("Ground"));
        var start = new Vector2(sx, (hit.collider != null ? hit.point.y : area.min.y) + 0.2f);
        var rb = PC.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        PC.Respawn(start);
        rb.position = start;
        for (int i = 0; i < 20 && !boss.Active; i++) yield return 0.3f;
        Check(boss.Active, "Vào đấu trường " + boss.displayName + " ở " + P(start));
        if (!boss.Active) yield break;

        var bcol = boss.GetComponent<Collider2D>();
        var hpF = typeof(BossController).GetField("hp", Priv);
        Log("     boss " + boss.maxHp + " máu · người chơi " + HP.Max + " tim · bom 2 quả");
        lost = 0; rescues = 0; lastHp = HP.Current;

        int h0 = (int)hpF.GetValue(boss);
        float t0 = Time.time, nextBomb = 0f;
        while (Time.time - t0 < 20f && !boss.Dead && !HP.Dead)
        {
            TrackHp();
            float dx = boss.transform.position.x - PC.transform.position.x;
            float dir = dx >= 0f ? 1f : -1f;
            float move = Mathf.Abs(dx) > 5.5f ? dir : Mathf.Abs(dx) < 3f ? -dir : 0f;
            if (move == 0f && PC.Facing != (int)dir) move = dir;
            if (move != 0f) GameInput.SimulateHorizontal(move, 0.08f);
            if (Time.time >= nextBomb && PC.Facing == (int)dir) { GameInput.SimulateBomb(); nextBomb = Time.time + 0.62f; }
            yield return 0.05f;
        }
        int bombDmg = h0 - (int)hpF.GetValue(boss);
        float pct = 100f * bombDmg / boss.maxHp;
        Check(!boss.Dead && pct < 30f, "Spam bom 2 quả suốt 20 giây: boss mất " + bombDmg + "/" + boss.maxHp + " máu (" + pct.ToString("0") + "%)");

        float tf = Time.time, lastAtk = 0f, lastLog = Time.time;
        while (!boss.Dead && !HP.Dead && Time.time - tf < 420f)
        {
            TrackHp();
            Vector2 p = PC.transform.position;
            float dx = bcol.bounds.center.x - p.x;
            float dir = dx >= 0f ? 1f : -1f;
            float gap = Mathf.Abs(dx) - bcol.bounds.extents.x;
            if (gap > 1.1f) GameInput.SimulateHorizontal(dir, 0.1f);
            else if (PC.Facing != (int)dir) GameInput.SimulateHorizontal(dir, 0.04f);
            bool high = bcol.bounds.min.y > p.y + 1.3f;
            if (PC.Grounded && (high ? gap < 2f : Random.value < 0.04f)) GameInput.SimulateJump();
            if (gap <= 1.4f && PC.Facing == (int)dir && Time.time - lastAtk > 0.2f) { GameInput.SimulateAttack(); lastAtk = Time.time; }
            else if (gap > 2.5f && gap < 6f && Time.time >= nextBomb) { GameInput.SimulateBomb(); nextBomb = Time.time + 1.1f; }
            if (Time.time - lastLog > 40f) { lastLog = Time.time; Log("     boss còn " + (int)hpF.GetValue(boss) + "/" + boss.maxHp + " · người " + P(p) + " · boss " + P(boss.transform.position)); }
            yield return 0.05f;
        }
        bool dead = boss == null || boss.Dead;
        float secs = Time.time - tf;
        Check(dead, "Hạ boss bằng phím: " + (dead ? "sau " + secs.ToString("0") + " giây đánh (+20 giây spam bom)" : "CHƯA hạ được sau " + secs.ToString("0") + " giây, còn " + (int)hpF.GetValue(boss) + "/" + boss.maxHp)
            + " · mất " + lost + " tim · hồi cứu " + rescues + " lần");
        yield return 3f;
    }

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Log(errors == 0 ? "KẾT QUẢ: QUA" : "KẾT QUẢ: " + errors + " lỗi");
        SessionState.SetBool(Flag, false);
        started = false;
        stack.Clear();
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            var backup = SessionState.GetString(BackupKey, "");
            if (string.IsNullOrEmpty(backup)) PlayerPrefs.DeleteKey("save_test_v1"); else PlayerPrefs.SetString("save_test_v1", backup);
            PlayerPrefs.Save();
            EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
        EditorApplication.delayCall += Restore;
    }
}

[InitializeOnLoad]
public static class Level2CoinCheck
{
    const string Flag = "L2Coin.Running";
    const string ErrKey = "L2Coin.Errors";
    const string BackupKey = "L2Coin.SaveBackup";

    static IEnumerator routine;
    static float waitUntil;

    static Level2CoinCheck()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
    }

    public static void RunFromCommandLine()
    {
        SessionState.SetString(BackupKey, PlayerPrefs.HasKey("save_test_v1") ? PlayerPrefs.GetString("save_test_v1") : "");
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(Level2Builder.ScenePath, OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Log(string s) => Debug.Log("[Coin2] " + s);
    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Log((ok ? "OK   " : "FAIL ") + what);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (routine == null) { routine = Test(); waitUntil = Time.realtimeSinceStartup + 1.5f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        bool more;
        try { more = routine.MoveNext(); }
        catch (System.Exception e) { Check(false, "Ngoại lệ: " + e.Message); more = false; }
        if (!more) { Finish(); return; }
        waitUntil = Time.realtimeSinceStartup + (routine.Current is float f ? f : 0f);
    }

    static PlayerController PC => PlayerController.Instance;
    static string P(Vector2 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";
    static int Ground => LayerMask.GetMask("Ground");

    static bool InSolid(Vector2 p) => Physics2D.OverlapPointAll(p, Ground).Any(c => !c.isTrigger && c.GetComponent<PlatformEffector2D>() == null);

    static void Move(Vector2 p)
    {
        var rb = PC.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        PC.Respawn(p);
        rb.position = p;
    }

    static IEnumerator Test()
    {
        var hp = PC.GetComponent<PlayerHealth>();
        hp.SetInvulnerable(9999f);
        Physics2D.SyncTransforms();

        var winds = Object.FindObjectsByType<WindZone>(FindObjectsSortMode.None).Select(w => w.GetComponent<Collider2D>().bounds).ToArray();
        var coins = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Where(p => p.kind == PickupKind.Coin).ToArray();
        int bad = 0;
        foreach (var c in coins)
        {
            Vector2 p = c.transform.position;
            if (InSolid(p)) { bad++; Check(false, "Xu lọt trong đất " + P(p)); continue; }
            float h = 99f;
            for (float dx = -3f; dx <= 3.01f; dx += 0.5f)
            {
                var hit = Physics2D.Raycast(p + new Vector2(dx, 0f), Vector2.down, 30f, Ground);
                if (hit.collider != null && hit.distance > 0.05f) h = Mathf.Min(h, p.y - hit.point.y);
            }
            foreach (var mp in Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None))
            {
                var c0 = (Vector2)mp.transform.position;
                if (Mathf.Abs(p.x - c0.x) <= mp.amplitude + 2f && p.y > c0.y) h = Mathf.Min(h, p.y - c0.y);
            }
            bool inWind = winds.Any(b => b.Contains(new Vector3(p.x, p.y, b.center.z)));
            if (h > 4.3f && !inWind) { bad++; Check(false, "Xu treo cao " + h.ToString("0.0") + " ô so với chỗ đứng bên dưới " + P(p)); }
        }
        Check(bad == 0, "Đã soát " + coins.Length + " xu đặt sẵn: " + bad + " xu lỗi");

        var boxes = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).ToArray();
        foreach (var b in boxes) b.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword, origin = b.transform.position });
        yield return 2.5f;
        Physics2D.SyncTransforms();
        var drops = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Where(p => p.name.Contains("(Clone)")).ToArray();
        int badDrop = 0;
        foreach (var d in drops)
            if (InSolid(d.transform.position)) { badDrop++; Check(false, "Đồ rơi từ rương / bình lọt vào tường " + d.name + " " + P(d.transform.position)); }
        Check(badDrop == 0 && drops.Length > 0, "Mở " + boxes.Length + " rương / bình, " + drops.Length + " món rơi ra: " + badDrop + " món lọt tường");

        foreach (var en in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (Vector2.Distance(en.transform.position, new Vector2(31f, -42f)) < 12f) Object.Destroy(en.gameObject);
        Move(new Vector2(30.6f, -42.8f));
        yield return 0.8f;
        float y0 = PC.transform.position.y;
        GameInput.SimulateJump();
        yield return 0.28f;
        GameInput.SimulateJump();
        yield return 1.4f;
        float y1 = PC.transform.position.y;
        Check(PC.Grounded && y1 > -40.3f, "Thang Lòng đất: từ ván " + y0.ToString("0.0") + " nhảy đôi lên ván " + y1.ToString("0.0"));
        GameInput.SimulateJump();
        yield return 0.28f;
        GameInput.SimulateJump();
        yield return 1.4f;
        float y2 = PC.transform.position.y;
        Check(y2 > -36.5f, "Thang Lòng đất: lên tiếp qua lỗ trần vào Phòng pha lê (y " + y2.ToString("0.0") + ")");

        Move(new Vector2(61f, -58.8f));
        yield return 1.5f;
        var crusher = Object.FindObjectsByType<Crusher>(FindObjectsSortMode.None).OrderBy(c => Vector2.Distance(c.transform.position, new Vector2(59f, -53f))).First();
        var cam = Camera.main;
        float top = cam.transform.position.y + cam.orthographicSize;
        Check(crusher.block.position.y < top - 0.5f, "Khối nghiền bờ xa Lòng đất nằm trong khung hình khi đứng ở sàn (khối y=" + crusher.block.position.y.ToString("0.0") + ", mép trên khung " + top.ToString("0.0") + ")");
    }

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Log(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        SessionState.SetBool(Flag, false);
        routine = null;
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            var backup = SessionState.GetString(BackupKey, "");
            if (string.IsNullOrEmpty(backup)) PlayerPrefs.DeleteKey("save_test_v1"); else PlayerPrefs.SetString("save_test_v1", backup);
            PlayerPrefs.Save();
            EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
        EditorApplication.delayCall += Restore;
    }
}

[InitializeOnLoad]
public static class Level5PlayBot
{
    const string Flag = "Bot5.Running";
    const string ErrKey = "Bot5.Errors";
    const string BackupKey = "Bot5.SaveBackup";

    static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
    static bool started;
    static float waitUntil;

    static Level5PlayBot()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
    }

    public static void RunFromCommandLine()
    {
        SessionState.SetString(BackupKey, PlayerPrefs.HasKey("save_test_v1") ? PlayerPrefs.GetString("save_test_v1") : "");
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(Level5Builder.ScenePath, OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Log(string s) => Debug.Log("[Bot5] " + s);
    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Log((ok ? "OK   " : "FAIL ") + what);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (!started) { started = true; stack.Clear(); stack.Push(Play()); waitUntil = Time.realtimeSinceStartup + 1.5f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        while (stack.Count > 0)
        {
            var top = stack.Peek();
            bool more;
            try { more = top.MoveNext(); }
            catch (System.Exception e) { Check(false, "Ngoại lệ: " + e.Message + " @ " + e.StackTrace.Split('\n').FirstOrDefault()); stack.Clear(); break; }
            if (!more) { stack.Pop(); continue; }
            if (top.Current is IEnumerator child) { stack.Push(child); continue; }
            waitUntil = Time.realtimeSinceStartup + (top.Current is float f ? f : 0f);
            return;
        }
        Finish();
    }

    static PlayerController PC => PlayerController.Instance;
    static PlayerHealth HP => PC.GetComponent<PlayerHealth>();
    static Rigidbody2D RB => PC.GetComponent<Rigidbody2D>();
    static Vector2 Pos => PC.transform.position;
    static string P(Vector2 v) => "(" + v.x.ToString("0.0") + ", " + v.y.ToString("0.0") + ")";
    static int Ground => LayerMask.GetMask("Ground");

    static int damageTaken, nearDeaths, lastHp;
    static readonly Dictionary<string, int> hurtBy = new Dictionary<string, int>();
    static string Culprit()
    {
        var p = Pos;
        var list = new List<(string, float)>();
        void Add<T>(string label) where T : Component
        {
            foreach (var c in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
                if (c != null) { float d = Vector2.Distance(c.transform.position, p); if (d < 4f) list.Add((label + (typeof(T) == typeof(EnemyBase) ? " " + c.name.Replace("(Clone)", "").Split((char)32)[0] : ""), d)); }
        }
        Add<EnemyBase>("quái"); Add<SeedMine>("mầm nổ"); Add<ThornTendril>("roi rễ"); Add<Projectile>("đạn"); Add<EnemyBomb>("bom goblin");
        Add<KillZone>("đầm / hố"); Add<Hazard>("vật gây hại");
        if (PC.LastFallDamage > 0 && list.Count == 0) return "rơi cao";
        return list.Count == 0 ? "không rõ" : list.OrderBy(x => x.Item2).First().Item1;
    }
    static float segStart;
    static void TrackHp()
    {
        int cur = HP.Current;
        if (cur < lastHp)
        {
            damageTaken += lastHp - cur;
            string who = Culprit();
            hurtBy[who] = (hurtBy.TryGetValue(who, out var n) ? n : 0) + (lastHp - cur);
        }
        if (cur <= 2 && !HP.Dead) { nearDeaths++; HP.Heal(HP.Max); cur = HP.Current; }
        lastHp = cur;
    }

    static bool SolidAt(Collider2D c) => c != null && !c.isTrigger && c.GetComponent<PlatformEffector2D>() == null;
    static bool GroundBelow(float x, float y, float depth)
    {
        foreach (var h in Physics2D.RaycastAll(new Vector2(x, y), Vector2.down, depth, Ground))
            if (h.collider != null && !h.collider.isTrigger) return true;
        return false;
    }
    static bool WallAhead(float dir)
    {
        if (dir == 0f) return false;
        foreach (var h in Physics2D.RaycastAll(Pos + Vector2.up * 0.5f, Vector2.right * dir, 0.9f, Ground))
            if (SolidAt(h.collider)) return true;
        return false;
    }
    static bool HazardAhead(float dir)
    {
        foreach (var c in Physics2D.OverlapBoxAll(Pos + new Vector2(dir * 1.4f, -1.2f), new Vector2(1f, 2f), 0f))
            if (c.isTrigger && c.GetComponent<KillZone>() != null) return true;
        return false;
    }

    static float lastAttack;
    static IEnumerator Fight(float dir)
    {
        var foe = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None)
            .Where(e => e != null && e.isActiveAndEnabled && Mathf.Abs(e.transform.position.y - Pos.y) < 1.6f && Mathf.Abs(e.transform.position.x - Pos.x) < 2.0f)
            .OrderBy(e => Mathf.Abs(e.transform.position.x - Pos.x)).FirstOrDefault();
        if (foe == null || Time.time - lastAttack < 0.28f) yield break;
        float fd = Mathf.Sign(foe.transform.position.x - Pos.x);
        GameInput.SimulateHorizontal(fd, 0.04f);
        yield return 0.05f;
        GameInput.SimulateAttack();
        lastAttack = Time.time;
        yield return 0.1f;
    }

    static bool Obstacle(float dir, out Breakable b)
    {
        b = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None)
            .Where(x => x != null && Mathf.Abs(x.transform.position.y - Pos.y) < 2.5f && (x.transform.position.x - Pos.x) * dir > 0f && Mathf.Abs(x.transform.position.x - Pos.x) < 2.2f)
            .FirstOrDefault();
        return b != null;
    }

    static IEnumerator GoTo(string what, Vector2 target, bool needY = false, float timeout = 40f, float tol = 0.7f, bool noJump = false)
    {
        float t0 = Time.time, stuckT = Time.time;
        Vector2 stuckP = Pos;
        int airLeft = 0;
        float lastJump = -9f;
        bool ok = false;
        while (Time.time - t0 < timeout)
        {
            TrackHp();
            if (HP.Dead) { Check(false, what + ": nhân vật CHẾT tại " + P(Pos)); yield return 4f; yield break; }
            if (PC.Locked) { yield return 0.2f; continue; }
            Vector2 p = Pos;
            float dx = target.x - p.x, dy = target.y - p.y;
            if (Mathf.Abs(dx) < tol && (!needY || (PC.Grounded && Mathf.Abs(dy) < 1.3f))) { ok = true; break; }
            float dir = Mathf.Abs(dx) < 0.25f ? 0f : Mathf.Sign(dx);

            yield return Fight(dir);
            if (Obstacle(dir == 0f ? 1f : dir, out var blk) && PC.Grounded)
            {
                GameInput.SimulateHorizontal(dir, 0.04f);
                yield return 0.05f;
                if (blk.name.Contains("Seal")) GameInput.SimulateHeavy(); else GameInput.SimulateAttack();
                yield return 0.45f;
                continue;
            }

            GameInput.SimulateHorizontal(dir, 0.14f);
            bool wantUp = needY && dy > 1.2f && Mathf.Abs(dx) < 5f;
            if (PC.Grounded)
            {
                airLeft = 2;
                bool gap = dir != 0f && (!GroundBelow(p.x + dir * 1.1f, p.y + 0.3f, 2.6f) || HazardAhead(dir)) && !(dy < -1.5f && Mathf.Abs(dx) < 2f);
                if (!noJump && (WallAhead(dir) || gap || wantUp))
                {
                    GameInput.SimulateJump();
                    lastJump = Time.time;
                }
            }
            else if (airLeft > 0 && Time.time - lastJump > 0.22f && RB.linearVelocity.y < 1.5f)
            {
                bool overGap = dir != 0f && (!GroundBelow(p.x + dir * 0.4f, p.y, 3f) || HazardAhead(dir));
                if (overGap || (needY && dy > 0.6f) || WallAhead(dir))
                {
                    GameInput.SimulateJump();
                    lastJump = Time.time;
                    airLeft--;
                }
            }
            if (Time.time - stuckT > 4f)
            {
                if (Vector2.Distance(Pos, stuckP) < 0.4f && PC.Grounded) { GameInput.SimulateJump(); lastJump = Time.time; }
                stuckT = Time.time; stuckP = Pos;
            }
            yield return 0.05f;
        }
        GameInput.SimulateHorizontal(0f, 0.01f);
        Check(ok, what + (ok ? " tới nơi " : " KHÔNG tới được (kẹt ở ") + P(Pos) + (ok ? "" : ", cần " + P(target) + ")"));
    }

    static IEnumerator Settle(float t = 0.6f) { GameInput.SimulateHorizontal(0f, 0.01f); yield return t; }

    static IEnumerator Pad(string what, float padX, Vector2 land)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            float y0 = Pos.y;
            yield return PadOnce(what + (attempt > 0 ? " (thử lại " + attempt + ")" : ""), padX, land, attempt == 2);
            if (PC.Grounded && Pos.y > land.y - 1f) yield break;
            yield return Settle(0.5f);
        }
    }

    static IEnumerator PadOnce(string what, float padX, Vector2 land, bool report)
    {
        yield return ClearAround(4.5f);
        yield return GoTo(what + " · tới hoa nảy", new Vector2(padX, Pos.y), false, 25f, 0.25f);
        for (int k = 0; k < 6 && Mathf.Abs(Pos.x - padX) > 0.3f; k++)
        {
            GameInput.SimulateHorizontal(Mathf.Sign(padX - Pos.x), 0.06f);
            yield return 0.12f;
        }
        yield return Settle(0.5f);
        GameInput.SimulateJump();
        float t0 = Time.time;
        bool bounced = false;
        float vMin = 0f, vMax = 0f, yMax = Pos.y;
        while (Time.time - t0 < 3f)
        {
            vMin = Mathf.Min(vMin, RB.linearVelocity.y); vMax = Mathf.Max(vMax, RB.linearVelocity.y); yMax = Mathf.Max(yMax, Pos.y);
            if (RB.linearVelocity.y > 15f) { bounced = true; break; }
            yield return 0.03f;
        }
        if (!bounced)
        {
            var pads = Object.FindObjectsByType<BouncePad>(FindObjectsSortMode.None).OrderBy(b => Mathf.Abs(b.transform.position.x - padX)).First();
            var col = pads.GetComponent<Collider2D>();
            Log("     [chẩn đoán] hoa ở " + P(pads.transform.position) + " vùng " + col.bounds.min.y.ToString("0.00") + ".." + col.bounds.max.y.ToString("0.00")
                + " · người " + P(Pos) + " · vy " + vMin.ToString("0.0") + ".." + vMax.ToString("0.0") + " · cao nhất " + yMax.ToString("0.0") + " · khóa " + PC.Locked + " · đứng " + PC.Grounded);
        }
        float t1 = Time.time;
        while (Time.time - t1 < 3.5f)
        {
            float dx = land.x - Pos.x;
            bool steer = Pos.y > land.y - 1.5f || RB.linearVelocity.y < 6f;
            GameInput.SimulateHorizontal(!steer || Mathf.Abs(dx) < 0.3f ? 0f : Mathf.Sign(dx), 0.1f);
            if (PC.Grounded && Time.time - t1 > 0.4f) break;
            yield return 0.05f;
        }
        yield return Settle(0.3f);
        bool okPad = bounced && Pos.y > land.y - 1f;
        if (okPad || report) Check(okPad, what + ": hoa nảy bật lên, đáp ở " + P(Pos) + " (cần độ cao ~" + land.y.ToString("0") + ")");
        else Log("     " + what + ": chưa bật được (đang ở " + P(Pos) + "), thử lại");
    }

    static IEnumerator ClimbTo(string what, float startX, Vector2 ledge)
    {
        yield return GoTo(what + " · ra mép", new Vector2(startX, Pos.y), false, 20f, 0.3f, true);
        for (int w = 0; w < 40 && !PC.Grounded; w++) yield return 0.05f;
        yield return Settle(0.4f);
        bool ok = false;
        for (int attempt = 0; attempt < 3 && !ok; attempt++)
        {
            float t0 = Time.time;
            int jumps = 0;
            float lastJ = -9f;
            var trace = new System.Text.StringBuilder();
            float nextTrace = 0f;
            while (Time.time - t0 < 3.5f)
            {
                TrackHp();
                if (jumps < 3 && Time.time - lastJ > 0.27f && (jumps == 0 ? PC.Grounded : RB.linearVelocity.y < 3f) && Pos.y < ledge.y + 0.5f)
                {
                    GameInput.SimulateJump(); lastJ = Time.time; jumps++;
                }
                float dx = ledge.x - Pos.x;
                bool steer = Pos.y > ledge.y + 0.3f || Mathf.Abs(dx) > 3.2f;
                GameInput.SimulateHorizontal(steer && Mathf.Abs(dx) > 0.3f ? Mathf.Sign(dx) : 0f, 0.08f);
                if (Time.time - t0 >= nextTrace) { trace.Append(P(Pos) + (PC.Grounded ? "g" : "") + " "); nextTrace += 0.12f; }
                if (PC.Grounded && Time.time - t0 > 0.5f) break;
                yield return 0.04f;
            }
            for (int w = 0; w < 30 && !PC.Grounded; w++) yield return 0.05f;
            yield return Settle(0.3f);
            ok = PC.Grounded && Mathf.Abs(Pos.y - ledge.y) < 0.6f;
            if (!ok) Log("     [đường bay " + what + "] nhảy " + jumps + " lần: " + trace);
            if (!ok && attempt < 2 && Pos.y > ledge.y - 5.5f) { yield return GoTo(what + " · thử lại", new Vector2(startX, Pos.y), false, 15f, 0.3f, true); for (int w = 0; w < 40 && !PC.Grounded; w++) yield return 0.05f; yield return Settle(0.3f); }
            else if (!ok) break;
        }
        Check(ok, what + (ok ? ": leo lên được " : ": KHÔNG leo lên được, đang ở ") + P(Pos));
    }

    static IEnumerator ClearAround(float radius)
    {
        for (int i = 0; i < 60; i++)
        {
            var foe = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).FirstOrDefault(e => e != null && e.isActiveAndEnabled && Vector2.Distance(e.transform.position, Pos) < radius && Mathf.Abs(e.transform.position.y - Pos.y) < 1.6f);
            if (foe == null) yield break;
            if (Vector2.Distance(foe.transform.position, Pos) > 2.2f) { yield return 0.2f; if (i > 15) yield break; continue; }
            yield return Fight(Mathf.Sign(foe.transform.position.x - Pos.x));
            yield return 0.2f;
        }
    }

    static IEnumerator PressE(string what, float wait = 2.5f)
    {
        yield return Settle(0.4f);
        GameInput.SimulateInteract();
        yield return wait;
    }

    static IEnumerator DropThrough()
    {
        yield return Settle(0.3f);
        GameInput.SimulateDrop();
        yield return 1.2f;
    }

    static void Segment(string name)
    {
        if (segStart > 0f)
        {
            Log("     ↳ thời gian " + (Time.time - segStart).ToString("0") + " s · mất " + damageTaken + " tim" + (nearDeaths > 0 ? " · suýt chết " + nearDeaths + " lần (đã hồi)" : ""));
            if (hurtBy.Count > 0) Log("     ↳ mất máu vì: " + string.Join(", ", hurtBy.OrderByDescending(k => k.Value).Select(k => k.Key + " ×" + k.Value)));
        }
        hurtBy.Clear();
        segStart = Time.time; damageTaken = 0; nearDeaths = 0; lastHp = HP.Current;
        Log("== " + name + " ==");
    }

    static IEnumerator Play()
    {
        if (System.Environment.GetCommandLineArgs().Contains("-padsOnly")) { yield return PadsOnly(); yield break; }
        if (System.Environment.GetCommandLineArgs().Contains("-bossOnly")) { yield return BossOnly(); yield break; }
        if (System.Environment.GetCommandLineArgs().Contains("-combatOnly")) { yield return CombatOnly(); yield break; }
        var data = GameManager.Instance.Data;
        for (int i = 0; i < 4; i++) data.sigils[i] = true;
        data.potions = 3;
        float tStart = Time.time;
        bool onlyN = System.Environment.GetCommandLineArgs().Contains("-onlyN");
        var intro = Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None).FirstOrDefault(s => s.onceId == "story_l5_intro");
        float w0 = Time.time;
        while (intro != null && !intro.Playing && Time.time - w0 < 6f) yield return 0.1f;
        if (intro != null) typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(intro, true);
        for (int i = 0; i < 20 && PC.Locked; i++) yield return 0.3f;
        Check(!PC.Locked, "Bỏ qua lời dẫn truyện (Esc), điều khiển được nhân vật");

        Segment("Rễ cổng → Gốc cây");
        yield return GoTo("Vào sảnh Gốc cây", new Vector2(126f, 41f));

        if (!onlyN) {
        Segment("NHÁNH NƯỚC");
        yield return Pad("Gờ trái Gốc cây", 128f, new Vector2(123f, 55f));
        yield return GoTo("Cửa Nhánh Nước", new Vector2(112f, 55f), true);
        yield return GoTo("Qua đầm 7 ô (nhảy ba)", new Vector2(97f, 55f), true);
        yield return GoTo("Mép đầm thứ 2", new Vector2(88.8f, 55f), true, 30f, 0.4f);
        GameInput.SimulateHorizontal(-1f, 0.05f);
        yield return 0.2f;
        GameInput.SimulateBomb();
        yield return 1.2f;
        Check(Object.FindObjectsByType<WaterBud>(FindObjectsSortMode.None).Where(b => b.transform.position.x > 79f && b.transform.position.x < 88f).All(b => b.Open), "Ném bom nước: đài mầm đầm thứ 2 nở");
        yield return GoTo("Qua đầm thứ 2 trên đài mầm", new Vector2(76f, 55f), true, 12f);
        yield return GoTo("Qua trụ goblin bom + mầm nổ", new Vector2(58f, 55f), true);
        yield return GoTo("Qua đầm cuối nhánh", new Vector2(45f, 55f), true);
        yield return GoTo("Tới Bệ Nước", new Vector2(33f, 55f), true);
        yield return PressE("Đặt Ấn Nước", 3f);
        Check(data.altarsPlaced[0], "Đặt Ấn Nước vào bệ bằng phím E");
        yield return GoTo("Tới cổng về", new Vector2(38.5f, 55f), true, 15f, 0.4f);
        yield return PressE("Cổng về Gốc cây", 3f);
        Check(Pos.x > 125f && Pos.x < 150f && Pos.y < 45f, "Cổng đưa về Gốc cây " + P(Pos));

        Segment("NHÁNH ĐẤT + THUNG RỄ ĐÁ");
        yield return GoTo("Hết Nhánh Đất (3 đá phong ấn, quái)", new Vector2(224f, 41f), true, 70f);
        yield return GoTo("Gờ vào Thung rễ đá", new Vector2(233f, 41f), true);
        yield return GoTo("Xuống thung", new Vector2(243f, 31f), true);
        yield return GoTo("Qua đầm 7 ô + đá phong ấn thứ tư", new Vector2(276f, 31f), true, 50f);
        yield return Pad("Hoa nảy lên bệ cao", 279.5f, new Vector2(289f, 47f));
        yield return GoTo("Tới Bệ Đất", new Vector2(290.5f, 47f), true, 15f, 0.4f);
        yield return PressE("Đặt Ấn Đất", 3f);
        Check(data.altarsPlaced[1], "Đặt Ấn Đất vào bệ bằng phím E");
        yield return GoTo("Tới cổng về", new Vector2(286.5f, 47f), true, 15f, 0.4f);
        yield return PressE("Cổng về Gốc cây", 3f);

        }
        yield return Rescue();
        Segment("NHÁNH GIÓ");
        if (System.Environment.GetCommandLineArgs().Contains("-noFlies"))
        {
            foreach (var e in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Where(e => e.transform.position.y > 66f && e.transform.position.x > 128f && e.transform.position.x < 158f).ToArray()) Object.Destroy(e.gameObject);
            Log("     (chế độ thử địa hình: bỏ quái trong Nhánh Gió)");
        }
        yield return Pad("Hoa nảy lên lỗ trần", 141.5f, new Vector2(145.5f, 67f));
        var steps = new (string, float, Vector2)[]
        {
            ("Gờ 1", 145.4f, new Vector2(148.5f, 70f)), ("Gờ 2", 147.6f, new Vector2(138f, 73f)), ("Gờ 3", 142.5f, new Vector2(147.5f, 76f)),
            ("Gờ 4", 145.6f, new Vector2(139f, 79f)), ("Đỉnh (gờ 5)", 142.5f, new Vector2(146.5f, 82f)),
        };
        int falls = 0;
        for (int round = 0; round < 4 && Pos.y < 81f; round++)
        {
            int from = 0;
            for (int k = 0; k < steps.Length; k++) if (Pos.y >= steps[k].Item3.y - 0.5f) from = k + 1;
            for (int k = from; k < steps.Length; k++)
            {
                yield return ClimbTo(steps[k].Item1 + (round > 0 ? " (lượt " + (round + 1) + ")" : ""), steps[k].Item2, steps[k].Item3);
                if (Pos.y < steps[k].Item3.y - 0.6f) { falls++; break; }
            }
        }
        Log("     Nhánh Gió: bị rơi khỏi gờ " + falls + " lần trước khi lên đỉnh");
        yield return GoTo("Tới Bệ Gió", new Vector2(153f, 82f), true, 10f, 0.4f);
        yield return PressE("Đặt Ấn Gió", 3f);
        Check(data.altarsPlaced[2], "Đặt Ấn Gió vào bệ bằng phím E");
        yield return GoTo("Tới cổng về", new Vector2(147.5f, 82f), true, 15f, 0.4f);
        yield return PressE("Cổng về Gốc cây", 3f);

        if (onlyN) { Segment("KẾT THÚC"); yield break; }
        yield return Rescue();
        Segment("NHÁNH LỬA + LÒ RỄ SÂU");
        yield return GoTo("Lên ván gỗ trên lỗ sàn", new Vector2(131f, 41f), true, 20f, 0.4f);
        for (int i = 0; i < 3 && Pos.y > 20f; i++) yield return DropThrough();
        Check(Pos.y < 21f, "Xuống Nhánh Lửa bằng phím S qua các ván gỗ " + P(Pos));
        yield return GoTo("Qua 3 bụi gai + mầm nổ + roi rễ", new Vector2(186f, 19f), true, 70f);
        yield return GoTo("Xuống lỗ sàn vào Lò rễ sâu", new Vector2(189f, 12f), false, 15f, 0.5f);
        for (int i = 0; i < 4 && Pos.y > -5f; i++) { yield return Settle(0.8f); if (PC.Grounded) yield return DropThrough(); }
        Check(Pos.y < -5f, "Xuống đáy Lò rễ sâu " + P(Pos));
        yield return GoTo("Qua đầm + bụi gai + Goblin Giáp", new Vector2(146f, -7f), true, 70f);
        yield return GoTo("Tới Bệ Lửa", new Vector2(144.5f, -7f), true, 10f, 0.4f);
        yield return PressE("Đặt Ấn Lửa", 3f);
        Check(data.altarsPlaced[3], "Đặt Ấn Lửa vào bệ bằng phím E");
        yield return GoTo("Tới cổng về", new Vector2(148.5f, -7f), true, 15f, 0.4f);
        yield return PressE("Cổng về Gốc cây", 3f);

        yield return Rescue();
        Segment("RÀO RỄ → ĐẤU TRƯỜNG");
        for (int i = 0; i < 4; i++) if (!data.altarsPlaced[i]) Log("     (bệ " + i + " chưa đặt → rào rễ phải còn đóng)");
        yield return 6f;
        for (int i = 0; i < 20 && PC.Locked; i++) yield return 0.5f;
        yield return Pad("Hoa nảy lên gờ phải", 149.5f, new Vector2(156f, 59f));
        yield return GoTo("Qua rào rễ vào đấu trường", new Vector2(180f, 59f), true, 25f);
        bool allPlaced = data.altarsPlaced.All(x => x);
        {
            var bossA = Object.FindFirstObjectByType<BossController>();
            var arena = Object.FindFirstObjectByType<BossArena>();
            var acol = arena != null ? arena.GetComponent<BoxCollider2D>() : null;
            var pcol = PC.GetComponent<Collider2D>();
            Log("     [chẩn đoán đấu trường] boss " + (bossA != null) + " active " + (bossA != null && bossA.Active) + " · arena bật " + (arena != null && arena.isActiveAndEnabled)
                + " · vùng " + (acol != null ? acol.bounds.min + ".." + acol.bounds.max : "-") + " · người " + (pcol != null ? pcol.bounds.min + ".." + pcol.bounds.max : "-")
                + " · chạm " + (acol != null && pcol != null && acol.IsTouching(pcol)) + " · started " + (arena != null ? typeof(BossArena).GetField("started", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(arena) : "-")
                + " · tầng người " + LayerMask.LayerToName(PC.gameObject.layer) + "/" + LayerMask.LayerToName(pcol.gameObject.layer) + " · tầng vùng " + (arena != null ? LayerMask.LayerToName(arena.gameObject.layer) : "-"));
        }
        if (!allPlaced) Check(Pos.x < 157f, "Chưa đủ 4 Ấn: rào rễ chặn, không vào được đấu trường " + P(Pos));
        yield return 4f;
        var boss = Object.FindFirstObjectByType<BossController>();
        if (allPlaced) Check(boss != null && boss.Active, "Vào đấu trường: boss Cây Nguồn bắt đầu");
        if (allPlaced && boss != null && boss.Active && !System.Environment.GetCommandLineArgs().Contains("-noBoss")) yield return BossFight(boss);
        Segment("KẾT THÚC");
        Log("TỔNG THỜI GIAN (bot, chưa tính đánh boss): " + ((Time.time - tStart) / 60f).ToString("0.0") + " phút");
        string dir = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-shotDir").Skip(1).FirstOrDefault();
        if (dir != null) { System.IO.Directory.CreateDirectory(dir); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "bot_end.png")); }
    }

    static IEnumerator Rescue()
    {
        if (Pos.x > 118f && Pos.x < 165f && Pos.y > 39f && Pos.y < 46f) yield break;
        Log("     [cứu] chặng trước không về được sảnh → đưa về Gốc cây để thử tiếp");
        var rb = RB; rb.linearVelocity = Vector2.zero; PC.Respawn(new Vector2(136f, 41.2f)); rb.position = new Vector2(136f, 41.2f);
        lastHp = HP.Current;
        yield return 1f;
    }

    static IEnumerator BossFight(BossController boss)
    {
        Segment("BOSS CÂY NGUỒN (bot đánh bằng phím)");
        var hpField = typeof(BossController).GetField("hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var bcol = boss.GetComponent<Collider2D>();
        Log("     boss " + P(boss.transform.position) + " vùng trúng đòn " + bcol.bounds.min + ".." + bcol.bounds.max + " · tầm chém người chơi ~1.7 ô trước mặt");
        float bt0 = Time.time, lastLog = 0f, lastBomb = 0f, lastHit = 0f;
        int startHp = (int)hpField.GetValue(boss), lastHpSeen = startHp, hitsLanded = 0;
        bool dead = false;
        while (Time.time - bt0 < 420f)
        {
            TrackHp();
            if (boss.Dead) { dead = true; break; }
            if (HP.Dead) { Check(false, "BOSS: nhân vật CHẾT tại " + P(Pos)); yield return 4f; break; }
            int bhp = (int)hpField.GetValue(boss);
            if (bhp < lastHpSeen) { hitsLanded += lastHpSeen - bhp; lastHit = Time.time; }
            lastHpSeen = bhp;
            float edge = bcol.bounds.min.x - Pos.x;
            float bdir = 1f;
            yield return Fight(bdir);
            if (edge > 1.2f) GameInput.SimulateHorizontal(bdir, 0.12f);
            if (boss.Resting)
            {
                if (edge <= 1.5f && Time.time - lastAttack > 0.28f) { GameInput.SimulateHorizontal(bdir, 0.04f); GameInput.SimulateAttack(); lastAttack = Time.time; }
                else if (edge > 5f && Time.time - lastBomb > 1.1f) { GameInput.SimulateBomb(); lastBomb = Time.time; }
            }
            else if (PC.Grounded && Random.value < 0.05f) GameInput.SimulateJump();
            if (Time.time - lastLog > 30f) { lastLog = Time.time; Log("     boss còn " + bhp + "/" + boss.maxHp + " máu (pha " + boss.Phase + ") · bot " + HP.Current + "/" + HP.Max + " tim · " + P(Pos) + " · mép boss cách " + edge.ToString("0.0")); }
            yield return 0.05f;
        }
        Segment("HẾT TRẬN BOSS");
        Check(dead, "Đánh bại Cây Nguồn bằng phím trong " + (Time.time - bt0).ToString("0") + " giây (đánh trúng " + hitsLanded + " máu, boss còn " + (int)hpField.GetValue(boss) + "/" + boss.maxHp + ")");
        if (dead)
        {
            float f0 = Time.time;
            foreach (var sp0 in Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None)) typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(sp0, true);
            System.Func<UnityEngine.SceneManagement.Scene> scn = UnityEngine.SceneManagement.SceneManager.GetActiveScene;
            while (scn().name != "Ending" && Time.time - f0 < 150f)
            {
                foreach (var sp1 in Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None)) if (sp1.Playing) typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(sp1, true);
                yield return 0.5f;
            }
            Check(scn().name == "Ending", "Sau boss: cảnh hồi sinh → lời kết → cảnh Kết (" + (Time.time - f0).ToString("0") + " giây), đang ở " + scn().name);
            yield return 5f;
            Check(Object.FindFirstObjectByType<CreditsRoll>() != null, "Cảnh Kết: danh sách thực hiện cuộn");
        }
    }

    static IEnumerator BossOnly()
    {
        var data = GameManager.Instance.Data;
        for (int i = 0; i < 4; i++) { data.sigils[i] = true; data.altarsPlaced[i] = true; }
        data.potions = 3;
        var intro = Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None).FirstOrDefault(s => s.onceId == "story_l5_intro");
        yield return 4f;
        if (intro != null) typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(intro, true);
        for (int i = 0; i < 20 && PC.Locked; i++) yield return 0.3f;
        var rb0 = RB; rb0.linearVelocity = Vector2.zero; PC.Respawn(new Vector2(172f, 59.2f)); rb0.position = new Vector2(172f, 59.2f);
        yield return 2f;
        var boss = Object.FindFirstObjectByType<BossController>();
        Check(boss != null && boss.Active, "Vào đấu trường: boss bắt đầu");
        if (boss != null) yield return BossFight(boss);
    }

    static IEnumerator CombatOnly()
    {
        var data = GameManager.Instance.Data;
        for (int i = 0; i < 4; i++) data.sigils[i] = true;
        data.sigils[3] = false;
        data.bombLevel = 3; data.bombBag = true;
        var intro = Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None).FirstOrDefault(s => s.onceId == "story_l5_intro");
        yield return 4f;
        if (intro != null) typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(intro, true);
        for (int i = 0; i < 20 && PC.Locked; i++) yield return 0.3f;
        HP.SetInvulnerable(9999f);

        var rb0 = RB; rb0.linearVelocity = Vector2.zero; PC.Respawn(new Vector2(126f, 41.2f)); rb0.position = new Vector2(126f, 41.2f);
        yield return 1f;
        var slimePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Slime.prefab");
        if (slimePrefab == null) { Check(false, "Không tìm thấy Slime.prefab"); yield break; }
        var foe = Object.Instantiate(slimePrefab, new Vector3(127.6f, 41f, 0f), Quaternion.identity);
        var eb = foe.GetComponent<EnemyBase>();
        eb.contactDamage = 0; eb.patrolSpeed = 0f; eb.chaseSpeed = 0f; eb.sightRange = 0f;
        foe.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll;
        var hpF = typeof(EnemyBase).GetField("hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        yield return 0.5f;
        hpF.SetValue(eb, 9999);
        int h0 = (int)hpF.GetValue(eb);
        foreach (float gap in new[] { 0.10f, 0.18f, 0.25f })
        {
            yield return 1.2f;
            int hh0 = (int)hpF.GetValue(eb);
            var tl = new System.Text.StringBuilder(); float tl0 = Time.realtimeSinceStartup; int lastSeen = hh0;
            for (int i = 0; i < 3; i++)
            {
                GameInput.SimulateAttack();
                float endT = Time.realtimeSinceStartup + gap;
                while (Time.realtimeSinceStartup < endT) { int c2 = (int)hpF.GetValue(eb); if (c2 < lastSeen) { tl.Append("[" + (Time.realtimeSinceStartup - tl0).ToString("0.00") + "s:-" + (lastSeen - c2) + "] "); lastSeen = c2; } yield return null; }
                tl.Append("(bấm " + (i + 1) + " ở " + (Time.realtimeSinceStartup - tl0).ToString("0.00") + "s) ");
            }
            float endW = Time.realtimeSinceStartup + 1.0f;
            while (Time.realtimeSinceStartup < endW) { int c3 = (int)hpF.GetValue(eb); if (c3 < lastSeen) { tl.Append("[" + (Time.realtimeSinceStartup - tl0).ToString("0.00") + "s:-" + (lastSeen - c3) + "] "); lastSeen = c3; } yield return null; }
            Log("     [diễn biến cách " + gap.ToString("0.00") + "] " + tl);
            int dmgG = hh0 - (int)hpF.GetValue(eb);
            Check(dmgG >= 4, "Bấm J ba lần cách " + gap.ToString("0.00") + " s: ra " + dmgG + " sát thương (đủ chuỗi 1+1+2 = 4)");
        }
        h0 = (int)hpF.GetValue(eb);
        h0 = (int)hpF.GetValue(eb);
        float t0 = Time.time;
        var combatC = PC.GetComponent<PlayerCombat>();
        int lastH = h0; var trace2 = new System.Text.StringBuilder();
        float tn = 0f;
        while (Time.time - t0 < 4f)
        {
            GameInput.SimulateAttack();
            yield return 0.12f;
            if (Time.time - t0 >= tn) { int cur2 = (int)hpF.GetValue(eb); trace2.Append("[" + (Time.time - t0).ToString("0.0") + "s: -" + (lastH - cur2) + " busy=" + combatC.Busy + " x=" + Pos.x.ToString("0.0") + " ts=" + Time.timeScale + "] "); lastH = cur2; tn += 0.5f; }
        }
        Log("     [nhịp chém] " + trace2);
        yield return 0.6f;
        int dmg4 = h0 - (int)hpF.GetValue(eb);
        Log("     chém J liên tục 4 s: " + dmg4 + " sát thương (" + (dmg4 / 4f).ToString("0.0") + " / giây)");
        Check(PC.Grounded && Mathf.Abs(Pos.x - 126f) < 3f, "Chém liên tục không lao xuyên qua mục tiêu, nhân vật ở " + P(Pos));
        Object.Destroy(foe);

        rb0.linearVelocity = Vector2.zero; PC.Respawn(new Vector2(190f, 59.2f)); rb0.position = new Vector2(190f, 59.2f);
        yield return 2f;
        var boss = Object.FindFirstObjectByType<BossController>();
        var bossHp = typeof(BossController).GetField("hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        int b0 = (int)bossHp.GetValue(boss);
        float tb = Time.time; int throws = 0;
        while (Time.time - tb < 20f)
        {
            if (boss.Resting) { GameInput.SimulateHorizontal(1f, 0.05f); GameInput.SimulateBomb(); throws++; }
            yield return 0.65f;
        }
        int lost = b0 - (int)bossHp.GetValue(boss);
        Check(lost < b0 * 0.25f, "Spam bom (bậc 3) 20 giây vào boss cuối: chỉ mất " + lost + "/" + b0 + " máu (" + (100f * lost / b0).ToString("0") + "%), " + throws + " lượt ném");
    }

    static IEnumerator PadsOnly()
    {
        var intro = Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None).FirstOrDefault(s => s.onceId == "story_l5_intro");
        yield return 4f;
        if (intro != null) typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(intro, true);
        for (int i = 0; i < 20 && PC.Locked; i++) yield return 0.3f;
        yield return GoTo("Vào sảnh", new Vector2(126f, 41f));
        yield return Pad("Hoa 128", 128f, new Vector2(123f, 55f));
        yield return 1f;
    }

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Log(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        SessionState.SetBool(Flag, false);
        started = false;
        stack.Clear();
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            var backup = SessionState.GetString(BackupKey, "");
            if (string.IsNullOrEmpty(backup)) PlayerPrefs.DeleteKey("save_test_v1"); else PlayerPrefs.SetString("save_test_v1", backup);
            PlayerPrefs.Save();
            EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
        EditorApplication.delayCall += Restore;
    }
}
