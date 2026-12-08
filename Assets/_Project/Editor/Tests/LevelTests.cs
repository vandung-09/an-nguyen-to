using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MainMenuSmokeTest
{
    static string MusicName() => Sound.CurrentMusic != null ? Sound.CurrentMusic.name : "";

    const string Flag = "MMSmoke.Running", StepKey = "MMSmoke.Step", ReportKey = "MMSmoke.Report", ErrKey = "MMSmoke.Errors", ExitKey = "MMSmoke.Exit";

    static MainMenuSmokeTest()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    [MenuItem("Tools/Game/Kiểm thử Menu chính (Play Mode)", priority = 22)]
    public static void RunFromMenu() => Start(false);
    public static void RunFromCommandLine() => Start(true);

    static void Start(bool exit)
    {
        PlayerPrefs.DeleteAll();
        SessionState.SetBool(Flag, true);
        SessionState.SetBool(ExitKey, exit);
        SessionState.SetInt(StepKey, 0);
        SessionState.SetString(ReportKey, "");
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(MainMenuBuilder.ScenePath, OpenSceneMode.Single);
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Application.logMessageReceived -= OnLog; Application.logMessageReceived += OnLog;
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (!EditorApplication.isPlaying || (type != LogType.Error && type != LogType.Exception)) return;
        if (msg.Contains("Licensing") || msg.Contains("Curl") || msg.Contains("cloud.unity")) return;
        SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add("LỖI: " + msg.Split('\n')[0]);
    }

    static void Add(string s) { SessionState.SetString(ReportKey, SessionState.GetString(ReportKey, "") + s + "\n"); Debug.Log("[MenuSmoke] " + s); }
    static void Check(bool ok, string what) { if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1); Add((ok ? "OK   " : "FAIL ") + what); }

    static int Step { get => SessionState.GetInt(StepKey, 0); set { SessionState.SetInt(StepKey, value); stepStart = Time.realtimeSinceStartup; } }
    static float stepStart = -1f;
    static float creditsY;

    static MainMenu Menu => Object.FindFirstObjectByType<MainMenu>();
    static GameObject Selected => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (stepStart < 0f) stepStart = Time.realtimeSinceStartup;
        float dt = Time.realtimeSinceStartup - stepStart;
        var m = Menu;

        switch (Step)
        {
            case 0:
                if (dt < 2.6f) return;
                Check(m != null, "Scene MainMenu chạy, GameManager có mặt: " + (GameManager.Instance != null));
                Check(m.pressStart.gameObject.activeInHierarchy && m.blackout.alpha < 0.05f && m.title.alpha > 0.95f, "Màn chờ: tiêu đề hiện, \"Nhấn phím bất kỳ\" hiện");
                Check(MusicName() == "Nhac_Menu", "Nhạc menu đang phát (" + MusicName() + ")");
                m.SkipIntro();
                Step = 1;
                break;
            case 1:
                if (dt < 0.6f) return;
                Check(m.OnMainScreen && m.mainGroup.alpha > 0.95f, "Vào menu chính");
                Check(!m.continueButton.interactable && m.continueInfo.text.Contains("Chưa có"), "Chưa có lưu: Tiếp tục bị khóa, hiện \"Chưa có dữ liệu lưu\"");
                Check(Selected == m.newGameButton.gameObject, "Chọn sẵn nút Chơi mới (" + (Selected ? Selected.name : "null") + ")");
                m.settingsButton.onClick.Invoke();
                Step = 2;
                break;
            case 2:
            {
                if (dt < 0.3f) return;
                Check(m.settingsPanel.activeInHierarchy && Selected == m.settingsFirst.gameObject, "Mở Cài đặt, chọn sẵn thanh âm lượng nhạc");
                bool before = Settings.ScreenShake;
                m.settings.shake.Step(1);
                Check(Settings.ScreenShake != before, "Đổi Rung màn hình: " + before + " → " + Settings.ScreenShake);
                m.settings.shake.Step(1);
                m.settings.music.value = 0.4f;
                Check(Mathf.Approximately(Settings.MusicVolume, 0.4f), "Kéo âm lượng nhạc lưu vào cài đặt");
                m.settingsBack.onClick.Invoke();
                Step = 3;
                break;
            }
            case 3:
                if (dt < 0.3f) return;
                Check(!m.settingsPanel.activeInHierarchy && m.OnMainScreen && Selected == m.settingsButton.gameObject, "Quay lại từ Cài đặt, con trỏ về nút Cài đặt");
                m.creditsButton.onClick.Invoke();
                creditsY = -9999f;
                Step = 4;
                break;
            case 4:
            {
                var scroll = m.creditsPanel.GetComponent<AutoScroll>();
                if (dt < 0.3f) return;
                if (creditsY < -9000f) { creditsY = scroll.content.anchoredPosition.y; return; }
                if (dt < 2f) return;
                Check(m.creditsPanel.activeInHierarchy && scroll.content.anchoredPosition.y > creditsY + 20f, "Ghi công tự cuộn");
                m.creditsBack.onClick.Invoke();
                m.controlsButton.onClick.Invoke();
                Step = 5;
                break;
            }
            case 5:
                if (dt < 0.3f) return;
                Check(m.controlsPanel.activeInHierarchy && Selected == m.controlsBack.gameObject, "Mở bảng Điều khiển");
                m.controlsBack.onClick.Invoke();
                m.quitButton.onClick.Invoke();
                Step = 6;
                break;
            case 6:
                if (dt < 0.3f) return;
                Check(m.confirm.IsOpen && Selected == m.confirm.no.gameObject, "Thoát: hộp xác nhận mở, chọn sẵn \"Không\"");
                m.confirm.no.onClick.Invoke();
                Step = 7;
                break;
            case 7:
                if (dt < 0.3f) return;
                Check(!m.confirm.IsOpen && m.OnMainScreen, "Bấm Không: ở lại menu");
                m.newGameButton.onClick.Invoke();
                Step = 8;
                break;
            case 8:
                var story = Object.FindFirstObjectByType<StoryPlayer>();
                if (story != null && SceneManager.GetActiveScene().name == "Prologue" && dt > 2f)
                    typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(story, true);
                if (SceneManager.GetActiveScene().name != "Level1"|| PlayerController.Instance == null) { if (dt > 12f) { Check(false, "Chơi mới: không vào được Level1"); Finish(); } return; }
                if (dt < 7f) return;
                Check(true, "Chơi mới → vào Level1");
                Check(MusicName() == "Nhac_KhuRung", "Nhạc chuyển sang nhạc rừng (" + MusicName() + ")");
                Check(GameManager.HasSave, "Đã tạo dữ liệu lưu");
                GameManager.Instance.Data.coins = 37;
                GameManager.Instance.SetPaused(true);
                Object.FindFirstObjectByType<PauseMenu>().ToMenu();
                Step = 9;
                break;
            case 9:
                if (SceneManager.GetActiveScene().name != "MainMenu" || m == null) { if (dt > 12f) { Check(false, "Về menu: không quay lại MainMenu"); Finish(); } return; }
                if (dt < 3.5f) return;
                Check(Time.timeScale == 1f, "Về menu: game không còn bị dừng");
                m.SkipIntro();
                Step = 10;
                break;
            case 10:
                if (dt < 0.6f) return;
                Check(m.continueButton.interactable && Selected == m.continueButton.gameObject, "Có lưu: Tiếp tục mở khóa và được chọn sẵn");
                Check(m.continueInfo.text.Contains("Màn 1") && m.continueInfo.text.Contains("37 xu"), "Thông tin lưu: " + m.continueInfo.text);
                m.continueButton.onClick.Invoke();
                Step = 11;
                break;
            case 11:
                if (SceneManager.GetActiveScene().name != "Level1" || PlayerController.Instance == null) { if (dt > 12f) { Check(false, "Tiếp tục: không vào được Level1"); Finish(); } return; }
                if (dt < 2f) return;
                Check(GameManager.Instance.Data.coins == 37, "Tiếp tục → vào Level1 với đúng dữ liệu đã lưu");
                Finish();
                break;
        }
    }

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Add(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        File.WriteAllText(Path.GetFullPath("Logs/MainMenuSmokeTest.txt"), SessionState.GetString(ReportKey, ""));
        bool exit = SessionState.GetBool(ExitKey, false);
        SessionState.SetBool(Flag, false);
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        EditorApplication.ExitPlaymode();
        PlayerPrefs.DeleteAll();
        if (exit) EditorApplication.delayCall += () => EditorApplication.Exit(errors == 0 ? 0 : 1);
    }
}

[InitializeOnLoad]
public static class Level1SmokeTest
{
    static string MusicName() => Sound.CurrentMusic != null ? Sound.CurrentMusic.name : "";

    const string Flag = "L1Smoke.Running";
    const string StepKey = "L1Smoke.Step";
    const string StartKey = "L1Smoke.Start";
    const string ReportKey = "L1Smoke.Report";
    const string ErrKey = "L1Smoke.Errors";
    const string ExitKey = "L1Smoke.ExitWhenDone";

    static Level1SmokeTest()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    [MenuItem("Tools/Game/Kiểm thử nhanh Màn 1 (Play Mode)", priority = 21)]
    public static void RunFromMenu() => Start(false);

    public static void RunFromCommandLine() => Start(true);

    static void Start(bool exitWhenDone)
    {
        PlayerPrefs.DeleteAll();
        SessionState.SetBool(Flag, true);
        SessionState.SetBool(ExitKey, exitWhenDone);
        SessionState.SetInt(StepKey, 0);
        SessionState.SetFloat(StartKey, -1f);
        SessionState.SetString(ReportKey, "");
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(Level1Builder.ScenePath, OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (!EditorApplication.isPlaying) return;
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (msg.Contains("Licensing") || msg.Contains("Curl") || msg.Contains("cloud.unity")) return;
        SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add("LỖI: " + msg.Split('\n')[0]);
    }

    static void Add(string line)
    {
        SessionState.SetString(ReportKey, SessionState.GetString(ReportKey, "") + line + "\n");
        Debug.Log("[Smoke] " + line);
    }

    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add((ok ? "OK   " : "FAIL ") + what);
    }

    static float T => Time.realtimeSinceStartup - SessionState.GetFloat(StartKey, 0f);
    static int Step { get => SessionState.GetInt(StepKey, 0); set => SessionState.SetInt(StepKey, value); }
    static float stepStart;
    static int lastStep = -1;

    static readonly (string, Vector2)[] Spots =
    {
        ("A2", new Vector2(44f, 1.2f)), ("AC hầm", new Vector2(55f, -12.8f)), ("A3", new Vector2(77f, 1.2f)),
        ("KS bí mật", new Vector2(94f, -10.8f)), ("J", new Vector2(106f, 1.2f)), ("K1", new Vector2(106f, -5.8f)),
        ("K2 đỉnh", new Vector2(153f, -13.8f)), ("K2 đáy", new Vector2(156f, -41.8f)), ("K3 bờ", new Vector2(172.5f, -41.8f)),
        ("B1", new Vector2(112f, 17.2f)), ("B2", new Vector2(167f, 17.2f)), ("BT đỉnh", new Vector2(196f, 55.2f)),
        ("B3", new Vector2(199f, 17.2f)), ("B4", new Vector2(239f, 17.2f)), ("SA bí mật", new Vector2(-8f, 1.2f)),
        ("HB bí mật", new Vector2(100.5f, 23.2f)), ("SN gờ", new Vector2(25f, -4.8f)), ("A1 gờ nhảy đôi", new Vector2(36f, 4.2f)),
    };

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (SessionState.GetFloat(StartKey, -1f) < 0f) SessionState.SetFloat(StartKey, Time.realtimeSinceStartup);
        if (Step != lastStep) { lastStep = Step; stepStart = T; }
        float dt = T - stepStart;

        if (!hudChecked)
        {
            hudChecked = true;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.name == "Canvas HUD" && !c.gameObject.activeSelf)
                {
                    Add("CẢNH BÁO: Canvas HUD đang TẮT trong scene (khi chơi sẽ mất HUD/tạm dừng/bản đồ) — bật tạm để kiểm tra");
                    c.gameObject.SetActive(true);
                }
        }

        var pc = PlayerController.Instance;
        var data = GameManager.Instance != null ? GameManager.Instance.Data : null;

        switch (Step)
        {
            case 0:
            {
                if (dt < 1.5f) return;
                Check(GameManager.Instance != null, "GameManager tự sinh khi Play");
                Check(pc != null && pc.Grounded, "Nhân vật đứng vững ở điểm xuất phát " + Pos(pc));
                Check(pc.GetComponent<PlayerHealth>().Current == 5, "Đủ 5 tim");
                var feet = pc.visual.GetComponent<SpriteRenderer>().bounds.min.y;
                Check(Mathf.Abs(feet - pc.transform.position.y) < 0.2f, "Nhân vật đứng bằng chân trên sàn");
                var enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
                Check(enemies.All(e => Mathf.Abs(e.anim.GetComponent<SpriteRenderer>().bounds.min.y - e.transform.position.y) < 0.2f), "Mọi quái đứng bằng chân");
                var boss = Object.FindFirstObjectByType<BossController>();
                var bossSr = boss.anim.GetComponent<SpriteRenderer>();
                Check(bossSr.sprite != null && bossSr.sprite.pivot.y < 1f, "Sprite boss có pivot ở chân (không lún xuống đất)");
                Check(enemies.Length >= 20, "Có " + enemies.Length + " quái");
                Check(Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).Count(l => l.openWithE) >= 8, "Có " + Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).Count(l => l.openWithE) + " rương");
                Check(Object.FindObjectsByType<TrapSpikes>(FindObjectsSortMode.None).Length >= 9, "Có " + Object.FindObjectsByType<TrapSpikes>(FindObjectsSortMode.None).Length + " bẫy gai nhô");
                Check(Object.FindObjectsByType<Crusher>(FindObjectsSortMode.None).Length >= 3
                    && Object.FindObjectsByType<WaterCannon>(FindObjectsSortMode.None).Length >= 4
                    && Object.FindObjectsByType<FallingStalactite>(FindObjectsSortMode.None).Length >= 5
                    && Object.FindObjectsByType<Geyser>(FindObjectsSortMode.None).Length >= 1,
                    "Bẫy mới: " + Object.FindObjectsByType<Crusher>(FindObjectsSortMode.None).Length + " khối nghiền, "
                    + Object.FindObjectsByType<WaterCannon>(FindObjectsSortMode.None).Length + " vòi nước, "
                    + Object.FindObjectsByType<FallingStalactite>(FindObjectsSortMode.None).Length + " thạch nhũ, "
                    + Object.FindObjectsByType<Geyser>(FindObjectsSortMode.None).Length + " cột nước");
                Check(pc.doubleJumpFromStart, "Nhảy đôi có từ đầu");
                {
                    int ground = 1 << LayerMask.NameToLayer("Ground");
                    bool solid = true;
                    for (int sx = 273; sx <= 274; sx++)
                        for (int sy = 13; sy <= 16; sy++)
                            solid &= Physics2D.OverlapPoint(new Vector2(sx + 0.5f, sy + 0.5f), ground) != null;
                    var down = Physics2D.Raycast(new Vector2(273.9f, 20f), Vector2.down, 10f, ground);
                    Check(solid && down.collider != null && Mathf.Abs(down.point.y - 17f) < 0.1f, "Hố cũ cuối phòng boss đã lấp kín, có va chạm (đất ở y=" + (down.collider != null ? down.point.y.ToString("0.0") : "-") + ")");
                }
                float g = -Physics2D.gravity.y * pc.GetComponent<Rigidbody2D>().gravityScale;
                float reach = (pc.jumpVelocity * pc.jumpVelocity + pc.doubleJumpVelocity * pc.doubleJumpVelocity) / (2f * g);
                Check(reach >= 3.5f, "Nhảy + nhảy đôi cao tối đa " + reach.ToString("0.00") + " ô (tường cao nhất cần vượt: 3 ô)");
                Check(Object.FindObjectsByType<SeaUrchin>(FindObjectsSortMode.None).Length >= 2, "Bẫy dưới nước: nhím biển trôi ở Suối ngầm");
                Check(Object.FindObjectsByType<BubbleEmitter>(FindObjectsSortMode.None).Length >= 5, "Bong bóng: " + Object.FindObjectsByType<BubbleEmitter>(FindObjectsSortMode.None).Length + " chỗ sủi bọt");
                var empty = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).SelectMany(m => m.GetType().GetFields().Where(x => x.FieldType == typeof(AudioClip) && (AudioClip)x.GetValue(m) == null).Select(x => m.GetType().Name + "." + x.Name)).Distinct().ToList();
                Check(empty.Count == 0, "Âm thanh: mọi ô trong màn đều đã gắn file " + string.Join(", ", empty));
                Check(MusicName() == "Nhac_KhuRung", "Nhạc rừng phát khi vào màn (đang phát: " + MusicName() + ")");
                var at = Object.FindFirstObjectByType<AreaTitle>();
                Check(at != null && at.card.alpha > 0.5f && at.cardTitle.text == "SUỐI RÊU", "UI: thẻ tên màn \"MÀN 1 · SUỐI RÊU\" hiện khi vào màn");
                Check(Object.FindFirstObjectByType<Hud>().hearts.Count(h => h.enabled && h.gameObject.activeSelf) == 5, "UI: HUD hiện đúng 5 tim");
                Check(Object.FindObjectsByType<CameraZone>(FindObjectsSortMode.None).All(z => !string.IsNullOrEmpty(z.roomName)), "UI: mọi phòng có tên hiển thị");
                Shot("ui_1_title");
                Step = 1;
                break;
            }

            case 1:
            {
                int idx = Mathf.FloorToInt(dt / 1.0f);
                if (idx < Spots.Length)
                {
                    if (dt - idx * 1.0f < 0.05f) { pc.GetComponent<PlayerHealth>().SetInvulnerable(1.2f); Move(pc, Spots[idx].Item2); }
                    else if (dt - idx * 1.0f > 0.9f && !checkedRoom.Contains(idx))
                    {
                        checkedRoom.Add(idx);
                        pc.GetComponent<PlayerHealth>().SetInvulnerable(1.2f);
                        Check(pc.Grounded && Vector2.Distance(pc.transform.position, Spots[idx].Item2) < 1.5f && CameraInPlayerRoom(pc),
                            "Đứng vững + camera đúng phòng ở " + Spots[idx].Item1 + " " + Pos(pc));
                        string want = Spots[idx].Item1 == "K1" ? "Nhac_HangDong" : Spots[idx].Item1 == "B4" ? "Nhac_PhongNghi" : Spots[idx].Item1 == "A2" ? "Nhac_KhuRung" : null;
                        if (want != null) Check(MusicName() == want, "Nhạc theo vùng ở " + Spots[idx].Item1 + ": " + MusicName());
                    }
                    return;
                }
                Step = 40;
                break;
            }

            case 40:
                if (dt < 0.05f) { ResetInvuln(pc); pc.GetComponent<PlayerHealth>().RefreshMax(); Heal(pc); Move(pc, new Vector2(107.5f, 5f)); return; }
                if (dt < 1.5f) return;
                Check(pc.Grounded && pc.GetComponent<PlayerHealth>().Current == pc.GetComponent<PlayerHealth>().Max, "Rơi thấp (4 ô): không mất tim");
                Step = 41;
                break;

            case 41:
                if (dt < 0.05f) { ResetInvuln(pc); hpBefore = pc.GetComponent<PlayerHealth>().Current; Move(pc, new Vector2(107.5f, 14f)); return; }
                if (dt < 2.2f) return;
                Check(pc.GetComponent<PlayerHealth>().Current == hpBefore - 1 && Mathf.Abs(pc.transform.position.x - 107.5f) < 0.3f,
                    "Rơi cao 13 ô: mất 1 tim (" + hpBefore + " → " + pc.GetComponent<PlayerHealth>().Current + "), không bị hất văng " + Pos(pc));
                Step = 42;
                break;

            case 42:
                if (dt < 0.05f) { ResetInvuln(pc); Heal(pc); hpBefore = pc.GetComponent<PlayerHealth>().Current; Move(pc, new Vector2(194.5f, 53f)); return; }
                if (dt < 3.5f) return;
                Check(pc.GetComponent<PlayerHealth>().Current == hpBefore - 2 && pc.LastFallDamage == 2,
                    "Rơi cao 16 ô: mất 2 tim (" + hpBefore + " → " + pc.GetComponent<PlayerHealth>().Current + ") " + Pos(pc));
                ResetInvuln(pc);
                Heal(pc);
                Step = 21;
                break;

            case 21:
                if (dt < 0.05f) { ResetInvuln(pc); pc.GetComponent<PlayerHealth>().RefreshMax(); Move(pc, new Vector2(23f, -12f)); }
                if (dt < 1.2f) return;
                Shot("ui_9_swim");
                Check(pc.Swimming && pc.GetComponent<Rigidbody2D>().gravityScale < 1f && pc.transform.position.y > -16.5f,
                    "Nước trong: nhân vật bơi (trọng lực giảm, chìm chậm) " + Pos(pc));
                Step = 22;
                break;

            case 22:
                if (dt < 0.05f) Move(pc, new Vector2(28.5f, -16.5f));
                if (pc.transform.position.y > 1f || dt > 8f)
                {
                    Check(pc.transform.position.y > 1f, "Cột nước phun đẩy vọt lên A1 " + Pos(pc));
                    Step = 2;
                }
                break;

            case 2:
            {
                var wall = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).FirstOrDefault(b => b.anySource);
                if (dt < 0.05f && wall != null)
                    for (int i = 0; i < 3; i++) wall.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword });
                if (dt < 0.5f) return;
                Check(Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).All(b => !b.anySource), "Chém 3 nhát phá được vách nứt bí mật");
                Step = 3;
                break;
            }

            case 3:
            {
                var chestSA = Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None).First(l => l.openWithE && l.transform.position.x < 0f);
                if (dt < 0.05f)
                {
                    coinsBefore = data.coins;
                    chestSA.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword });
                    Move(pc, chestSA.transform.position + new Vector3(-1.5f, 0.2f));
                }
                if (dt > 1.2f && dt < 2.4f) Move(pc, chestSA.transform.position + new Vector3(-0.6f + (dt - 1.2f) * 2.5f, 0.2f));
                if (dt < 2.6f) return;
                Check(data.coins >= coinsBefore + 3, "Mở rương bí mật: nhặt được xu (" + coinsBefore + " → " + data.coins + ")");
                Step = 4;
                break;
            }

            case 4:
                if (dt < 0.05f) Move(pc, new Vector2(93.5f, 1.2f));
                if (dt < 2.5f) return;
                Check(pc.transform.position.y < -8f && pc.transform.position.x > 85f && pc.transform.position.x < 103f, "Sàn mục sụp → rơi xuống hốc bí mật KS " + Pos(pc));
                Step = 5;
                break;

            case 5:
                if (dt < 0.05f) { pc.GetComponent<PlayerHealth>().RefreshMax(); hpBefore = pc.GetComponent<PlayerHealth>().Current; ResetInvuln(pc); Move(pc, new Vector2(82f, 0.2f)); }
                if (dt < 3.5f) return;
                Check(pc.GetComponent<PlayerHealth>().Current < hpBefore, "Gai nhô theo nhịp gây sát thương (" + hpBefore + " → " + pc.GetComponent<PlayerHealth>().Current + ")");
                pc.GetComponent<PlayerHealth>().RefreshMax();
                Step = 6;
                break;

            case 6:
                if (dt < 0.05f)
                {
                    foreach (var e in Object.FindObjectsByType<MeleeEnemy>(FindObjectsSortMode.None))
                        if (e.transform.position.y < -40f && e.transform.position.x > 170f) Object.Destroy(e.gameObject);
                    Move(pc, new Vector2(174.5f, -41.8f));
                }
                if (dt < 1.2f) return;
                if (!dropped) { hpBefore = pc.GetComponent<PlayerHealth>().Current; ResetInvuln(pc); Move(pc, new Vector2(184f, -43.3f)); dropped = true; return; }
                if (dt < 2.2f) return;
                Check(pc.transform.position.x > 170f && pc.transform.position.x < 178f && pc.transform.position.y > -42.6f, "Rơi hồ độc → về bờ an toàn " + Pos(pc));
                Check(pc.GetComponent<PlayerHealth>().Current == hpBefore - 1, "Rơi hồ mất đúng 1 tim");
                Step = 7;
                break;

            case 7:
                if (dt < 0.05f)
                    foreach (var lt in Object.FindObjectsByType<LeverTarget>(FindObjectsSortMode.None))
                        if (lt.name == "FloatingStone") lt.Set(true);
                if (dt < 1.5f) return;
                var stones = Object.FindObjectsByType<LeverTarget>(FindObjectsSortMode.None).Where(l => l.name == "FloatingStone").ToArray();
                Check(stones.Length == 3 && stones.All(s => Mathf.Abs(s.transform.position.y - (-42.5f)) < 0.1f), "Ba bậc đá nổi lên ngang bờ");
                Move(pc, new Vector2(189f, -41.6f));
                Step = 8;
                break;

            case 8:
                if (dt < 0.8f) return;
                Check(data.keys[0], "Nhặt được Chìa khóa Nước");
                var portal = Resources.FindObjectsOfTypeAll<Teleport>().FirstOrDefault(t => t.name.StartsWith("Portal") && t.gameObject.scene.IsValid());
                Check(portal != null && portal.gameObject.activeInHierarchy, "Cổng tắt về Ngã ba bật sau khi tới bệ chìa");
                Step = 9;
                break;

            case 9:
                if (dt < 0.05f) Move(pc, new Vector2(255f, 17.2f));
                if (dt < 1.6f) return;
                var guardian = Object.FindFirstObjectByType<BossController>();
                Check(guardian != null && guardian.Active, "Vào đấu trường: Thủ Hộ Nước bắt đầu đánh");
                var gate = Object.FindObjectsByType<LeverTarget>(FindObjectsSortMode.None).FirstOrDefault(l => l.name == "Gate");
                Check(gate != null && gate.transform.position.y < 20f, "Cổng đấu trường đóng lại");
                var bg0 = GameObject.Find("BossExitGate");
                Check(bg0 != null && bg0.transform.Find("Closed").gameObject.activeSelf, "Cổng cuối phòng boss đang đóng khi boss còn sống");
                pc.GetComponent<PlayerHealth>().SetInvulnerable(60f);
                Step = 10;
                break;

            case 10:
            {
                var boss = Object.FindFirstObjectByType<BossController>();
                if (boss != null && !boss.Dead && dt > hits * 0.12f)
                {
                    boss.TakeHit(new HitInfo { damage = 1, origin = pc.transform.position, source = HitSource.Sword });
                    hits++;
                    return;
                }
                if (dt < hits * 0.12f + 2.5f) return;
                Check(data.bosses[0], "Hạ Thủ Hộ Nước sau " + hits + " đòn, đã lưu cờ boss");
                var sigil = Resources.FindObjectsOfTypeAll<Pickup>().FirstOrDefault(p => p.kind == PickupKind.Sigil && p.gameObject.scene.IsValid());
                Check(sigil != null && sigil.gameObject.activeInHierarchy, "Ấn Nước hiện ra giữa sân");
                var gate2 = Object.FindObjectsByType<LeverTarget>(FindObjectsSortMode.None).FirstOrDefault(l => l.name == "Gate");
                Check(gate2 != null && gate2.transform.position.y > 21.5f, "Cổng đấu trường mở lại");
                if (sigil != null) Move(pc, sigil.transform.position + Vector3.down * 0.5f);
                Step = 11;
                break;
            }

            case 11:
                if (dt < 0.8f) return;
                Check(data.sigils[0], "Nhặt Ấn Nước → bom thành Bom Nước (K)");
                var bg = GameObject.Find("BossExitGate");
                Check(bg != null && bg.transform.Find("Open → Quầy hàng").gameObject.activeSelf && !bg.transform.Find("Closed").gameObject.activeSelf, "Hạ boss: cổng cuối phòng boss mở sáng");
                Move(pc, new Vector2(272.5f, 17.2f));
                Step = 12;
                break;

            case 12:
                if (dt < 1.0f) return;
                var shopT = Object.FindFirstObjectByType<Shop>().transform.position;
                Check(Vector2.Distance(pc.transform.position, shopT) < 2f, "Đi vào cổng cuối phòng boss → về quầy hàng " + Pos(pc));
                var slime = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).FirstOrDefault(e => e.name.StartsWith("Slime"));
                if (slime != null)
                {
                    target = slime;
                    hpBefore = HpOf(slime);
                    var bomb = Object.Instantiate(pc.GetComponent<PlayerCombat>().projectilePrefab, slime.transform.position + new Vector3(0f, 2.5f, 0f), Quaternion.identity);
                    bomb.Launch(Vector2.zero);
                }
                Step = 13;
                break;

            case 13:
                if (dt < 1.5f) return;
                Check(target != null && (!target || HpOf(target) <= hpBefore - 2), "Bom nổ trúng Slime");
                Step = 20;
                break;

            case 20:
                if (!shopOpened)
                {
                    shopOpened = true;
                    Check(Object.FindFirstObjectByType<Shop>() != null && ShopUI.Instance != null, "Có quầy hàng và bảng cửa hàng");
                    data.coins = 200;
                    data.potions = 2;
                    ShopUI.Instance.Open();
                    return;
                }
                if (dt < 0.5f) return;
                Check(ShopUI.IsOpen && pc.Locked, "Mở cửa hàng: bảng hiện, nhân vật đứng yên");
                Shot("ui_4_shop");
                Check(MusicName() == "Nhac_CuaHang", "Mở cửa hàng: đổi sang nhạc cửa hàng (" + MusicName() + ")");
                ShopUI.Instance.Buy(0);
                ShopUI.Instance.Buy(1);
                ShopUI.Instance.Buy(2);
                ShopUI.Instance.Buy(1);
                Check(data.potions == 3 && data.bombBag && data.heartCrystals == 1 && data.coins == 200 - 20 - 50 - 80,
                    "Mua thuốc + túi bom + ngọc tim, không mua trùng túi bom (còn " + data.coins + " xu)");
                Check(pc.GetComponent<PlayerHealth>().Max == 6 && pc.GetComponent<PlayerHealth>().Current == 6, "Ngọc tim: 6 tim tối đa, hồi đầy");
                ShopUI.Instance.Close();
                Check(!ShopUI.IsOpen && !pc.Locked, "Đóng cửa hàng, nhân vật đi lại được");
                Step = 30;
                break;

            case 30:
                if (dt < 0.05f) Move(pc, new Vector2(126.5f, 1.2f));
                if (dt < 0.8f) return;
                var ip = Object.FindFirstObjectByType<InteractPrompt>();
                Shot("ui_2_prompt");
                if (ip != null)
                {
                    var kb = (RectTransform)ip.keyText.transform.parent;
                    var ab = (RectTransform)ip.actionText.transform.parent;
                    float keyRight = kb.anchoredPosition.x + kb.sizeDelta.x * 0.5f;
                    float actLeft = ab.anchoredPosition.x - ab.sizeDelta.x * 0.5f;
                    Check(actLeft >= keyRight && ip.actionText.preferredWidth <= ab.sizeDelta.x, "UI: gợi ý [E] không đè chữ lên nút phím (nút kết thúc " + keyRight.ToString("0") + ", chữ bắt đầu " + actLeft.ToString("0") + ")");
                }
                Check(ip != null && ip.group.alpha > 0.5f && ip.actionText.text.Contains("Mua"), "UI: gợi ý [E] Mua hàng hiện cạnh quầy (" + (ip != null ? ip.actionText.text : "-") + ")");
                Move(pc, new Vector2(112f, 1.2f));
                Step = 31;
                break;

            case 31:
                if (dt < 0.6f) return;
                if (!paused)
                {
                    paused = true;
                    var ip2 = Object.FindFirstObjectByType<InteractPrompt>();
                    Check(ip2.group.alpha < 0.5f, "UI: gợi ý ẩn khi rời quầy");
                    GameManager.Instance.SetPaused(true);
                    return;
                }
                if (!mapOpened)
                {
                    Check(GameManager.Instance.Paused && Time.timeScale == 0f && PauseMenu.Instance.panel.activeSelf, "UI: menu tạm dừng mở, game dừng");
                    Check(PauseMenu.Instance.statsText.text.Length > 10 && PauseMenu.Instance.areaText.text.Length > 0, "UI: thẻ thống kê trong menu tạm dừng (" + PauseMenu.Instance.areaText.text.Replace("\n", " ") + ")");
                    Shot("ui_5_pause");
                    PauseMenu.Instance.settings.onClick.Invoke();
                    Shot("ui_10_settings");
                    PauseMenu.Instance.OnEscape();
                    PauseMenu.Instance.controls.onClick.Invoke();
                    Shot("ui_11_controls");
                    PauseMenu.Instance.OnEscape();
                    PauseMenu.Instance.map.onClick.Invoke();
                    mapOpened = true;
                    return;
                }
                if (dt < 1.2f) return;
                Shot("ui_6_map");
                Check(!PauseMenu.Instance.panel.activeSelf, "UI: mở bản đồ từ menu dừng thì menu dừng ẩn đi");
                Check(MapScreen.IsOpen && MapScreen.Instance.area.childCount >= 8, "UI: bản đồ vẽ " + MapScreen.Instance.area.childCount + " ô (phòng đã thăm + biểu tượng)");
                MapScreen.Instance.Close();
                Check(PauseMenu.Instance.panel.activeSelf, "UI: đóng bản đồ quay về menu dừng");
                PauseMenu.Instance.Resume();
                Step = 32;
                break;

            case 32:
                if (dt < 0.3f) return;
                Check(!GameManager.Instance.Paused && Time.timeScale == 1f && !MapScreen.IsOpen && !PauseMenu.Instance.panel.activeSelf, "UI: đóng bản đồ + tiếp tục chơi");
                Step = 33;
                break;

            case 33:
                if (dt < 0.05f) { LevelComplete.Instance.Show("Hẹn gặp lại ở Màn 2 · Hang Rễ"); return; }
                if (dt < 3.5f) return;
                Shot("ui_7_complete");
                Check(LevelComplete.IsOpen && Time.timeScale == 0f && LevelComplete.Instance.statsRight.text.Length > 10 && LevelComplete.Instance.rank.text.Length > 0,
                    "UI: màn hình hoàn thành màn + thống kê (" + LevelComplete.Instance.rank.text + ")");
                LevelComplete.Instance.stay.onClick.Invoke();
                Check(!LevelComplete.IsOpen && Time.timeScale == 1f && !pc.Locked, "UI: \"Khám phá tiếp\" quay lại chơi");
                Step = 50;
                break;

            case 50:
                if (dt < 0.05f)
                {
                    Move(pc, new Vector2(128.5f, 1.2f));
                    var boltPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/WaterBolt.prefab");
                    if (boltPrefab == null) boltPrefab = Object.FindObjectsByType<WaterCannon>(FindObjectsInactive.Include, FindObjectsSortMode.None)[0].boltPrefab.gameObject;
                    var bolt = Object.Instantiate(boltPrefab, new Vector3(133f, 3f, 0f), Quaternion.identity).GetComponent<Projectile>();
                    bolt.Launch(new Vector2(9f, 0f));
                    return;
                }
                if (!splashShot)
                {
                    var fxs = Object.FindObjectsByType<FxOnce>(FindObjectsSortMode.None).Where(f => f.name.StartsWith("WaterSplashFx") && Mathf.Abs(f.transform.position.y - 3f) < 1.5f && f.transform.position.x > 130f && f.transform.position.x < 140f).ToArray();
                    if (fxs.Length == 0 && dt < 2f) return;
                    splashShot = true;
                    Shot("ui_12_splash_wall");
                    bool sideways = fxs.Length > 0 && Vector3.Dot(fxs[0].transform.up, Vector3.left) > 0.9f;
                    Check(sideways && fxs[0].transform.position.x < 137f && fxs[0].transform.position.x > 135.5f,
                        "Tia nước trúng tường: tóe nước bám tường, bắn ngang ra " + (fxs.Length > 0 ? Pos(fxs[0]) + " hướng " + fxs[0].transform.up : "(không thấy)"));
                }
                Step = 14;
                break;

            case 14:
                if (dt < 0.05f) Move(pc, new Vector2(119f, 16.6f));
                if (dt < 0.6f) return;
                if (!fellBack) { Move(pc, new Vector2(118f, 11.2f)); fellBack = true; return; }
                if (dt < 2.2f) return;
                Check(CameraInPlayerRoom(pc), "Đứng mép J/B1 rồi rơi về J: camera theo về J " + Pos(pc));
                ForceKill(pc);
                Step = 15;
                break;

            case 15:
                if (dt < 0.1f) { deadPlayer = pc; return; }
                if (!deathSeen && dt > 1.2f && PlayerController.Instance == deadPlayer)
                {
                    deathSeen = true;
                    Shot("ui_8_death");
                    var ds = Object.FindFirstObjectByType<DeathScreen>();
                    Check(ds != null && ds.group.alpha > 0.3f && ds.tip.text.Length > 0, "UI: màn hình \"BẠN ĐÃ GỤC NGÃ\" + mẹo");
                }
                if (PlayerController.Instance == deadPlayer && dt < 15f) return;
                if (!reloaded) { reloaded = true; reloadAt = dt; return; }
                if (dt < reloadAt + 1.5f) return;
                var np = PlayerController.Instance;
                Check(np != null && np != deadPlayer && !np.GetComponent<PlayerHealth>().Dead && np.GetComponent<PlayerHealth>().Current == np.GetComponent<PlayerHealth>().Max,
                    "Chết → tải lại màn, hồi sinh đủ tim " + Pos(np));
                Check(GameManager.Instance.Data.keys[0] && GameManager.Instance.Data.sigils[0], "Chìa và Ấn vẫn còn sau khi chết");
                Check(Object.FindFirstObjectByType<BossController>() == null, "Boss đã hạ không xuất hiện lại");
                Check(Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).All(b => !b.anySource), "Vách nứt đã phá vẫn mở sau khi tải lại");
                Finish();
                break;
        }
    }

    static readonly HashSet<int> checkedRoom = new HashSet<int>();
    static bool dropped, fellBack, reloaded, shopOpened, paused, mapOpened, deathSeen, splashShot, hudChecked;
    static int hpBefore, hits, coinsBefore;
    static float reloadAt = 99f;
    static EnemyBase target;
    static PlayerController deadPlayer;

    static int HpOf(EnemyBase e) => (int)typeof(EnemyBase).GetField("hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(e);

    static void Heal(PlayerController pc)
    {
        var h = pc.GetComponent<PlayerHealth>();
        h.Heal(h.Max);
    }

    static void ResetInvuln(PlayerController pc)
    {
        typeof(PlayerHealth).GetField("invulnerableUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(pc.GetComponent<PlayerHealth>(), 0f);
    }

    static bool CameraInPlayerRoom(PlayerController pc)
    {
        var zone = CameraZone.Find((Vector2)pc.transform.position + Vector2.up * 0.45f);
        return zone != null && zone.Contains(Camera.main.transform.position);
    }

    static void ForceKill(PlayerController pc)
    {
        ResetInvuln(pc);
        pc.GetComponent<PlayerHealth>().Kill(pc.transform.position);
    }

    static void Move(PlayerController pc, Vector2 p)
    {
        var rb = pc.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.position = p;
        pc.transform.position = p;
        pc.ResetFall();
    }

    static void Shot(string name)
    {
        var dir = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-shotDir").Skip(1).FirstOrDefault();
        if (dir == null) return;
        Directory.CreateDirectory(dir);
        var canvas = GameObject.Find("Canvas HUD").GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = 1f;
        var layer = canvas.sortingLayerName;
        canvas.sortingLayerName = "Foreground";
        canvas.sortingOrder = 1000;
        LevelSnapshot.RenderScreen(Camera.main, canvas, Path.Combine(dir, name + ".png"));
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingLayerName = layer;
        canvas.sortingOrder = 10;
    }

    static string Pos(Component c) => c == null ? "(null)" : "(" + c.transform.position.x.ToString("0.0") + ", " + c.transform.position.y.ToString("0.0") + ")";

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Add(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        File.WriteAllText(Path.GetFullPath("Logs/Level1SmokeTest.txt"), SessionState.GetString(ReportKey, ""));
        bool exit = SessionState.GetBool(ExitKey, false);
        SessionState.SetBool(Flag, false);
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        EditorApplication.ExitPlaymode();
        PlayerPrefs.DeleteAll();
        if (exit) EditorApplication.delayCall += () => EditorApplication.Exit(errors == 0 ? 0 : 1);
    }
}

[InitializeOnLoad]
public static class Level2SmokeTest
{
    const string Flag = "L2Smoke.Running";
    const string ReportKey = "L2Smoke.Report";
    const string ErrKey = "L2Smoke.Errors";
    const string ExitKey = "L2Smoke.ExitWhenDone";

    static IEnumerator routine;
    static float waitUntil;

    static Level2SmokeTest()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    [MenuItem("Tools/Game/Kiểm thử nhanh Màn 2 (Play Mode)", priority = 22)]
    public static void RunFromMenu() => Begin(false);
    public static void RunFromCommandLine() => Begin(true);

    const string BackupKey = "L2Smoke.SaveBackup";

    static void Begin(bool exitWhenDone)
    {
        SessionState.SetString(BackupKey, PlayerPrefs.HasKey("save_test_v1") ? PlayerPrefs.GetString("save_test_v1") : "");
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        SessionState.SetBool(ExitKey, exitWhenDone);
        SessionState.SetString(ReportKey, "");
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(Level2Builder.ScenePath, OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (!EditorApplication.isPlaying) return;
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (msg.Contains("Licensing") || msg.Contains("Curl") || msg.Contains("cloud.unity")) return;
        SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add("LỖI: " + msg.Split('\n')[0]);
    }

    static void Add(string line)
    {
        SessionState.SetString(ReportKey, SessionState.GetString(ReportKey, "") + line + "\n");
        Debug.Log("[Smoke2] " + line);
    }

    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add((ok ? "OK   " : "FAIL ") + what);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (routine == null) { routine = Test(); waitUntil = Time.realtimeSinceStartup + 1.5f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        bool more;
        try { more = routine.MoveNext(); }
        catch (System.Exception e) { Check(false, "Ngoại lệ trong kịch bản: " + e.Message); more = false; }
        if (!more) { Finish(); return; }
        waitUntil = Time.realtimeSinceStartup + (routine.Current is float f ? f : 0f);
    }

    static PlayerController PC => PlayerController.Instance;
    static PlayerHealth HP => PC.GetComponent<PlayerHealth>();
    static string Pos(Component c) => c == null ? "(null)" : "(" + c.transform.position.x.ToString("0.0") + ", " + c.transform.position.y.ToString("0.0") + ")";

    static void Move(Vector2 p)
    {
        var rb = PC.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        PC.Respawn(p);
        rb.position = p;
    }

    static void MoveRaw(Vector2 p)
    {
        var rb = PC.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.position = p;
        PC.transform.position = p;
        PC.ResetFall();
    }

    static void Safe(float seconds = 0f)
    {
        typeof(PlayerHealth).GetField("invulnerableUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(HP, 0f);
        if (seconds > 0f) HP.SetInvulnerable(seconds);
    }

    static void Heal() => HP.Heal(HP.Max);

    static bool CameraInPlayerRoom()
    {
        var zone = CameraZone.Find((Vector2)PC.transform.position + Vector2.up * 0.45f);
        return zone != null && zone.Contains(Camera.main.transform.position);
    }

    static void Shot(string name)
    {
        var dir = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-shotDir").Skip(1).FirstOrDefault();
        if (dir == null) return;
        Directory.CreateDirectory(dir);
        var canvas = GameObject.Find("Canvas HUD").GetComponent<Canvas>();
        var layer = canvas.sortingLayerName;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = 1f;
        canvas.sortingLayerName = "Foreground";
        canvas.sortingOrder = 1000;
        LevelSnapshot.RenderScreen(Camera.main, canvas, Path.Combine(dir, name + ".png"));
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingLayerName = layer;
        canvas.sortingOrder = 10;
    }

    static readonly (string, Vector2)[] Spots =
    {
        ("A", new Vector2(5f, 31.2f)), ("A vách đá", new Vector2(36f, 36.2f)), ("SA", new Vector2(45f, 36.2f)),
        ("A2 bậc giữa", new Vector2(28.5f, 17.2f)), ("A2 đáy", new Vector2(30f, 5.2f)), ("A3", new Vector2(56f, 5.2f)),
        ("AC", new Vector2(66f, -8.8f)), ("J", new Vector2(92f, 1.2f)), ("K0 đáy", new Vector2(103f, -30.8f)),
        ("K1 cửa vào", new Vector2(95.5f, -30.8f)), ("K1", new Vector2(70f, -30.8f)), ("K2 gờ đón", new Vector2(52f, -30.8f)),
        ("K2", new Vector2(45f, -34.8f)), ("K2 kệ cao", new Vector2(21f, -20.8f)), ("KS", new Vector2(10f, -22.8f)),
        ("K3", new Vector2(37f, -58.8f)), ("K3 bờ xa", new Vector2(62f, -58.8f)), ("B1", new Vector2(118f, 1.2f)),
        ("B2 bậc giữa", new Vector2(180f, -12.8f)), ("HB", new Vector2(188f, -12.8f)), ("B2 đáy", new Vector2(178f, -34.8f)),
        ("B3", new Vector2(191f, -34.8f)), ("BX", new Vector2(250f, -46.8f)), ("BX bệ kho báu", new Vector2(270f, -32.8f)),
    };

    static IEnumerator Test()
    {
        var data = GameManager.Instance.Data;
        Check(PC != null && PC.Grounded, "Nhân vật đứng vững ở điểm xuất phát (miệng hang trên cao) " + Pos(PC));
        Check(PC.killY < -66f, "Mức rơi khỏi bản đồ (" + PC.killY + ") nằm dưới đáy sâu nhất của màn (-64)");
        var at = Object.FindFirstObjectByType<AreaTitle>();
        Check(at != null && at.cardTitle.text == "HANG RỄ" && at.cardTop.text == "MÀN 2", "Thẻ tên màn: " + (at != null ? at.cardTop.text + " · " + at.cardTitle.text : "-"));
        Check(Object.FindObjectsByType<SpriteMask>(FindObjectsSortMode.None).Length >= 17 && Object.FindObjectsByType<BackdropLayer>(FindObjectsSortMode.None).Length == 0, "Nền phủ cố định từng phòng (không chạy theo người chơi)");
        var crumbleSprite = Object.FindFirstObjectByType<CrumbleBlock>().GetComponent<SpriteRenderer>().sprite;
        var wallSprites = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).SelectMany(b => b.GetComponentsInChildren<SpriteRenderer>()).Select(s => s.sprite).ToList();
        Check(wallSprites.Count > 0 && !wallSprites.Contains(crumbleSprite), "Tường bí mật (" + wallSprites.First().name + " + vết nứt + bụi) khác hình sàn sụt (" + crumbleSprite.name + ")");
        Check(Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).All(b => b.GetComponentInChildren<BubbleEmitter>() != null), "Mọi tường bí mật có bụi rơi để người chơi nhận ra");
        Shot("l2_01_start");

        float worst = 0f;
        for (int i = 0; i < 12; i++)
        {
            foreach (var ts in Object.FindObjectsByType<TrapSpikes>(FindObjectsSortMode.None).Where(t => t.name == "RootSpikes"))
                foreach (var sr in ts.GetComponentsInChildren<SpriteRenderer>())
                    worst = Mathf.Max(worst, Mathf.Abs(sr.bounds.min.y - ts.transform.position.y));
            yield return 0.25f;
        }
        Check(worst < 0.12f, "Rễ gai bám sát mặt đất ở mọi khung hình (lệch tối đa " + worst.ToString("0.00") + " ô)");

        foreach (var (name, p) in Spots)
        {
            Safe(1.5f);
            Move(p);
            yield return 1.0f;
            Check(PC.Grounded && Vector2.Distance(PC.transform.position, p) < 1.5f && CameraInPlayerRoom(), "Đứng vững + camera đúng phòng ở " + name + " " + Pos(PC));
        }

        Heal(); Safe(3f);
        Move(new Vector2(22.5f, 26.2f));
        yield return 0.8f;
        float yTop = PC.transform.position.y;
        GameInput.SimulateDrop();
        yield return 1.2f;
        Check(yTop > 25.8f && PC.transform.position.y < 24f && PC.Grounded, "Bấm S trên ván gỗ: trượt xuống ván bên dưới (" + yTop.ToString("0.0") + " → " + PC.transform.position.y.ToString("0.0") + ")");
        Move(new Vector2(5f, 31.2f));
        yield return 0.8f;
        GameInput.SimulateDrop();
        yield return 0.6f;
        Check(PC.transform.position.y > 30.5f, "Bấm S trên nền đất: không rơi xuyên");

        var tm = Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None).First(m => m.name == "Terrain");
        bool noGapTiles = tm.HasTile(new Vector3Int(39, 39, 0)) && tm.HasTile(new Vector3Int(40, 39, 0)) && tm.HasTile(new Vector3Int(39, 35, 0));
        Check(noGapTiles, "Quanh tường bí mật ô đất liền mạch (không khe hở bo góc)");
        var secret = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).OrderBy(b => Vector2.Distance(b.transform.position, new Vector2(40f, 37.5f))).First();
        for (int i = 0; i < 3; i++) { secret.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword }); yield return 0.15f; }
        yield return 0.3f;
        Safe(2f);
        Move(new Vector2(37f, 36.2f));
        yield return 0.3f;
        GameInput.SimulateHorizontal(1f, 1.6f);
        yield return 1.8f;
        Check(PC.transform.position.x > 41f, "Phá tường bí mật (3 đòn) → đi bộ vào Hốc rễ bí mật " + Pos(PC));

        Heal(); Safe();
        Move(new Vector2(6f, 31.2f));
        yield return 0.6f;
        data.potions = 2;
        HP.TakeHit(new HitInfo { damage = 2, origin = PC.transform.position + Vector3.left, source = HitSource.Enemy });
        yield return 1.3f;
        Safe(5f);
        int hpPotion = HP.Current;
        GameInput.SimulatePotion();
        yield return 0.4f;
        Check(GameObject.Find("PotionBottle") != null && PC.Locked, "Uống thuốc: lọ thuốc hiện trên tay, nhân vật đứng uống");
        Shot("l2_10_drink");
        yield return 0.45f;
        Check(HP.Current == Mathf.Min(HP.Max, hpPotion + 2) && data.potions == 1, "Uống xong: hồi 2 tim (" + hpPotion + " → " + HP.Current + "), còn " + data.potions + " lọ");
        Check(GameObject.Find("HealFx") != null && GameObject.Find("HealText") != null, "Hiệu ứng hồi máu: quầng sáng, đốm sáng, chữ +2 ♥");
        Shot("l2_11_heal");
        yield return 1.2f;
        Check(GameObject.Find("HealFx") == null && !PC.Locked, "Hiệu ứng tự tắt, nhân vật đi lại được");

        Heal(); Safe();
        Move(new Vector2(42f, 5.2f));
        yield return 0.4f;
        Move(new Vector2(50.5f, 3.2f));
        int hpBefore = HP.Current;
        yield return 3.6f;
        var boulder = GameObject.Find("Boulder");
        Check(boulder != null, "Đá lăn xuất hiện khi bước vào hành lang " + Pos(boulder != null ? boulder.transform : null));
        if (boulder != null) Shot("l2_02_boulder");
        yield return 4.5f;
        Check(HP.Current == hpBefore && GameObject.Find("Boulder") == null, "Nấp dưới hốc: đá lăn qua đầu, không mất tim (" + hpBefore + " → " + HP.Current + ")");

        Heal(); Safe(6f);
        foreach (var en in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (Vector2.Distance(en.transform.position, new Vector2(71.5f, 0f)) < 10f) Object.Destroy(en.gameObject);
        foreach (var bt in Object.FindObjectsByType<BoulderTrap>(FindObjectsSortMode.None)) bt.enabled = false;
        Move(new Vector2(71.8f, 5.2f));
        yield return 2f;
        Check(PC.transform.position.y < 0f, "Đứng trên sàn sụt Hành lang đá lăn: sàn sụp, rơi xuống Hầm rễ " + Pos(PC));
        foreach (var bt in Object.FindObjectsByType<BoulderTrap>(FindObjectsSortMode.None)) bt.enabled = true;

        Heal(); Safe();
        var stal = Object.FindObjectsByType<FallingStalactite>(FindObjectsSortMode.None).OrderBy(s => Mathf.Abs(s.transform.position.x - 19f) + Mathf.Abs(s.transform.position.y - 29f)).First();
        float stalTop = stal.GetComponent<SpriteRenderer>().bounds.max.y - 1f / 16f * 0.7f;
        var terrainTm = GameObject.Find("Grid/Terrain").GetComponent<UnityEngine.Tilemaps.Tilemap>();
        int ceilY = Mathf.FloorToInt(stal.transform.position.y - 1f);
        while (!terrainTm.HasTile(new Vector3Int(Mathf.FloorToInt(stal.transform.position.x), ceilY, 0))) ceilY++;
        Check(stalTop - ceilY > 0.05f && stalTop - ceilY < 0.3f && stal.GetComponent<SpriteRenderer>().sortingLayerName == "Terrain",
            "Thạch nhũ mọc ra từ trần: chân đá cắm " + (stalTop - ceilY).ToString("0.00") + " ô vào trần, vẽ sau lớp đất");
        Move(new Vector2(19.5f, 20.2f));
        hpBefore = HP.Current;
        yield return 0.3f;
        Shot("l2_03_stalactite");
        yield return 1.4f;
        Check(HP.Current < hpBefore, "Thạch nhũ: đứng yên bên dưới thì trúng (" + hpBefore + " → " + HP.Current + ")");

        Heal(); Safe();
        var vents = Object.FindObjectsByType<FireVent>(FindObjectsSortMode.None);
        Check(vents.Length == 2, "Có " + vents.Length + " lò phun lửa ngầm (mỗi đoạn một lò)");
        var vent = vents.OrderBy(v => Mathf.Abs(v.transform.position.x - 144f) + Mathf.Abs(v.transform.position.y - 1f)).First();
        var flame = vent.transform.Find("Flame").GetComponent<SpriteRenderer>();
        Move((Vector2)vent.transform.position + new Vector2(0f, 1.5f));
        hpBefore = HP.Current;
        bool sawFire = false; float flameBottomGap = 99f;
        for (int i = 0; i < 40; i++)
        {
            if (flame.sprite != null && flame.sprite.name.Contains("VentFlame_0") && !flame.sprite.name.EndsWith("_00"))
            {
                sawFire = true;
                flameBottomGap = Mathf.Min(flameBottomGap, Mathf.Abs(flame.bounds.min.y + 15f / 16f * 0.6f - (vent.transform.position.y + 13f / 16f * 0.75f - 2f / 16f)));
            }
            yield return 0.1f;
        }
        Shot("l2_03b_firevent");
        Check(sawFire && flameBottomGap < 0.05f, "Lửa phun ra từ miệng lò (lệch " + flameBottomGap.ToString("0.00") + " ô)");
        var ventTop = vent.transform.Find("Body").GetComponent<BoxCollider2D>().bounds.max.y - vent.transform.position.y;
        Check(ventTop < 0.7f && vent.transform.Find("Vent").GetComponent<SpriteRenderer>().sortingLayerName == "Terrain",
            "Lò chôn dưới đất, chỉ miệng lò nhô lên " + ventTop.ToString("0.00") + " ô");
        Check(HP.Current < hpBefore, "Đứng trên lò lúc phun: trúng lửa (" + hpBefore + " → " + HP.Current + ")");
        Move(new Vector2(139f, 1.2f));
        yield return 1f;
        Heal(); Safe(60f);
        var block = GameObject.Find("PushBlock").GetComponent<Rigidbody2D>();
        var pushBlock = block.GetComponent<PushBlock>();
        foreach (var cr in Object.FindObjectsByType<Crusher>(FindObjectsSortMode.None)) cr.enabled = false;
        Move(new Vector2(93.6f, -30.8f));
        yield return 0.5f;
        float bx0 = block.position.x;
        GameInput.SimulateHorizontal(-1f, 1.0f);
        yield return 1.0f;
        float bx1 = block.position.x;
        Check(bx0 - bx1 > 0.8f && bx0 - bx1 < 2.2f, "Đẩy 1 giây: khối đá nhích chậm, nặng (" + bx0.ToString("0.0") + " → " + bx1.ToString("0.0") + ")");
        yield return 1.0f;
        Check(Mathf.Abs(block.position.x - bx1) < 0.2f, "Buông phím: khối đá dừng ngay, không trôi (" + bx1.ToString("0.0") + " → " + block.position.x.ToString("0.0") + ")");
        pushBlock.Shatter();
        yield return 0.3f;
        Check(pushBlock.Broken, "Khối nghiền đập trúng → khối đá vỡ");
        yield return 1.4f;
        Check(!pushBlock.Broken && Vector2.Distance(block.position, pushBlock.Home) < 0.2f, "Khối đá mọc lại ở chỗ ban đầu " + Pos(block));
        Move(new Vector2(93.6f, -30.8f));
        yield return 0.5f;
        float t0 = Time.time;
        var latchG1 = Object.FindObjectsByType<PuzzleLatch>(FindObjectsSortMode.None).First(l => l.name == "Latch G1");
        while (!latchG1.Done && Time.time - t0 < 30f)
        {
            GameInput.SimulateHorizontal(-1f, 0.3f);
            yield return 0.05f;
        }
        Shot("l2_04_pushblock");
        Check(latchG1.Done, "Đẩy khối đá rơi khỏi bệ, tới tấm nặng → cổng xích mở (" + (Time.time - t0).ToString("0.0") + " s)");
        foreach (var cr in Object.FindObjectsByType<Crusher>(FindObjectsSortMode.None)) cr.enabled = true;
        yield return 1.5f;
        var g1 = GameObject.Find("Gate G1");
        Check(g1 != null && g1.transform.position.y > -27f, "Cổng xích G1 kéo lên " + Pos(g1 != null ? g1.transform : null));

        Heal(); Safe(5f);
        Move(new Vector2(30f, -34.8f));
        float maxY = PC.transform.position.y;
        for (int i = 0; i < 30; i++) { maxY = Mathf.Max(maxY, PC.transform.position.y); yield return 0.1f; }
        Check(maxY > -22f, "Luồng khí nâng nhân vật lên ngang kệ cao (cao nhất y=" + maxY.ToString("0.0") + ")");
        Shot("l2_05_updraft");

        Heal(); Safe(3f);
        var gate = Object.FindFirstObjectByType<CrystalGate>();
        Check(gate != null && gate.blocker.enabled, "Cổng Pha Lê đóng, đèn 0/3");
        var crystals = Object.FindObjectsByType<CrystalSwitch>(FindObjectsSortMode.None).OrderByDescending(c => c.transform.position.x).ToArray();
        Move(new Vector2(48.2f, -34.8f));
        yield return 0.5f;
        GameInput.SimulateHorizontal(1f, 0.1f);
        yield return 0.2f;
        GameInput.SimulateBomb();
        yield return 1.2f;
        Check(gate.group.Count >= 1, "Ném bom vào pha lê trong khe: sáng (" + gate.group.Count + "/3), đèn trên cổng sáng theo");
        Shot("l2_06_crystal_lamps");
        foreach (var c in crystals) c.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword, explosive = true });
        yield return 0.5f;
        Check(!gate.blocker.enabled && gate.group.Count == 3, "Đủ 3 pha lê → Cổng Pha Lê mở");
        Move(new Vector2(21.5f, -34.8f));
        yield return 0.8f;
        Check(data.keys[1], "Đứng trên bệ trong hốc: nhặt được Chìa khóa Đất");
        var portal = Object.FindObjectsByType<Teleport>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name.StartsWith("Portal"));
        Check(portal != null && portal.gameObject.activeInHierarchy, "Cổng tắt về Ngã ba bật sau khi lấy Chìa");

        Heal(); Safe(5f);
        Move(new Vector2(205f, -38.8f));
        yield return 1.5f;
        var boss = Object.FindFirstObjectByType<BossController>();
        Check(boss != null && boss.Active, "Vào đấu trường: Thủ Hộ Đất bắt đầu đánh");
        var kinds = boss.attacks.Select(a => a.GetType().Name).Distinct().ToArray();
        Check(boss.attacks.Length >= 9 && kinds.Length >= 5, "Thủ Hộ Đất có " + kinds.Length + " loại đòn: " + string.Join(", ", kinds));
        Safe(12f);
        yield return 8f;
        Shot("l2_08b_boss_skill");
        Shot("l2_08_boss");
        typeof(BossController).GetField("hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(boss, 4);
        for (int i = 0; i < 40 && boss != null && !boss.Dead; i++)
        {
            Safe(2f);
            boss.TakeHit(new HitInfo { damage = 1, origin = PC.transform.position, source = HitSource.Sword });
            yield return 0.1f;
        }
        yield return 3f;
        Check(data.bosses[1], "Hạ Thủ Hộ Đất, đã lưu cờ boss");
        Check(GameObject.Find("EastSeal") == null || !GameObject.Find("EastSeal").activeInHierarchy, "Thắng boss: cửa đông sang Điện rễ được dọn");
        Move(new Vector2(216f, -38.8f));
        yield return 1f;
        Check(data.sigils[1] && HP.Max == 5 + data.heartCrystals, "Nhặt Ấn Đất: mở Đòn nặng, máu tối đa giữ nguyên 5 + tim mua (" + HP.Max + ")");

        Safe(5f);
        foreach (var en in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (Vector2.Distance(en.transform.position, new Vector2(262f, -40f)) < 14f) Object.Destroy(en.gameObject);
        var lift = GameObject.Find("Lift");
        Move(new Vector2(264f, -46.8f));
        yield return 9f;
        Check(PC.transform.position.y > -33.6f && lift.transform.position.y > -33.2f, "Đứng lên thang: thang tự đưa lên bệ kho báu " + Pos(PC));
        Shot("l2_09_lift");
        Move(new Vector2(260.5f, -46.8f));
        yield return 0.6f;
        GameInput.SimulateInteract();
        yield return 6.5f;
        Check(lift.transform.position.y < -46.8f, "Cần gạt dưới đất gọi thang về (thang ở y=" + lift.transform.position.y.ToString("0.0") + ")");

        Move(new Vector2(229.5f, -38.8f));
        yield return 1.5f;
        var shop = Object.FindFirstObjectByType<Shop>();
        Check(Vector2.Distance(PC.transform.position, shop.transform.position) < 2.5f, "Đi vào cổng cuối đấu trường → về quầy hàng " + Pos(PC));

        GameManager.Instance.SetPaused(true);
        yield return 0.3f;
        Check(PauseMenu.Instance.areaText.text.StartsWith("Màn 2 · Hang Rễ"), "Menu tạm dừng ghi đúng \"Màn 2 · Hang Rễ\"");
        GameManager.Instance.SetPaused(false);
        yield return 0.5f;

        foreach (var en in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (Vector2.Distance(en.transform.position, new Vector2(45f, -55f)) < 16f) Object.Destroy(en.gameObject);
        Heal(); Safe();
        Move(new Vector2(37.5f, -58.8f));
        yield return 1f;
        MoveRaw(new Vector2(43f, -59.4f));
        yield return 0.3f;
        Check(PC.Sinking, "Rơi vào cát lún: bị lún " + Pos(PC));
        Shot("l2_07_quicksand");
        yield return 0.8f;
        Check(HP.Dead, "Cát lún: rơi vào là chết luôn");
        yield return 5f;
        Check(PlayerController.Instance != null && !PlayerController.Instance.GetComponent<PlayerHealth>().Dead, "Sau khi gục ngã: hồi sinh ở chuông nghỉ");
    }
    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Add(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        File.WriteAllText(Path.GetFullPath("Logs/Level2SmokeTest.txt"), SessionState.GetString(ReportKey, ""));
        bool exit = SessionState.GetBool(ExitKey, false);
        SessionState.SetBool(Flag, false);
        routine = null;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        EditorApplication.ExitPlaymode();
        void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            var backup = SessionState.GetString(BackupKey, "");
            if (string.IsNullOrEmpty(backup)) PlayerPrefs.DeleteKey("save_test_v1"); else PlayerPrefs.SetString("save_test_v1", backup);
            PlayerPrefs.Save();
            if (exit) EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
        EditorApplication.delayCall += Restore;
    }
}

[InitializeOnLoad]
public static class Level3SmokeTest
{
    const string Flag = "L3Smoke.Running";
    const string ReportKey = "L3Smoke.Report";
    const string ErrKey = "L3Smoke.Errors";
    const string ExitKey = "L3Smoke.ExitWhenDone";
    const string BackupKey = "L3Smoke.SaveBackup";

    static IEnumerator routine;
    static float waitUntil;

    static Level3SmokeTest()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    [MenuItem("Tools/Game/Kiểm thử nhanh Màn 3 (Play Mode)", priority = 23)]
    public static void RunFromMenu() => Begin(false);
    public static void RunFromCommandLine() => Begin(true);

    static void Begin(bool exitWhenDone)
    {
        SessionState.SetString(BackupKey, PlayerPrefs.HasKey("save_test_v1") ? PlayerPrefs.GetString("save_test_v1") : "");
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        SessionState.SetBool(ExitKey, exitWhenDone);
        SessionState.SetString(ReportKey, "");
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(Level3Builder.ScenePath, OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (!EditorApplication.isPlaying) return;
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (msg.Contains("Licensing") || msg.Contains("Curl") || msg.Contains("cloud.unity")) return;
        SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add("LỖI: " + msg.Split('\n')[0]);
    }

    static void Add(string line)
    {
        SessionState.SetString(ReportKey, SessionState.GetString(ReportKey, "") + line + "\n");
        Debug.Log("[Smoke3] " + line);
    }

    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add((ok ? "OK   " : "FAIL ") + what);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (routine == null) { routine = Test(); waitUntil = Time.realtimeSinceStartup + 1.5f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        bool more;
        try { more = routine.MoveNext(); }
        catch (System.Exception e) { Check(false, "Ngoại lệ trong kịch bản: " + e.Message); more = false; }
        if (!more) { Finish(); return; }
        waitUntil = Time.realtimeSinceStartup + (routine.Current is float f ? f : 0f);
    }

    static PlayerController PC => PlayerController.Instance;
    static PlayerHealth HP => PC.GetComponent<PlayerHealth>();
    static string Pos(Component c) => c == null ? "(null)" : "(" + c.transform.position.x.ToString("0.0") + ", " + c.transform.position.y.ToString("0.0") + ")";

    static void Move(Vector2 p)
    {
        var rb = PC.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        PC.Respawn(p);
        rb.position = p;
    }

    static void Safe(float seconds = 0f)
    {
        typeof(PlayerHealth).GetField("invulnerableUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(HP, 0f);
        if (seconds > 0f) HP.SetInvulnerable(seconds);
    }

    static void Heal() => HP.Heal(HP.Max);

    static void ClearEnemies(Vector2 around, float radius)
    {
        foreach (var en in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (Vector2.Distance(en.transform.position, around) < radius) Object.Destroy(en.gameObject);
    }

    static bool CameraInPlayerRoom()
    {
        var zone = CameraZone.Find((Vector2)PC.transform.position + Vector2.up * 0.45f);
        return zone != null && zone.Contains(Camera.main.transform.position);
    }

    static WindCycle WindAt(Vector2 p) => Object.FindObjectsByType<WindCycle>(FindObjectsSortMode.None).OrderBy(w => Vector2.Distance(w.transform.position, p)).First();

    static void Shot(string name)
    {
        var dir = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-shotDir").Skip(1).FirstOrDefault();
        if (dir == null) return;
        Directory.CreateDirectory(dir);
        var canvas = GameObject.Find("Canvas HUD").GetComponent<Canvas>();
        var layer = canvas.sortingLayerName;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = 1f;
        canvas.sortingLayerName = "Foreground";
        canvas.sortingOrder = 1000;
        LevelSnapshot.RenderScreen(Camera.main, canvas, Path.Combine(dir, name + ".png"));
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingLayerName = layer;
        canvas.sortingOrder = 10;
    }

    static readonly (string, Vector2)[] Spots =
    {
        ("A", new Vector2(4f, 1.2f)), ("A bệ đá", new Vector2(30f, 7.2f)), ("A2 gờ đón", new Vector2(42.5f, 7.2f)),
        ("A2 đáy", new Vector2(50f, 1.2f)), ("A2 bệ quạt", new Vector2(41.4f, 25.2f)), ("A2 gờ ra", new Vector2(55f, 29.2f)),
        ("SA", new Vector2(36f, 25.2f)), ("A3", new Vector2(66f, 29.2f)), ("A3 giữa", new Vector2(86f, 29.2f)),
        ("J", new Vector2(114f, 29.2f)), ("J bệ gió", new Vector2(127.6f, 35.2f)), ("K1 đáy", new Vector2(122f, 45.2f)),
        ("K1 gờ cứu", new Vector2(128f, 60.2f)), ("K1 S5", new Vector2(135f, 80.2f)), ("K1 S6", new Vector2(120.5f, 84.2f)),
        ("K2", new Vector2(124f, 91.2f)), ("KS", new Vector2(139f, 91.2f)), ("B1", new Vector2(142f, 29.2f)),
        ("B2 đầu cầu", new Vector2(185f, 29.2f)), ("HB", new Vector2(215f, 43.2f)),
        ("BT đáy", new Vector2(226f, 29.2f)), ("BT gờ ra", new Vector2(234.5f, 61.2f)), ("B3", new Vector2(245f, 61.2f)),
        ("BX", new Vector2(292f, 61.2f)), ("BX bệ kho báu", new Vector2(306f, 67.2f)),
    };

    static IEnumerator Test()
    {
        var data = GameManager.Instance.Data;
        Check(PC != null && PC.Grounded, "Nhân vật đứng vững ở điểm xuất phát (chân vách) " + Pos(PC));
        var at = Object.FindFirstObjectByType<AreaTitle>();
        Check(at != null && at.cardTitle.text == "VÁCH GIÓ" && at.cardTop.text == "MÀN 3", "Thẻ tên màn: " + (at != null ? at.cardTop.text + " · " + at.cardTitle.text : "-"));
        Check(Object.FindObjectsByType<SpriteMask>(FindObjectsSortMode.None).Length >= 15, "Nền trời phủ cố định từng phòng");
        var walls = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None);
        Check(walls.Length == 3 && walls.All(b => b.GetComponentInChildren<BubbleEmitter>() != null), "3 tường bí mật đá tím nứt (có bụi rơi)");
        int reused = Object.FindObjectsByType<CrumbleBlock>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<TrapSpikes>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<Pendulum>(FindObjectsSortMode.None).Length + GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(x => x.name == "SpikePit");
        int phase = Object.FindObjectsByType<PhasePlatform>(FindObjectsSortMode.None).Length;
        int blades = Object.FindObjectsByType<PathMover>(FindObjectsSortMode.None).Count(m => m.name == "BladeFan");
        int tornados = Object.FindObjectsByType<TornadoHazard>(FindObjectsSortMode.None).Length;
        int abyss = GameObject.FindObjectsByType<KillZone>(FindObjectsSortMode.None).Count(k => k.name == "CloudAbyss");
        Check(reused == 0, "Không dùng lại bẫy Màn 1–2 (sàn sụt, gai, hố gai, chùy): còn " + reused);
        Check(phase >= 7 && blades >= 9 && tornados >= 1 && abyss >= 4, "Bẫy gió mới: " + phase + " bục mây chập chờn, " + blades + " cánh quạt gai, " + tornados + " lốc xoáy, " + abyss + " vực mây");
        Shot("l3_01_start");

        foreach (var (name, p) in Spots)
        {
            Safe(1.5f);
            Move(p);
            yield return 0.9f;
            Check(PC.Grounded && Vector2.Distance(PC.transform.position, p) < (name.Contains("kho báu") ? 4.5f : 1.5f) && CameraInPlayerRoom(), "Đứng vững + camera đúng phòng ở " + name + " " + Pos(PC));
        }

        Heal(); Safe(5f);
        ClearEnemies(new Vector2(25f, 6f), 14f);
        Move(new Vector2(18.5f, 1.2f));
        float maxY = 0f;
        for (int i = 0; i < 30; i++) { maxY = Mathf.Max(maxY, PC.transform.position.y); yield return 0.1f; }
        Shot("l3_02_updraft");
        GameInput.SimulateHorizontal(1f, 0.6f);
        yield return 1.5f;
        Check(maxY > 9.5f && PC.Grounded && PC.transform.position.y > 6.8f && PC.transform.position.x > 21f,
            "Lỗ gió: bay lên y=" + maxY.ToString("0.0") + " rồi đáp lên bệ đá cao " + Pos(PC));

        Move(new Vector2(16f, 1.2f));
        yield return 0.5f;
        GameInput.SimulateHorizontal(1f, 1.2f);
        GameInput.SimulateJump();
        yield return 0.3f;
        GameInput.SimulateJump();
        float jumpTop = 0f;
        for (int i = 0; i < 10; i++) { jumpTop = Mathf.Max(jumpTop, PC.transform.position.y); yield return 0.1f; }
        Check(jumpTop < 7f, "Nhảy đôi chỉ cao tới y=" + jumpTop.ToString("0.0") + " — bệ đá (y=7) phải dùng lỗ gió");

        var fanA2 = WindAt(new Vector2(43f, 25f));
        Check(!fanA2.alwaysOn, "Quạt trên bệ trái Vách dựng chạy theo nhịp");
        float t0 = Time.time;
        while (fanA2.Blowing || fanA2.Warning) { yield return 0.05f; if (Time.time - t0 > 8f) break; }
        Safe(5f);
        Move(new Vector2(43f, 25.2f));
        yield return 0.6f;
        Check(PC.transform.position.y < 26f, "Quạt đứng yên: không có gió, nhân vật đứng yên trên bệ " + Pos(PC));
        while (!fanA2.Blowing) { yield return 0.05f; if (Time.time - t0 > 12f) break; }
        maxY = 0f;
        for (int i = 0; i < 15; i++) { maxY = Mathf.Max(maxY, PC.transform.position.y); yield return 0.1f; }
        Shot("l3_03_fan");
        Check(maxY > 30f, "Quạt quay nhanh: gió nâng lên ngang gờ ra (y=" + maxY.ToString("0.0") + ")");

        Heal(); Safe(6f);
        ClearEnemies(new Vector2(80f, 30f), 10f);
        var blower = WindAt(new Vector2(82f, 29f));
        t0 = Time.time;
        while (!blower.Blowing) { yield return 0.05f; if (Time.time - t0 > 8f) break; }
        Move(new Vector2(79.8f, 29.2f));
        yield return 0.35f;
        Shot("l3_04_blower");
        Check(PC.transform.position.x < 79.2f, "Ống thổi đang thổi: nhân vật bị đẩy lùi về phía vực (" + Pos(PC) + ")");
        yield return 2f;

        Heal(); Safe(5f);
        var plat = Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).OrderBy(m => Vector2.Distance(m.transform.position, new Vector2(93.5f, 29f))).First();
        Move((Vector2)plat.transform.position + Vector2.up * 0.4f);
        float px0 = PC.transform.position.x;
        float minX = px0, maxX = px0;
        for (int i = 0; i < 30; i++) { minX = Mathf.Min(minX, PC.transform.position.x); maxX = Mathf.Max(maxX, PC.transform.position.x); yield return 0.1f; }
        Check(maxX - minX > 2.5f && PC.transform.position.y > 28.5f, "Bục bay chở nhân vật qua vực (" + minX.ToString("0.0") + " ↔ " + maxX.ToString("0.0") + ")");

        Heal(); Safe();
        ClearEnemies(new Vector2(8f, 6f), 8f);
        int hpBefore = HP.Current;
        Move(new Vector2(8f, 13.5f));
        yield return 2f;
        Check(PC.Grounded && HP.Current < hpBefore && PC.LastFallDamage >= 1, "Rơi 12 ô ở Chân vách: mất " + PC.LastFallDamage + " tim vì rơi cao (" + hpBefore + " → " + HP.Current + ") " + Pos(PC));
        ClearEnemies(new Vector2(130f, 70f), 30f);

        Heal(); Safe();
        hpBefore = HP.Current;
        Move(new Vector2(56f, 30f));
        for (int i = 0; i < 40 && !PC.Grounded; i++) yield return 0.1f;
        yield return 1f;
        Check(HP.Current == hpBefore, "Rơi vào cột gió đáy Vách dựng: gió đỡ, không mất tim (" + hpBefore + " → " + HP.Current + ") " + Pos(PC));

        Heal(); Safe();
        var clouds = Object.FindObjectsByType<StormCloud>(FindObjectsSortMode.None);
        Check(clouds.Length >= 3, "Bẫy mới Màn 3: " + clouds.Length + " mây giông");
        var storm = clouds.OrderBy(c => Vector2.Distance(c.transform.position, new Vector2(82f, 34f))).First();
        ClearEnemies(new Vector2(82f, 30f), 10f);
        foreach (var bl in Object.FindObjectsByType<WindCycle>(FindObjectsSortMode.None).Where(w => Vector2.Distance(w.transform.position, new Vector2(82f, 29f)) < 6f)) bl.gameObject.SetActive(false);
        storm.x0 = storm.x1 = 79f;
        storm.transform.position = new Vector2(79f, storm.transform.position.y);
        Move(new Vector2(79f, 29.2f));
        yield return 0.5f;
        Heal(); Safe();
        t0 = Time.time;
        while (!storm.Warning && Time.time - t0 < 8f) yield return 0.02f;
        bool warnedFirst = storm.Warning && !storm.Striking;
        hpBefore = HP.Current;
        { var rbS = PC.GetComponent<Rigidbody2D>(); rbS.linearVelocity = Vector2.zero; rbS.position = new Vector2(storm.transform.position.x, 29.2f); Safe(); }
        yield return 0.2f;
        Shot("l3_storm_warn");
        while (!storm.Striking && Time.time - t0 < 10f) yield return 0.02f;
        yield return 0.15f;
        Shot("l3_storm_strike");
        Check(warnedFirst && HP.Current < hpBefore, "Mây giông: báo trước (cột sáng) rồi sét đánh — đứng dưới là mất tim (" + hpBefore + " → " + HP.Current + ")");
        yield return 1.5f;

        var wall = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).First();
        string lastNote = null;
        System.Action<string> grab = s => lastNote = s;
        GameManager.Notice += grab;
        wall.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword, origin = wall.transform.position });
        GameManager.Notice -= grab;
        wall.hp++;
        Check(lastNote != null && lastNote.Contains("phá được"), "Chém tường nứt: báo cho người chơi biết tường phá được (" + lastNote + ")");

        var climbs = new (string what, Vector2 stand, float needY)[]
        {
            ("Lỗ gió Ngã ba → Tháp gió", new Vector2(129.5f, 35.2f), 46f),
            ("Quạt F1 → gờ cứu", new Vector2(141.5f, 51.2f), 60.5f),
            ("Lỗ gió gờ cứu → S3", new Vector2(119.5f, 60.2f), 69.5f),
            ("Quạt F2 → S5", new Vector2(142.5f, 73.2f), 80.5f),
            ("Quạt F3 → Đỉnh tháp", new Vector2(118.5f, 84.2f), 91.5f),
            ("Lỗ gió đáy Tháp mây → T1", new Vector2(234.5f, 29.2f), 40.5f),
            ("Quạt Tổ gió → bệ kho báu", new Vector2(299.5f, 61.2f), 67.5f),
        };
        foreach (var (what, stand, needY) in climbs)
        {
            Safe(8f);
            var wc = WindAt(stand);
            t0 = Time.time;
            if (!wc.alwaysOn)
            {
                while (wc.Warning || wc.Blowing) { yield return 0.05f; if (Time.time - t0 > 10f) break; }
                while (!wc.Warning) { yield return 0.05f; if (Time.time - t0 > 10f) break; }
            }
            Move(stand);
            maxY = 0f;
            for (int i = 0; i < 40; i++) { maxY = Mathf.Max(maxY, PC.transform.position.y); yield return 0.1f; }
            Check(maxY > needY, what + ": lên tới y=" + maxY.ToString("0.0") + " (cần > " + needY + ")");
        }

        Heal(); Safe(3f);
        Move(new Vector2(131f, 94.2f));
        yield return 0.8f;
        Check(data.keys[2], "Đứng trên trụ đá Đỉnh tháp: nhặt Chìa khóa Gió");
        var portal = Object.FindObjectsByType<Teleport>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name.StartsWith("Portal"));
        Check(portal != null && portal.gameObject.activeInHierarchy, "Cổng tắt về Ngã ba bật sau khi lấy Chìa");

        Safe(4f);
        var secret = walls.OrderBy(b => Vector2.Distance(b.transform.position, new Vector2(40f, 26.5f))).First();
        for (int i = 0; i < 3; i++) { secret.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword }); yield return 0.15f; }
        yield return 0.3f;
        Move(new Vector2(42.5f, 25.2f));
        yield return 0.3f;
        GameInput.SimulateHorizontal(-1f, 1.2f);
        yield return 1.4f;
        Check(PC.transform.position.x < 38.5f, "Phá tường bí mật (3 đòn) → đi bộ vào Hốc mây bí mật " + Pos(PC));

        Heal(); Safe();
        ClearEnemies(new Vector2(160f, 29f), 7f);
        Move(new Vector2(145f, 29.2f));
        hpBefore = HP.Current;
        bool sawBomb = false, sawRing = false;
        for (int i = 0; i < 50 && HP.Current == hpBefore; i++)
        {
            var bomb = Object.FindFirstObjectByType<EnemyBomb>();
            if (bomb != null) { sawBomb = true; if (bomb.ring != null && bomb.ring.enabled) { sawRing = true; Shot("l3_05_bomb"); } }
            yield return 0.1f;
        }
        var bombers = Object.FindObjectsByType<BomberEnemy>(FindObjectsSortMode.None);
        Add("     (goblin bom còn " + bombers.Length + ": " + string.Join(", ", bombers.Select(x => Pos(x))) + ", người chơi " + Pos(PC) + ")");
        Check(sawBomb && sawRing, "Goblin bom ném bom vòng cung, bom nằm nháy kèm vòng báo bán kính");
        Check(HP.Current < hpBefore, "Đứng yên trong vòng nổ: mất tim (" + hpBefore + " → " + HP.Current + ")");
        yield return 1f;
        Safe(10f);
        var orange = Object.FindObjectsByType<FlyingEnemy>(FindObjectsSortMode.None).FirstOrDefault(f => f.name.StartsWith("OrangeFly"));
        var blue = Object.FindObjectsByType<FlyingEnemy>(FindObjectsSortMode.None).FirstOrDefault(f => f.name.StartsWith("Fly"));
        Check(orange != null && blue != null && orange.chaseSpeed >= blue.chaseSpeed * 1.25f, "Ruồi cam nhanh hơn ruồi xanh ~30% (" + (orange != null ? orange.chaseSpeed : 0f) + " / " + (blue != null ? blue.chaseSpeed : 0f) + ")");

        Heal(); Safe();
        ClearEnemies(new Vector2(202f, 32f), 16f);
        Move(new Vector2(185f, 29.2f));
        yield return 0.8f;
        hpBefore = HP.Current;
        var rbp = PC.GetComponent<Rigidbody2D>();
        rbp.position = new Vector2(201f, 24f);
        yield return 2f;
        Check(HP.Current == hpBefore - 1 && PC.transform.position.y > 28.5f, "Rơi xuống vực gai dưới cầu: mất 1 tim, về chỗ đứng vững " + Pos(PC));

        Heal(); Safe(6f);
        var pp = Object.FindObjectsByType<PhasePlatform>(FindObjectsSortMode.None).OrderBy(x => Vector2.Distance(x.transform.position, new Vector2(92f, 29f))).First();
        t0 = Time.time;
        while (!pp.Solid || Mathf.Repeat(Time.time + pp.offset, pp.period) > 0.3f) { yield return 0.02f; if (Time.time - t0 > 6f) break; }
        Move(new Vector2(87f, 29.2f));
        yield return 0.8f;
        t0 = Time.time;
        while (!pp.Solid || Mathf.Repeat(Time.time + pp.offset, pp.period) > 0.3f) { yield return 0.02f; if (Time.time - t0 > 6f) break; }
        var rbp0 = PC.GetComponent<Rigidbody2D>();
        rbp0.linearVelocity = Vector2.zero;
        rbp0.position = (Vector2)pp.transform.position + Vector2.up * 0.2f;
        hpBefore = HP.Current;
        yield return 0.6f;
        bool stoodOn = PC.Grounded && PC.transform.position.y > 28.8f;
        Shot("l3_08_phasecloud");
        yield return pp.solidTime;
        Check(stoodOn && !pp.Solid, "Bục mây: đứng được lúc hiện, tan theo nhịp thì hụt chân");
        yield return 2f;
        Check(HP.Current == hpBefore - 1 && PC.Grounded && PC.transform.position.x < 89f, "Rơi xuống vực mây: mất đúng 1 tim, về bờ vực (không về chỗ bục đã tan) " + Pos(PC));
        yield return 1f;

        Heal(); Safe();
        ClearEnemies(new Vector2(158f, 31f), 8f);
        var tor = Object.FindObjectsByType<TornadoHazard>(FindObjectsSortMode.None).OrderBy(x => x.transform.position.x).First();
        hpBefore = HP.Current;
        Move((Vector2)tor.transform.position + Vector2.up * 0.2f);
        float topAfter = 0f;
        for (int i = 0; i < 8; i++) { topAfter = Mathf.Max(topAfter, PC.transform.position.y); yield return 0.05f; }
        Shot("l3_09_tornado");
        Check(HP.Current < hpBefore && topAfter > 30.5f, "Lốc xoáy: mất tim (" + hpBefore + " → " + HP.Current + ") và bị hất tung lên y=" + topAfter.ToString("0.0"));
        yield return 1.5f;

        Heal(); Safe(8f);
        var bridgeWind = WindAt(new Vector2(219f, 29f));
        t0 = Time.time;
        while (!bridgeWind.Blowing) { yield return 0.05f; if (Time.time - t0 > 8f) break; }
        Move(new Vector2(205f, 29.2f));
        yield return 0.4f;
        Check(PC.transform.position.x < 204f, "Ống thổi cuối cầu: đẩy người chơi lùi về phía cánh quạt gai (" + Pos(PC) + ")");
        yield return 2f;

        Heal(); Safe();
        ClearEnemies(new Vector2(200f, 32f), 16f);
        var blade = Object.FindObjectsByType<PathMover>(FindObjectsSortMode.None).Where(m => m.name == "BladeFan").OrderBy(m => Vector2.Distance(m.transform.position, new Vector2(195f, 29.5f))).First();
        hpBefore = HP.Current;
        Move(new Vector2(blade.transform.position.x, 29.2f));
        yield return 0.2f;
        Shot("l3_10_bladefan");
        Check(HP.Current < hpBefore, "Cánh quạt gai trên cầu: chạm vào mất tim (" + hpBefore + " → " + HP.Current + ")");
        yield return 1.5f;

        Heal(); Safe(5f);
        Move(new Vector2(257f, 61.2f));
        yield return 1.5f;
        var boss = Object.FindFirstObjectByType<BossController>();
        Check(boss != null && boss.Active, "Vào đấu trường: Thủ Hộ Gió bắt đầu đánh");
        var kinds = boss.attacks.Select(a => a.GetType().Name).Distinct().ToArray();
        Check(kinds.Length >= 5, "Thủ Hộ Gió có " + kinds.Length + " loại đòn: " + string.Join(", ", kinds));
        Check(boss.maxHp > 26 && boss.restTimes[0] < 2.4f, "Thủ Hộ Gió khó hơn Thủ Hộ Đất: " + boss.maxHp + " máu (Đất 26), nghỉ " + boss.restTimes[0] + " s (Đất 2,4 s)");
        Safe(14f);
        yield return 7f;
        Shot("l3_06_boss");
        for (int i = 0; i < 9; i++) boss.TakeHit(new HitInfo { damage = 1, origin = PC.transform.position, source = HitSource.Sword });
        Safe(14f);
        yield return 9f;
        Shot("l3_07_boss_phase2");
        typeof(BossController).GetField("hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(boss, 4);
        for (int i = 0; i < 60 && boss != null && !boss.Dead; i++)
        {
            Safe(2f);
            boss.TakeHit(new HitInfo { damage = 1, origin = PC.transform.position, source = HitSource.Sword });
            yield return 0.1f;
        }
        yield return 3f;
        Check(data.bosses[2], "Hạ Thủ Hộ Gió, đã lưu cờ boss");
        Check(GameObject.Find("EastSeal") == null || !GameObject.Find("EastSeal").activeInHierarchy, "Thắng boss: cửa đông sang Tổ gió được dọn");
        var mj = typeof(PlayerController).GetProperty("MaxAirJumps", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        int before = (int)mj.GetValue(PC);
        Move(new Vector2(270f, 61.2f));
        yield return 1f;
        int after = (int)mj.GetValue(PC);
        Check(data.sigils[2] && before == 1 && after == 2, "Nhặt Ấn Gió: số lần nhảy trên không " + before + " → " + after + " (nhảy ba)");

        Move(new Vector2(284f, 61.2f));
        yield return 1.5f;
        var shop = Object.FindFirstObjectByType<Shop>();
        Check(Vector2.Distance(PC.transform.position, shop.transform.position) < 2.5f, "Đi vào cổng cuối đấu trường → về quầy hàng " + Pos(PC));

        Move(new Vector2(118.5f, 29.2f));
        yield return 0.5f;
        data.coins = 2000; data.bombLevel = 0; data.bombBag = false; data.heartCrystals = 0;
        ShopUI.Instance.Open();
        yield return 0.2f;
        for (int i = 0; i < 4; i++) { ShopUI.Instance.Buy(1); yield return 0.05f; }
        for (int i = 0; i < 5; i++) { ShopUI.Instance.Buy(2); yield return 0.05f; }
        var heartLabel = ShopUI.Instance.rows[2].buttonLabel.text;
        Check(data.BombLevel == 3, "Cửa hàng Màn 3: nâng bom đủ 3 bậc (bậc hiện tại " + data.BombLevel + ")");
        Check(data.heartCrystals == 3 && heartLabel.Contains("Màn 4") && HP.Max == 8, "Cửa hàng Màn 3: mua được 3 ngọc tim, viên thứ 4 ghi \"" + heartLabel + "\", máu tối đa " + HP.Max);
        ShopUI.Instance.Close();
        yield return 0.3f;

        GameManager.Instance.SetPaused(true);
        yield return 0.3f;
        Check(PauseMenu.Instance.areaText.text.StartsWith("Màn 3 · Vách Gió"), "Menu tạm dừng ghi đúng \"Màn 3 · Vách Gió\"");
        GameManager.Instance.SetPaused(false);
        yield return 0.5f;
    }

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Add(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        File.WriteAllText(Path.GetFullPath("Logs/Level3SmokeTest.txt"), SessionState.GetString(ReportKey, ""));
        bool exit = SessionState.GetBool(ExitKey, false);
        SessionState.SetBool(Flag, false);
        routine = null;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        EditorApplication.ExitPlaymode();
        void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            var backup = SessionState.GetString(BackupKey, "");
            if (string.IsNullOrEmpty(backup)) PlayerPrefs.DeleteKey("save_test_v1"); else PlayerPrefs.SetString("save_test_v1", backup);
            PlayerPrefs.Save();
            if (exit) EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
        EditorApplication.delayCall += Restore;
    }
}

[InitializeOnLoad]
public static class Level4SmokeTest
{
    const string Flag = "L4Smoke.Running";
    const string ReportKey = "L4Smoke.Report";
    const string ErrKey = "L4Smoke.Errors";
    const string ExitKey = "L4Smoke.ExitWhenDone";
    const string BackupKey = "L4Smoke.SaveBackup";

    static IEnumerator routine;
    static float waitUntil;

    static Level4SmokeTest()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    [MenuItem("Tools/Game/Kiểm thử nhanh Màn 4 (Play Mode)", priority = 24)]
    public static void RunFromMenu() => Begin(false);
    public static void RunFromCommandLine() => Begin(true);

    static void Begin(bool exitWhenDone)
    {
        SessionState.SetString(BackupKey, PlayerPrefs.HasKey("save_test_v1") ? PlayerPrefs.GetString("save_test_v1") : "");
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        SessionState.SetBool(ExitKey, exitWhenDone);
        SessionState.SetString(ReportKey, "");
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(Level4Builder.ScenePath, OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (!EditorApplication.isPlaying) return;
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (msg.Contains("Licensing") || msg.Contains("Curl") || msg.Contains("cloud.unity")) return;
        SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add("LỖI: " + msg.Split('\n')[0]);
    }

    static void Add(string line)
    {
        SessionState.SetString(ReportKey, SessionState.GetString(ReportKey, "") + line + "\n");
        Debug.Log("[Smoke4] " + line);
    }

    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add((ok ? "OK   " : "FAIL ") + what);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (routine == null) { routine = Test(); waitUntil = Time.realtimeSinceStartup + 1.5f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        bool more;
        try { more = routine.MoveNext(); }
        catch (System.Exception e) { Check(false, "Ngoại lệ trong kịch bản: " + e.Message); more = false; }
        if (!more) { Finish(); return; }
        waitUntil = Time.realtimeSinceStartup + (routine.Current is float f ? f : 0f);
    }

    static PlayerController PC => PlayerController.Instance;
    static PlayerHealth HP => PC.GetComponent<PlayerHealth>();
    static string Pos(Component c) => c == null ? "(null)" : "(" + c.transform.position.x.ToString("0.0") + ", " + c.transform.position.y.ToString("0.0") + ")";

    static void Move(Vector2 p)
    {
        var rb = PC.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        PC.Respawn(p);
        rb.position = p;
    }

    static void Safe(float seconds = 0f)
    {
        typeof(PlayerHealth).GetField("invulnerableUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(HP, 0f);
        if (seconds > 0f) HP.SetInvulnerable(seconds);
    }

    static void Heal() => HP.Heal(HP.Max);

    static void ClearEnemies(Vector2 around, float radius)
    {
        foreach (var en in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (Vector2.Distance(en.transform.position, around) < radius) Object.Destroy(en.gameObject);
    }

    static bool CameraInPlayerRoom()
    {
        var zone = CameraZone.Find((Vector2)PC.transform.position + Vector2.up * 0.45f);
        return zone != null && zone.Contains(Camera.main.transform.position);
    }

    static T Nearest<T>(Vector2 p) where T : Component =>
        Object.FindObjectsByType<T>(FindObjectsSortMode.None).OrderBy(c => Vector2.Distance(c.transform.position, p)).First();

    static void Shot(string name)
    {
        var dir = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-shotDir").Skip(1).FirstOrDefault();
        if (dir == null) return;
        Directory.CreateDirectory(dir);
        var canvas = GameObject.Find("Canvas HUD").GetComponent<Canvas>();
        var layer = canvas.sortingLayerName;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        canvas.planeDistance = 1f;
        canvas.sortingLayerName = "Foreground";
        canvas.sortingOrder = 1000;
        LevelSnapshot.RenderScreen(Camera.main, canvas, Path.Combine(dir, name + ".png"));
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingLayerName = layer;
        canvas.sortingOrder = 10;
    }

    static readonly (string, Vector2)[] Spots =
    {
        ("A", new Vector2(3f, 71.2f)), ("A đá cứu", new Vector2(16.5f, 69.2f)), ("AS", new Vector2(44f, 78.2f)),
        ("SA", new Vector2(25f, 55.2f)), ("A2 bậc 1", new Vector2(42.5f, 71.2f)), ("A2 đáy", new Vector2(69.5f, 57.2f)),
        ("J", new Vector2(86f, 57.2f)), ("K1 tầng 1", new Vector2(92f, 48.2f)), ("K1 tầng 2", new Vector2(115f, 39.2f)),
        ("K1 tầng 3", new Vector2(80f, 30.2f)), ("K1 bệ phải", new Vector2(110f, 18.2f)), ("K1 đá bước", new Vector2(92.5f, 15.2f)),
        ("K1 đáy trái", new Vector2(80f, 15.2f)), ("K2", new Vector2(58f, 15.2f)), ("KS", new Vector2(36f, 15.2f)),
        ("B1 gờ vào", new Vector2(123f, 57.2f)), ("B1 đảo giữa", new Vector2(142f, 45.2f)), ("B1 gờ ra", new Vector2(168f, 50.2f)),
        ("B2 đầu cầu", new Vector2(175f, 50.2f)), ("B2 cầu", new Vector2(186.5f, 53.2f)), ("B3 chân ống", new Vector2(210.5f, 53.2f)), ("B4", new Vector2(230f, 85.2f)),
        ("BX", new Vector2(275f, 85.2f)),
    };

    static IEnumerator Test()
    {
        var data = GameManager.Instance.Data;
        Check(PC != null && PC.Grounded, "Nhân vật đứng vững ở điểm xuất phát " + Pos(PC));
        var at = Object.FindFirstObjectByType<AreaTitle>();
        Check(at != null && at.cardTitle.text == "HẦM NHAM" && at.cardTop.text == "MÀN 4", "Thẻ tên màn: " + (at != null ? at.cardTop.text + " · " + at.cardTitle.text : "-"));

        int reused = Object.FindObjectsByType<CrumbleBlock>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<TrapSpikes>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<Pendulum>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<FireVent>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<WindCycle>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<PhasePlatform>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<PathMover>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<TornadoHazard>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<Crusher>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<Geyser>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<WaterCannon>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<FallingStalactite>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<BoulderTrap>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<QuickSand>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<LiftPlatform>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<PushBlock>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<KillZone>(FindObjectsSortMode.None).Length;
        Check(reused == 0, "Không dùng lại bẫy Màn 1–3: còn " + reused);
        int tides = Object.FindObjectsByType<LavaTide>(FindObjectsSortMode.None).Length;
        int balls = Object.FindObjectsByType<LavaBall>(FindObjectsSortMode.None).Length;
        int bars = Object.FindObjectsByType<FireBar>(FindObjectsSortMode.None).Length;
        int plates = Object.FindObjectsByType<HeatPlate>(FindObjectsSortMode.None).Length;
        int falls = Object.FindObjectsByType<LavaFall>(FindObjectsSortMode.None).Length;
        int gates = Object.FindObjectsByType<CoolingValve>(FindObjectsSortMode.None).Count(v => v.linked == null);
        bool chase = Object.FindObjectsByType<LavaTide>(FindObjectsSortMode.None).Any(l => l.chase);
        Check(tides >= 4 && chase && balls >= 4 && bars >= 5 && plates >= 6 && falls >= 5 && gates == 2,
            "Bẫy lửa mới: " + tides + " hồ dung nham (có dung nham đuổi), " + balls + " cầu lửa nhảy, " + bars + " thanh lửa xoay, " + plates + " sàn nung, " + falls + " thác dung nham, " + gates + " cổng nhiệt");
        Shot("l4_01_start");

        foreach (var (name, p) in Spots)
        {
            Safe(1.5f);
            Move(p);
            yield return 0.9f;
            Check(PC.Grounded && Vector2.Distance(PC.transform.position, p) < 1.5f && CameraInPlayerRoom(), "Đứng vững + camera đúng phòng ở " + name + " " + Pos(PC));
        }

        Heal(); Safe();
        ClearEnemies(new Vector2(47f, 71f), 8f);
        Move(new Vector2(47.5f, 71.2f));
        int hpBefore = HP.Current;
        var plate = Nearest<HeatPlate>(new Vector2(47.5f, 71f));
        float maxHeat = 0f;
        for (int i = 0; i < 20 && HP.Current == hpBefore; i++) { maxHeat = Mathf.Max(maxHeat, plate.Heat); yield return 0.1f; }
        Shot("l4_02_heatplate");
        Check(HP.Current < hpBefore && maxHeat > 0.8f, "Sàn nung: đứng yên ~1 giây là đỏ rực rồi bỏng (" + hpBefore + " → " + HP.Current + ")");
        yield return 1.5f;

        Heal(); Safe();
        var fall = Nearest<LavaFall>(new Vector2(56.5f, 70f));
        float t0 = Time.time;
        while (fall.Pouring) { yield return 0.05f; if (Time.time - t0 > 8f) break; }
        Move(new Vector2(56.5f, 67.2f));
        yield return 0.1f;
        Safe();
        hpBefore = HP.Current;
        while (!fall.Pouring) { yield return 0.05f; if (Time.time - t0 > 12f) break; }
        yield return 0.3f;
        Shot("l4_03_lavafall");
        Check(HP.Current < hpBefore, "Thác dung nham đang đổ: đứng dưới là mất tim (" + hpBefore + " → " + HP.Current + ")");
        yield return 1.5f;

        Heal(); Safe(30f);
        foreach (var w in Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).Where(b => Vector2.Distance(b.transform.position, new Vector2(31f, 70f)) < 1.5f).ToArray()) Object.Destroy(w.gameObject);
        ClearEnemies(new Vector2(30f, 66f), 12f);
        yield return 0.2f;
        var climb = new (Vector2 from, float dir, float need)[]
        {
            (new Vector2(25.5f, 55.2f), 0f, 57.8f),
            (new Vector2(27.4f, 58.2f), 1f, 60.8f),
            (new Vector2(30.9f, 61.2f), 0f, 63.8f),
            (new Vector2(30.9f, 64.2f), 0f, 66.8f),
            (new Vector2(30.9f, 67.2f), 0f, 69.8f),
            (new Vector2(30.9f, 70.2f), -1f, 70.8f),
        };
        foreach (var (from, dir, need) in climb)
        {
            Move(from);
            yield return 0.5f;
            GameInput.SimulateJump();
            yield return 0.25f;
            GameInput.SimulateJump();
            if (dir != 0f) { yield return 0.2f; GameInput.SimulateHorizontal(dir, 0.35f); }
            yield return 1.3f;
            Check(PC.Grounded && PC.transform.position.y > need, "Hầm than: từ " + from.y.ToString("0") + " nhảy đôi lên được bậc trên (đứng ở " + Pos(PC) + ")");
        }

        Heal(); Safe(10f);
        var valve = Object.FindObjectsByType<CoolingValve>(FindObjectsSortMode.None).Where(v => v.linked == null).OrderBy(v => v.transform.position.x).First();
        Check(valve.gateBlocker.enabled, "Cổng nhiệt Dốc tro đang đóng");
        ClearEnemies(new Vector2(73f, 57f), 6f);
        Move(new Vector2(71f, 57.2f));
        yield return 0.5f;
        GameInput.SimulateInteract();
        yield return 0.3f;
        bool opened = !valve.gateBlocker.enabled;
        GameInput.SimulateHorizontal(1f, 1.4f);
        yield return 1.6f;
        Check(opened && PC.transform.position.x > 77f, "Vặn van làm mát: cổng nguội, chạy qua được " + Pos(PC));
        yield return 4.5f;
        Check(valve.gateBlocker.enabled, "Hết giờ: cổng nhiệt đóng lại");

        Heal(); Safe();
        var bar = Nearest<FireBar>(new Vector2(108.5f, 51f));
        hpBefore = HP.Current;
        Move(new Vector2(108.5f, 48.2f));
        yield return 0.1f;
        Safe();
        for (int i = 0; i < 40 && HP.Current == hpBefore; i++) yield return 0.1f;
        Shot("l4_04_firebar");
        Check(HP.Current < hpBefore, "Thanh lửa xoay quét qua chỗ đứng: mất tim (" + hpBefore + " → " + HP.Current + ")");
        yield return 1.5f;

        Heal(); Safe();
        ClearEnemies(new Vector2(148f, 50f), 16f);
        var tide = Nearest<LavaTide>(new Vector2(145f, 39f));
        t0 = Time.time;
        while (!tide.Warning) { yield return 0.05f; if (Time.time - t0 > 15f) break; }
        Move(new Vector2(148f, 41.2f));
        hpBefore = HP.Current;
        yield return 3.2f;
        Shot("l4_05_lavatide");
        Check(HP.Current == hpBefore - 1 && PC.transform.position.y > tide.highY + 0.5f && PC.Grounded,
            "Dung nham dâng nhấn chìm đảo thấp: mất 1 tim, về chỗ an toàn " + Pos(PC) + " (mặt dung nham " + tide.Level.ToString("0.0") + ")");
        var lb = Nearest<LavaBall>(new Vector2(139.5f, 40f));
        bool ballSeen = false;
        for (int i = 0; i < 40 && !ballSeen; i++) { ballSeen = lb.ball.gameObject.activeSelf; yield return 0.1f; }
        Check(ballSeen, "Cầu lửa vọt lên từ mặt dung nham");

        Heal(); Safe();
        var chaseLava = Object.FindObjectsByType<LavaTide>(FindObjectsSortMode.None).First(l => l.chase);
        Move(new Vector2(217.5f, 56.2f));
        hpBefore = HP.Current;
        yield return 0.5f;
        Check(chaseLava.Chasing, "Lên ván đầu tiên trong ống khói: dung nham bắt đầu dâng đuổi");
        for (int i = 0; i < 80 && HP.Current == hpBefore; i++) yield return 0.1f;
        Shot("l4_06_chase");
        yield return 0.6f;
        Check(HP.Current == hpBefore - 1 && Vector2.Distance(PC.transform.position, new Vector2(210.5f, 53f)) < 2.5f,
            "Bị dung nham đuổi kịp: mất 1 tim, về chân ống khói " + Pos(PC));
        yield return 1.5f;
        Check(chaseLava.Level < 49f, "Dung nham rút về đáy để thử lại (mặt " + chaseLava.Level.ToString("0.0") + ")");
        Safe(4f);
        Move(new Vector2(217.5f, 56.2f));
        yield return 1f;
        Move(new Vector2(220f, 85.2f));
        yield return 2.5f;
        Check(!chaseLava.Chasing && chaseLava.Level < 55f, "Lên tới miệng ống khói: dung nham ngừng đuổi và rút (mặt " + chaseLava.Level.ToString("0.0") + ")");

        Heal(); Safe(60f);
        Move(new Vector2(73.5f, 15.2f));
        yield return 0.3f;
        GameInput.SimulateHorizontal(-1f, 0.6f);
        yield return 1.2f;
        var waveRoom = Object.FindFirstObjectByType<WaveRoom>();
        var gateK2 = GameObject.Find("Gate K2");
        Check(gateK2 != null && gateK2.transform.position.y < 17.5f, "Vào Sảnh Goblin Giáp: cửa sập sau lưng");
        bool armorTested = false;
        t0 = Time.time;
        while (!data.keys[3] && Time.time - t0 < 40f)
        {
            Safe(3f);
            var foes = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Where(e => e.transform.position.x > 40f && e.transform.position.x < 76f && e.transform.position.y < 31f).ToArray();
            foreach (var foe in foes)
            {
                if (!armorTested && foe.name.StartsWith("ArmoredGoblin"))
                {
                    armorTested = true;
                    var rbf = foe.GetComponent<Rigidbody2D>();
                    foe.TakeHit(new HitInfo { damage = 1, origin = (Vector2)foe.transform.position + Vector2.left, source = HitSource.Sword });
                    Check(rbf.linearVelocity.y < 1f && Mathf.Abs(rbf.linearVelocity.x) <= foe.chaseSpeed + 0.1f, "Goblin Giáp trúng đòn không bị đẩy lùi / hất lên (vận tốc " + rbf.linearVelocity + ")");
                    Shot("l4_07_armored");
                }
                foe.TakeHit(new HitInfo { damage = 3, origin = PC.transform.position, source = HitSource.Sword });
            }
            if (Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None).Any(p => p.kind == PickupKind.Key)) Move(new Vector2(58f, 15.2f));
            yield return 0.3f;
        }
        Check(armorTested, "Đợt 3 có Goblin Giáp (elite)");
        Check(data.keys[3], "Hạ đủ 3 đợt: Chìa khóa Lửa rơi ra, nhặt được");
        yield return 0.5f;
        Check(gateK2.transform.position.y > 19f, "Hết trận: cửa sảnh mở lại");
        var portal = Object.FindObjectsByType<Teleport>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.transform.parent != null && t.transform.parent.name.Contains("Sảnh"));
        Check(portal != null && portal.gameObject.activeInHierarchy, "Cổng về Ngã ba trong sảnh bật");

        Heal(); Safe(3f);
        var ember = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).FirstOrDefault(e => e.name.StartsWith("EmberSlime"));
        if (ember != null)
        {
            ember.TakeHit(new HitInfo { damage = 10, origin = ember.transform.position, source = HitSource.Sword });
            yield return 0.2f;
            Check(Object.FindFirstObjectByType<TimedHazard>() != null, "Slime lửa chết để lại vệt lửa");
        }

        Heal(); Safe(5f);
        Move(new Vector2(243f, 85.2f));
        yield return 1.5f;
        var boss = Object.FindFirstObjectByType<BossController>();
        Check(boss != null && boss.Active, "Vào đấu trường: Thủ Hộ Lửa bắt đầu đánh");
        var kinds = boss.attacks.Select(a => a.GetType().Name).Distinct().ToArray();
        Check(kinds.Length >= 6, "Thủ Hộ Lửa có " + kinds.Length + " loại đòn: " + string.Join(", ", kinds));
        Check(boss.maxHp > 30 && boss.restTimes[0] < 2.0f, "Thủ Hộ Lửa khó hơn Thủ Hộ Gió: " + boss.maxHp + " máu (Gió 30), nghỉ " + boss.restTimes[0] + " s (Gió 2,0 s)");
        Safe(16f);
        yield return 8f;
        Shot("l4_08_boss");
        for (int i = 0; i < 12; i++) boss.TakeHit(new HitInfo { damage = 1, origin = PC.transform.position, source = HitSource.Sword });
        Safe(16f);
        yield return 8f;
        Shot("l4_09_boss_phase2");
        typeof(BossController).GetField("hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(boss, 4);
        for (int i = 0; i < 60 && boss != null && !boss.Dead; i++)
        {
            Safe(2f);
            boss.TakeHit(new HitInfo { damage = 1, origin = PC.transform.position, source = HitSource.Sword });
            yield return 0.1f;
        }
        yield return 3f;
        Check(data.bosses[3], "Hạ Thủ Hộ Lửa, đã lưu cờ boss");
        Check(GameObject.Find("EastSeal") == null || !GameObject.Find("EastSeal").activeInHierarchy, "Thắng boss: cửa đông sang Lò rèn được dọn");
        Move(new Vector2(256f, 85.2f));
        yield return 1f;
        Check(data.sigils[3], "Nhặt Ấn Lửa (Kiếm lửa)");
        Move(new Vector2(270f, 85.2f));
        yield return 1.5f;
        var shop = Object.FindFirstObjectByType<Shop>();
        Check(Vector2.Distance(PC.transform.position, shop.transform.position) < 2.5f, "Đi vào cổng cuối đấu trường → về quầy hàng " + Pos(PC));

        GameManager.Instance.SetPaused(true);
        yield return 0.3f;
        Check(PauseMenu.Instance.areaText.text.StartsWith("Màn 4 · Hầm Nham"), "Menu tạm dừng ghi đúng \"Màn 4 · Hầm Nham\"");
        GameManager.Instance.SetPaused(false);
        yield return 0.5f;
    }

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Add(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        File.WriteAllText(Path.GetFullPath("Logs/Level4SmokeTest.txt"), SessionState.GetString(ReportKey, ""));
        bool exit = SessionState.GetBool(ExitKey, false);
        SessionState.SetBool(Flag, false);
        routine = null;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        EditorApplication.ExitPlaymode();
        void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            var backup = SessionState.GetString(BackupKey, "");
            if (string.IsNullOrEmpty(backup)) PlayerPrefs.DeleteKey("save_test_v1"); else PlayerPrefs.SetString("save_test_v1", backup);
            PlayerPrefs.Save();
            if (exit) EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
        EditorApplication.delayCall += Restore;
    }
}

[InitializeOnLoad]
public static class Level5SmokeTest
{
    const string Flag = "L5Smoke.Running";
    const string ReportKey = "L5Smoke.Report";
    const string ErrKey = "L5Smoke.Errors";
    const string ExitKey = "L5Smoke.ExitWhenDone";
    const string BackupKey = "L5Smoke.SaveBackup";

    static IEnumerator routine;
    static float waitUntil;

    static Level5SmokeTest()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
    }

    [MenuItem("Tools/Game/Kiểm thử nhanh Màn 5 (Play Mode)", priority = 25)]
    public static void RunFromMenu() => Begin(false);
    public static void RunFromCommandLine() => Begin(true);

    static void Begin(bool exitWhenDone)
    {
        SessionState.SetString(BackupKey, PlayerPrefs.HasKey("save_test_v1") ? PlayerPrefs.GetString("save_test_v1") : "");
        PlayerPrefs.DeleteKey("save_test_v1");
        SessionState.SetBool(Flag, true);
        SessionState.SetBool(ExitKey, exitWhenDone);
        SessionState.SetString(ReportKey, "");
        SessionState.SetInt(ErrKey, 0);
        EditorSceneManager.OpenScene(Level5Builder.ScenePath, OpenSceneMode.Single);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (!EditorApplication.isPlaying) return;
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (msg.Contains("Licensing") || msg.Contains("Curl") || msg.Contains("cloud.unity")) return;
        SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add("LỖI: " + msg.Split('\n')[0]);
    }

    static void Add(string line)
    {
        SessionState.SetString(ReportKey, SessionState.GetString(ReportKey, "") + line + "\n");
        Debug.Log("[Smoke5] " + line);
    }

    static void Check(bool ok, string what)
    {
        if (!ok) SessionState.SetInt(ErrKey, SessionState.GetInt(ErrKey, 0) + 1);
        Add((ok ? "OK   " : "FAIL ") + what);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        if (routine == null) { routine = Test(); waitUntil = Time.realtimeSinceStartup + 1.5f; }
        if (Time.realtimeSinceStartup < waitUntil) return;
        bool more;
        try { more = routine.MoveNext(); }
        catch (System.Exception e) { Check(false, "Ngoại lệ trong kịch bản: " + e.Message); more = false; }
        if (!more) { Finish(); return; }
        waitUntil = Time.realtimeSinceStartup + (routine.Current is float f ? f : 0f);
    }

    static PlayerController PC => PlayerController.Instance;
    static PlayerHealth HP => PC.GetComponent<PlayerHealth>();
    static string Pos(Component c) => c == null ? "(null)" : "(" + c.transform.position.x.ToString("0.0") + ", " + c.transform.position.y.ToString("0.0") + ")";

    static void Move(Vector2 p)
    {
        var rb = PC.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        PC.Respawn(p);
        rb.position = p;
    }

    static void Drop(Vector2 p, float vy)
    {
        var rb = PC.GetComponent<Rigidbody2D>();
        rb.position = p;
        PC.transform.position = p;
        rb.linearVelocity = new Vector2(0f, vy);
        PC.ResetFall();
    }

    static void Safe(float seconds = 0f)
    {
        typeof(PlayerHealth).GetField("invulnerableUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(HP, 0f);
        if (seconds > 0f) HP.SetInvulnerable(seconds);
    }

    static void Heal() => HP.Heal(HP.Max);

    static void ClearEnemies(Vector2 around, float radius)
    {
        foreach (var en in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (Vector2.Distance(en.transform.position, around) < radius) Object.Destroy(en.gameObject);
    }

    static bool CameraInPlayerRoom()
    {
        var zone = CameraZone.Find((Vector2)PC.transform.position + Vector2.up * 0.45f);
        return zone != null && zone.Contains(Camera.main.transform.position);
    }

    static T Nearest<T>(Vector2 p) where T : Component =>
        Object.FindObjectsByType<T>(FindObjectsSortMode.None).OrderBy(c => Vector2.Distance(c.transform.position, p)).First();

    static void SkipStory(StoryPlayer sp) =>
        typeof(StoryPlayer).GetField("skipAll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(sp, true);

    static void Shot(string name)
    {
        var dir = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-shotDir").Skip(1).FirstOrDefault();
        if (dir == null) return;
        Directory.CreateDirectory(dir);
        var list = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        if (list.Length == 0 || Camera.main == null) return;
        var saved = list.Select(c => (c, c.sortingLayerName, c.sortingOrder)).ToArray();
        foreach (var c in list)
        {
            int order = c.sortingOrder;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = Camera.main;
            c.planeDistance = 1f;
            c.sortingLayerName = "Foreground";
            c.sortingOrder = 1000 + order;
        }
        LevelSnapshot.RenderScreen(Camera.main, list[0], Path.Combine(dir, name + ".png"));
        foreach (var (c, layer, order) in saved)
        {
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingLayerName = layer;
            c.sortingOrder = order;
        }
    }

    static readonly (string, Vector2)[] Spots =
    {
        ("R0", new Vector2(100f, 41.2f)), ("G sảnh", new Vector2(125f, 41.2f)), ("G gờ trái", new Vector2(123f, 55.2f)),
        ("G gờ phải (trước rào)", new Vector2(153f, 59.2f)), ("W đầu", new Vector2(114f, 55.2f)), ("W giữa", new Vector2(93f, 55.2f)),
        ("W cuối", new Vector2(36f, 55.2f)), ("WS", new Vector2(12.5f, 55.2f)), ("E đầu", new Vector2(168f, 41.2f)),
        ("E cuối", new Vector2(222f, 41.2f)), ("N đáy", new Vector2(135f, 67.2f)), ("N gờ 3", new Vector2(151f, 76.2f)),
        ("N đỉnh", new Vector2(150f, 82.2f)), ("S đáy", new Vector2(137f, 19.2f)), ("S cuối", new Vector2(191f, 19.2f)),
        ("SS", new Vector2(202f, 19.2f)), ("AR cửa", new Vector2(166f, 59.2f)),
        ("E2 gờ vào", new Vector2(232f, 41.2f)), ("E2 thung", new Vector2(243f, 31.2f)), ("E2 bệ cao", new Vector2(289f, 47.2f)),
        ("S2 ván trên", new Vector2(189f, 12.2f)), ("S2 đáy", new Vector2(185f, -6.8f)), ("S2 cuối", new Vector2(146.5f, -6.8f)),
    };

    static IEnumerator Test()
    {
        var data = GameManager.Instance.Data;
        for (int i = 0; i < 4; i++) data.sigils[i] = true;

        var intro = Object.FindObjectsByType<StoryPlayer>(FindObjectsSortMode.None).First(s => s.onceId == "story_l5_intro");
        float t0 = Time.time;
        while (!intro.Playing && Time.time - t0 < 7f) yield return 0.1f;
        yield return 1.5f;
        Check(intro.Playing && PC.Locked, "Vào Cội Nguồn: lời dẫn truyện hiện, nhân vật đứng yên nghe");
        Shot("l5_01_story");
        SkipStory(intro);
        yield return 1.5f;
        Check(intro.Finished && !PC.Locked && GameManager.Instance.IsCollected("story_l5_intro"), "Bỏ qua / xem xong lời dẫn: chơi tiếp, lần sau không chiếu lại");

        var at = Object.FindFirstObjectByType<AreaTitle>();
        Check(at != null && at.cardTitle.text == "CỘI NGUỒN" && at.cardTop.text == "MÀN 5", "Thẻ tên màn: " + (at != null ? at.cardTop.text + " · " + at.cardTitle.text : "-"));
        int reused = Object.FindObjectsByType<CrumbleBlock>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<TrapSpikes>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<Pendulum>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<FireVent>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<WindCycle>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<PhasePlatform>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<PathMover>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<TornadoHazard>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<Crusher>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<Geyser>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<WaterCannon>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<FallingStalactite>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<BoulderTrap>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<QuickSand>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<LiftPlatform>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<PushBlock>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<LavaTide>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<LavaBall>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<FireBar>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<HeatPlate>(FindObjectsSortMode.None).Length + Object.FindObjectsByType<LavaFall>(FindObjectsSortMode.None).Length
            + Object.FindObjectsByType<CoolingValve>(FindObjectsSortMode.None).Length;
        Check(reused == 0, "Không dùng lại bẫy Màn 1–4: còn " + reused);
        int pads = Object.FindObjectsByType<BouncePad>(FindObjectsSortMode.None).Length;
        int tendrils = Object.FindObjectsByType<ThornTendril>(FindObjectsSortMode.None).Length;
        int pods = Object.FindObjectsByType<SporePod>(FindObjectsSortMode.None).Length;
        int mines = Object.FindObjectsByType<SeedMine>(FindObjectsSortMode.None).Length;
        int buds = Object.FindObjectsByType<WaterBud>(FindObjectsSortMode.None).Length;
        Check(pads >= 4 && tendrils >= 4 && pods >= 4 && mines >= 5 && buds >= 6,
            "Bẫy mới: " + pads + " hoa nảy, " + tendrils + " roi rễ, " + pods + " vỏ bào tử, " + mines + " mầm nổ, " + buds + " đài mầm");

        foreach (var (name, p) in Spots)
        {
            Safe(1.5f);
            Move(p);
            yield return 0.9f;
            Check(PC.Grounded && Vector2.Distance(PC.transform.position, p) < 1.5f && CameraInPlayerRoom(), "Đứng vững + camera đúng phòng ở " + name + " " + Pos(PC));
        }

        Heal(); Safe(10f);
        Move(new Vector2(125.8f, 41.2f));
        yield return 0.4f;
        GameInput.SimulateHorizontal(1f, 0.55f);
        float maxY = 0f;
        for (int i = 0; i < 8; i++) { maxY = Mathf.Max(maxY, PC.transform.position.y); yield return 0.1f; }
        Check(maxY < 42.5f, "Đi bộ ngang qua hoa nảy: không bị bật (cao nhất y=" + maxY.ToString("0.0") + ")");
        var launches = new (string what, Vector2 pad, float need)[]
        {
            ("Hoa nảy trái → gờ Nhánh Nước", new Vector2(128f, 43.5f), 55.5f),
            ("Hoa nảy giữa → lỗ trần lên Nhánh Gió", new Vector2(141.5f, 43.5f), 68f),
            ("Hoa nảy phải → gờ Đấu trường", new Vector2(149.5f, 43.5f), 60f),
            ("Hoa nảy Thung rễ đá → bệ Bệ Đất", new Vector2(279.5f, 33.5f), 47.5f),
        };
        foreach (var (what, pad, need) in launches)
        {
            Safe(5f);
            Drop(pad, -6f);
            maxY = 0f;
            for (int i = 0; i < 25; i++) { maxY = Mathf.Max(maxY, PC.transform.position.y); yield return 0.05f; }
            Check(maxY > need, what + ": bật lên y=" + maxY.ToString("0.0") + " (cần > " + need + ")");
            yield return 1.2f;
        }

        var bud = Nearest<WaterBud>(new Vector2(106f, 55f));
        if (bud.sr != null) Check(!bud.platform.enabled, "Đài mầm khép: chưa đứng được");
        bud.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword });
        if (bud.sr != null) Check(!bud.platform.enabled, "Chém kiếm: đài mầm không nở");
        bud.TakeHit(new HitInfo { damage = 2, source = HitSource.Water, explosive = true });
        Check(bud.platform.enabled && bud.Open, "Trúng Bom Nước: đài mầm nở thành bệ đứng");
        Safe(4f);
        Move(new Vector2(106f, 55.3f));
        yield return 0.8f;
        Shot("l5_02_waterbud");
        Check(PC.Grounded && PC.transform.position.y > 54.8f, "Đứng được trên đài mầm đã nở " + Pos(PC));
        yield return 11f;

        ClearEnemies(new Vector2(88f, 56f), 10f);
        var offTendrils = Object.FindObjectsByType<ThornTendril>(FindObjectsSortMode.None).Where(t => Vector2.Distance(t.transform.position, new Vector2(89.4f, 56f)) < 3f).ToArray();
        foreach (var td in offTendrils) td.gameObject.SetActive(false);
        Safe(30f);
        Move(new Vector2(88.9f, 55.2f));
        yield return 0.5f;
        GameInput.SimulateHorizontal(-1f, 0.08f);
        yield return 0.3f;
        GameInput.SimulateBomb();
        yield return 1.6f;
        var b86 = Nearest<WaterBud>(new Vector2(85f, 55f));
        Shot("l5_02b_throw");
        bool allOpen = Object.FindObjectsByType<WaterBud>(FindObjectsSortMode.None).Where(b => b.transform.position.x > 79f && b.transform.position.x < 88f).All(b => b.Open);
        Check(b86.Open && allOpen, "Ném Bom Nước (K) từ mép đầm thứ 2: nước lan, cả 2 đài mầm nở thành lối đi");
        GameInput.SimulateHorizontal(-1f, 2.2f);
        GameInput.SimulateJump(); yield return 0.3f; GameInput.SimulateJump();
        yield return 0.9f;
        GameInput.SimulateJump(); yield return 0.3f; GameInput.SimulateJump();
        yield return 1.4f;
        Check(PC.Grounded && PC.transform.position.x < 79f && PC.transform.position.y > 54.5f, "Đi qua đầm thứ 2 trên các đài mầm đã nở " + Pos(PC));
        foreach (var td in offTendrils) td.gameObject.SetActive(true);
        Safe(30f);
        int hpW = HP.Current;
        Move(new Vector2(109.6f, 55.2f));
        yield return 0.5f;
        GameInput.SimulateHorizontal(-1f, 1.6f);
        GameInput.SimulateJump();
        yield return 0.3f;
        GameInput.SimulateJump();
        yield return 0.3f;
        GameInput.SimulateJump();
        yield return 1.6f;
        Check(PC.Grounded && PC.transform.position.x < 101f && PC.transform.position.y > 54.5f, "Đầm 7 ô ở cửa Nhánh Nước: nhảy ba qua được " + Pos(PC));

        GameManager.Instance.Data.sigils[1] = false;
        var seal = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).Where(b => b.name == "SealStone").OrderBy(b => b.transform.position.x).First();
        seal.TakeHit(new HitInfo { damage = 3, source = HitSource.Sword, fire = true });
        seal.TakeHit(new HitInfo { damage = 3, source = HitSource.Sword, explosive = true });
        yield return 0.2f;
        Check(seal != null && seal.hp == 2, "Đá phong ấn: kiếm / bom không làm gì được");
        seal.TakeHit(new HitInfo { damage = 3, source = HitSource.Heavy });
        seal.TakeHit(new HitInfo { damage = 3, source = HitSource.Heavy });
        yield return 0.3f;
        Check(seal == null, "Đá phong ấn: 2 Đòn nặng (I) là vỡ");
        GameManager.Instance.Data.sigils[1] = true;
        var bramble = Object.FindObjectsByType<Breakable>(FindObjectsSortMode.None).Where(b => b.name == "BrambleWall").OrderBy(b => b.transform.position.x).First();
        bramble.TakeHit(new HitInfo { damage = 3, source = HitSource.Heavy });
        yield return 0.1f;
        Check(bramble != null && bramble.hp == 2, "Bụi gai: Đòn nặng không đốt được");
        bramble.TakeHit(new HitInfo { damage = 2, source = HitSource.Sword, fire = true });
        bramble.TakeHit(new HitInfo { damage = 2, source = HitSource.Sword, fire = true });
        yield return 0.3f;
        Check(bramble == null, "Bụi gai: chém Kiếm lửa là cháy rụi");

        Heal(); Safe();
        ClearEnemies(new Vector2(62f, 56f), 8f);
        Move(new Vector2(63.2f, 55.2f));
        int hpBefore = HP.Current;
        GameManager.Instance.Data.sigils[0] = false;
        yield return 1.4f;
        GameManager.Instance.Data.sigils[0] = true;
        Shot("l5_03_mine");
        Check(HP.Current < hpBefore, "Mầm nổ: tới gần là phồng lên rồi nổ (" + hpBefore + " → " + HP.Current + ")");
        yield return 1.5f;
        Heal(); Safe();
        ClearEnemies(new Vector2(93f, 56f), 6f);
        var tendril = Nearest<ThornTendril>(new Vector2(89.4f, 56f));
        Move(new Vector2(92f, 55.2f));
        hpBefore = HP.Current;
        for (int i = 0; i < 30 && HP.Current == hpBefore; i++) yield return 0.1f;
        Shot("l5_04_tendril");
        Check(HP.Current < hpBefore, "Roi rễ: báo tím rồi quất trúng người đứng trong tầm");
        yield return 1.5f;
        Heal(); Safe();
        ClearEnemies(new Vector2(95f, 60f), 10f);
        Move(new Vector2(97f, 55.2f));
        bool boltSeen = false;
        for (int i = 0; i < 50 && !boltSeen; i++)
        {
            var bolt = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).FirstOrDefault(p => p.name.StartsWith("DarkBolt"));
            if (bolt != null && bolt.homing > 0f) { boltSeen = true; Shot("l5_05_sporepod"); }
            yield return 0.1f;
        }
        Check(boltSeen, "Vỏ bào tử: phun cầu bóng tối đuổi theo người chơi");
        var pod = Nearest<SporePod>(new Vector2(95f, 69f));
        for (int i = 0; i < 3; i++) pod.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword });
        yield return 0.2f;
        Check(pod == null, "Chém vỏ bào tử 3 nhát: vỡ hẳn");

        var hud = Object.FindFirstObjectByType<AltarHud>();
        var altars = Object.FindObjectsByType<Altar>(FindObjectsSortMode.None).OrderBy(a => a.element).ToArray();
        Check(altars.Length == 4, "Có đủ 4 bệ Ấn ở 4 nhánh");
        foreach (var a in altars)
        {
            Heal(); Safe(8f);
            ClearEnemies(a.transform.position, 8f);
            Move((Vector2)a.transform.position + new Vector2(0f, 0.2f));
            yield return 0.6f;
            GameInput.SimulateInteract();
            yield return 1.4f;
            Check(data.altarsFound[a.element] && data.altarsPlaced[a.element] && !a.beam.activeSelf && a.seed.enabled && a.sr.transform.Find("Glow") != null && a.sr.transform.Find("Glow").GetComponent<SpriteRenderer>().enabled, "Đặt Ấn " + Elements.Names[a.element] + " vào bệ: hình Ấn nằm trên bệ, viền bệ và cờ sáng, không còn tia sáng");
            yield return 0.6f;
            Move((Vector2)a.transform.position + new Vector2(3.2f, 0.2f)); yield return 1.2f; Shot("l5_altar_" + a.element); Move((Vector2)a.transform.position + new Vector2(0f, 0.2f)); yield return 0.3f;
            if (a.element == 0) Shot("l5_06_altar");
        }
        Check(hud != null && hud.label.text.Contains("4/4"), "HUD: " + (hud != null ? hud.label.text : "-"));
        var reveal = Object.FindFirstObjectByType<BarrierReveal>();
        Move(new Vector2(125f, 41.2f));
        yield return 1f;
        Shot("l5_07_barrier");
        yield return 3f;
        Check(!reveal.block.enabled && !PC.Locked, "Đủ 4 Ấn: camera lia tới rào rễ, rào mở lối vào lõi cây");

        Heal(); Safe(8f);
        Move(new Vector2(170f, 59.2f));
        yield return 1.5f;
        var boss = Object.FindFirstObjectByType<BossController>();
        Check(boss != null && boss.Active, "Vào đấu trường: Cây Nguồn Hóa Tối bắt đầu");
        var kinds = boss.attacks.Select(a => a.GetType().Name).Distinct().ToArray();
        Check(kinds.Length >= 7, "Cây Nguồn có " + kinds.Length + " loại đòn: " + string.Join(", ", kinds));
        Check(boss.maxHp > 36 && boss.vulnerableOnlyWhileResting, "Boss cuối khó nhất: " + boss.maxHp + " máu (Lửa 36), chỉ nhận đòn khi lõi mở");
        var hpField = typeof(BossController).GetField("hp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        t0 = Time.time;
        while (boss.Resting && Time.time - t0 < 8f) yield return 0.05f;
        int bh = (int)hpField.GetValue(boss);
        boss.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword });
        Check((int)hpField.GetValue(boss) == bh, "Lõi khép (đang ra đòn): đánh không mất máu");
        Safe(20f);
        yield return 6f;
        Shot("l5_08_boss");
        t0 = Time.time;
        while (!boss.Resting && Time.time - t0 < 10f) yield return 0.05f;
        bh = (int)hpField.GetValue(boss);
        boss.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword });
        Check((int)hpField.GetValue(boss) == bh - 1, "Lõi mở (đang nghỉ): đánh trúng mất máu");
        hpField.SetValue(boss, 1);
        while (!boss.Resting) yield return 0.05f;
        boss.TakeHit(new HitInfo { damage = 1, source = HitSource.Sword });
        Check(boss.Dead && data.finalBossDefeated, "Hạ Cây Nguồn Hóa Tối, đã lưu cờ hoàn thành");

        var fin = Object.FindFirstObjectByType<FinaleSequence>();
        yield return 4f;
        Check(PC.Locked, "Cảnh hồi sinh: khóa điều khiển, camera lia lên Cây Thế Giới");
        Shot("l5_09_heart");
        yield return 6f;
        Shot("l5_10_restoring");
        yield return 4f;
        Check(fin.treeRestored.color.a > 0.95f && fin.treeCorrupt.color.a < 0.05f, "Cây Thế Giới chuyển từ hóa tối sang hồi sinh");
        Shot("l5_11_restored");
        while (!fin.epilogue.Playing && Time.time - t0 < 60f) yield return 0.2f;
        yield return 2f;
        Check(fin.epilogue.Playing, "Lời kết hiện sau khi cây hồi sinh");
        Shot("l5_12_epilogue");
        SkipStory(fin.epilogue);
        t0 = Time.time;
        while (SceneManager.GetActiveScene().name != "Ending" && Time.time - t0 < 10f) yield return 0.2f;
        yield return 3f;
        Check(SceneManager.GetActiveScene().name == "Ending" && Object.FindFirstObjectByType<CreditsRoll>() != null, "Chuyển sang cảnh Kết: danh sách thực hiện cuộn lên");
        var roll = Object.FindFirstObjectByType<CreditsRoll>();
        Check(roll != null && !roll.body.text.Contains("{time}"), "Cảnh kết hiện thống kê hành trình");
        yield return 4f;
        Shot("l5_13_credits");

        GameManager.Instance.Go("Prologue", false);
        t0 = Time.time;
        while (SceneManager.GetActiveScene().name != "Prologue" && Time.time - t0 < 10f) yield return 0.2f;
        yield return 3f;
        var pro = Object.FindFirstObjectByType<StoryPlayer>();
        Check(pro != null && pro.Playing, "Cảnh mở đầu: kể chuyện Cây Thế Giới bị ăn mòn");
        Shot("l5_14_prologue");
        if (pro != null) SkipStory(pro);
        t0 = Time.time;
        while (SceneManager.GetActiveScene().name != "Level1" && Time.time - t0 < 12f) yield return 0.2f;
        Check(SceneManager.GetActiveScene().name == "Level1", "Xong mở đầu: vào Màn 1");
    }

    static void Finish()
    {
        int errors = SessionState.GetInt(ErrKey, 0);
        Add(errors == 0 ? "KẾT QUẢ: TẤT CẢ ĐỀU QUA" : "KẾT QUẢ: " + errors + " lỗi");
        File.WriteAllText(Path.GetFullPath("Logs/Level5SmokeTest.txt"), SessionState.GetString(ReportKey, ""));
        bool exit = SessionState.GetBool(ExitKey, false);
        SessionState.SetBool(Flag, false);
        routine = null;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        EditorApplication.ExitPlaymode();
        void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
            var backup = SessionState.GetString(BackupKey, "");
            if (string.IsNullOrEmpty(backup)) PlayerPrefs.DeleteKey("save_test_v1"); else PlayerPrefs.SetString("save_test_v1", backup);
            PlayerPrefs.Save();
            if (exit) EditorApplication.Exit(errors == 0 ? 0 : 1);
        }
        EditorApplication.delayCall += Restore;
    }
}
