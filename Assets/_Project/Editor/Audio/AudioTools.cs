using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AudioAssigner
{
    const string Root = "Assets/Audio/";

    static readonly Dictionary<string, string> Files = new Dictionary<string, string>
    {
        { "jumpSound", "Player/DiChuyen/NhanVat_Nhay" },
        { "doubleJumpSound", "Player/DiChuyen/NhanVat_NhayTrenKhong" },
        { "landSound", "Player/DiChuyen/NhanVat_TiepDat_1" },
        { "rollSound", "Player/DiChuyen/NhanVat_Lan" },
        { "swimSound", "Player/DiChuyen/NhanVat_Boi_1" },
        { "splashSound", "Player/DiChuyen/NhanVat_RoiXuongNuoc" },
        { "teleportSound", "Player/DiChuyen/NhanVat_DichChuyen" },
        { "footstepSound", "Player/DiChuyen/NhanVat_BuocChan" },
        { "hurtSound", "Player/TrangThai/NhanVat_BiThuong" },
        { "deathSound", "Player/TrangThai/NhanVat_GucNga" },
        { "drinkSound", "Player/TrangThai/NhanVat_UongThuoc" },
        { "slash1Sound", "Player/ChienDau/Danh_ChemNhat1_a" },
        { "slash2Sound", "Player/ChienDau/Danh_ChemNhat2_a" },
        { "slash3Sound", "Player/ChienDau/Danh_ChemNhat3" },
        { "hitSound", "Player/ChienDau/Danh_TrungDon_1" },
        { "throwSound", "Player/ChienDau/Danh_NemBom" },
        { "bombSound", "Player/ChienDau/Danh_BomNo_1" },
        { "waterBurstSound", "Player/ChienDau/Danh_BomNuocNo" },
        { "enemyDieSound", "Quai/Quai_Chet" },
        { "goblinTellSound", "Quai/Quai_GoblinSapDanh" },
        { "coinSound", "VatPham/VatPham_NhatXu" },
        { "potionPickSound", "VatPham/VatPham_NhatThuoc" },
        { "vaseSound", "VatPham/VatPham_VoBinh" },
        { "chestSound", "VatPham/VatPham_MoRuong" },
        { "keySound", "VatPham/VatPham_ChiaKhoa" },
        { "wallBreakSound", "VatPham/VatPham_VoTuongBiMat" },
        { "checkpointSound", "CoQuan/CoQuan_ChuongNghi" },
        { "doorSound", "CoQuan/CoQuan_MoCua" },
        { "leverSound", "CoQuan/CoQuan_CanGat" },
        { "stoneRiseSound", "CoQuan/CoQuan_KhoiDaNang" },
        { "gateSound", "CoQuan/CoQuan_CongSong" },
        { "crumbleSound", "CoQuan/CoQuan_SanSut_Sap" },
        { "crumbleShakeSound", "CoQuan/CoQuan_SanSut_Rung" },
        { "spikesSound", "Bay/Bay_Gai" },
        { "maceSound", "Bay/Bay_Chuy" },
        { "crusherSound", "Bay/Bay_KhoiNghien_Nen" },
        { "crusherWarnSound", "Bay/Bay_KhoiNghien_BaoTruoc" },
        { "cannonSound", "Bay/Bay_SungNuoc_Set" },
        { "stalactiteCrackSound", "Bay/Bay_ThachNhu_Nut" },
        { "stalactiteBreakSound", "Bay/Bay_ThachNhu_Vo" },
        { "geyserSound", "Bay/Bay_CotPhun_Phun" },
        { "geyserWarnSound", "Bay/Bay_CotPhun_BaoTruoc" },
        { "uiSelectSound", "GiaoDien/GiaoDien_Chon" },
        { "uiMoveSound", "GiaoDien/GiaoDien_DiChuyen" },
        { "uiErrorSound", "GiaoDien/GiaoDien_BaoLoi" },
        { "pauseSound", "GiaoDien/GiaoDien_TamDung" },
        { "noticeSound", "GiaoDien/GiaoDien_ThongBao" },
        { "shopOpenSound", "GiaoDien/GiaoDien_MoCuaHang" },
        { "shopBuySound", "GiaoDien/GiaoDien_MuaHang" },
        { "caveMusic", "NhacNen/Nhac_HangDong" },
        { "restMusic", "NhacNen/Nhac_PhongNghi" },
        { "shopMusic", "NhacNen/Nhac_CuaHang" },
        { "bossMusic", "NhacNen/Nhac_DanhBoss" },
        { "menuMusic", "NhacNen/Nhac_Menu" },
        { "sigilJingle", "NhacNgan/NhacNgan_NhatAn" },
        { "keyJingle", "NhacNgan/NhacNgan_NhatChiaKhoa" },
        { "victoryJingle", "NhacNgan/NhacNgan_ChienThang" }
    };

    static readonly Dictionary<string, string> BossFiles = new Dictionary<string, string>
    {
        { "bossRoarSound", "Gam" },
        { "bossTellSound", "BaoTruocDon" },
        { "bossLandSound", "DapDat" },
        { "bossShotSound", "Ban" },
        { "bossDieSound", "GucNga" }
    };

    static readonly string[] BossFolders = { "Man1_ThuHoNuoc", "Man2_ThuHoDat", "Man3_ThuHoGio", "Man4_ThuHoLua", "Man5_CayNguon" };

    static readonly string[] SceneNames = { "MainMenu", "Prologue", "Level1", "Level2", "Level3", "Level4", "Level5", "Ending" };

    [MenuItem("Tools/Game/Gắn âm thanh vào các ô còn trống", priority = 30)]
    public static void AssignAll()
    {
        int total = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            total += AssignPrefab(AssetDatabase.GUIDToAssetPath(guid));
        foreach (var name in SceneNames)
            total += AssignScene("Assets/Scenes/" + name + ".unity");
        AssetDatabase.SaveAssets();
        Debug.Log("[Audio] Đã gắn " + total + " ô âm thanh");
    }

    public static void Assign(string scenePath) => AssignScene(scenePath);

    static int AssignPrefab(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        int count = AssignObject(root, 0);
        if (count > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return count;
    }

    static int AssignScene(string path)
    {
        if (!File.Exists(path)) return 0;
        var scene = SceneManager.GetActiveScene().path == path ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        int level = scene.name.StartsWith("Level") ? scene.name[5] - '1' : 0;
        bool changed = false;
        int count = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "AudioManager")
            {
                Object.DestroyImmediate(root);
                changed = true;
                continue;
            }
            foreach (var player in root.GetComponentsInChildren<PlayerController>(true))
            {
                if (player.GetComponent<PlayerFootsteps>() == null) { player.gameObject.AddComponent<PlayerFootsteps>(); changed = true; }
                if (player.GetComponent<WaterShield>() == null) { player.gameObject.AddComponent<WaterShield>(); changed = true; }
            }
            count += AssignObject(root, level);
        }
        if (changed || count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        return count;
    }

    static int AssignObject(GameObject root, int level)
    {
        int count = 0;
        foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component == null || component.GetType().Assembly != typeof(PlayerController).Assembly) continue;
            var data = new SerializedObject(component);
            bool changed = false;
            foreach (var field in component.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType != typeof(AudioClip)) continue;
                var property = data.FindProperty(field.Name);
                var scene = component.gameObject.scene;
                bool perLevel = BossFiles.ContainsKey(field.Name) || field.Name == "levelMusic";
                if (property == null || (property.objectReferenceValue != null && !(perLevel && scene.IsValid() && level > 0 && !property.prefabOverride))) continue;
                var clip = Find(component, field.Name, level, scene.name);
                if (clip == null || property.objectReferenceValue == clip) continue;
                property.objectReferenceValue = clip;
                changed = true;
                count++;
            }
            if (changed) data.ApplyModifiedPropertiesWithoutUndo();
        }
        return count;
    }

    static AudioClip Find(MonoBehaviour component, string field, int level, string sceneName)
    {
        string file;
        if (field == "openSound")
            file = ((LootContainer)component).openWithE ? Files["chestSound"] : Files["vaseSound"];
        else if (field == "levelMusic")
            file = sceneName == "Prologue" ? Files["menuMusic"] : sceneName == "Level1" || sceneName == "Level3" ? "NhacNen/Nhac_KhuRung" : Files["caveMusic"];
        else if (BossFiles.TryGetValue(field, out var part))
            file = "Boss/" + BossFolders[level] + "/Boss" + (level + 1) + "_" + part;
        else if (!Files.TryGetValue(field, out file))
        {
            Debug.LogError("[Audio] Chưa khai file cho ô " + field);
            return null;
        }
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + file + ".wav");
        if (clip == null) Debug.LogError("[Audio] Không thấy " + Root + file + ".wav");
        return clip;
    }
}

public static class AudioReplacer
{
    const string TempDir = "Assets/_TempAudioSrc";
    const int Rate = 44100;
    public const string CreditsPath = "Assets/Audio/NGUON_AM_THANH.txt";

    struct Layer { public string file; public float gain, delay, pitch; }
    class Recipe { public string target; public float max; public Layer[] layers; }

    static readonly Dictionary<string, string> Packs = new Dictionary<string, string>
    {
        { "R", "kenney_rpg-audio" }, { "I", "kenney_impact-sounds" }, { "U", "kenney_interface-sounds" },
        { "S", "kenney_sci-fi-sounds" }, { "J", "kenney_music-jingles" }, { "M", "music" },
    };

    static Recipe Rx(string target, float max, params string[] layers) => new Recipe
    {
        target = target, max = max,
        layers = layers.Select(s =>
        {
            var l = new Layer { gain = 1f, pitch = 1f };
            int cut = s.IndexOfAny(new[] { '*', '@', '^' });
            l.file = cut < 0 ? s : s.Substring(0, cut);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(s, @"([*@^])([0-9.]+)"))
            {
                float v = float.Parse(m.Groups[2].Value, inv);
                if (m.Groups[1].Value == "*") l.gain = v; else if (m.Groups[1].Value == "@") l.delay = v; else l.pitch = v;
            }
            return l;
        }).ToArray()
    };

    static readonly Recipe[] Recipes =
    {
        Rx("sfx_jump", 0.25f, "R:cloth1^1.35", "I:impactSoft_medium_000*0.35^1.4"),
        Rx("sfx_doublejump", 0.3f, "R:cloth3^1.6", "S:forceField_000*0.25^1.6"),
        Rx("sfx_land_a", 0.2f, "I:impactSoft_medium_001"), Rx("sfx_land_b", 0.2f, "I:impactSoft_medium_002"),
        Rx("sfx_roll", 0.35f, "R:cloth2^1.1", "R:clothBelt*0.6@0.05"),
        Rx("sfx_hurt", 0.4f, "I:impactPunch_medium_000^0.85", "I:impactSoft_heavy_000*0.7"),
        Rx("sfx_death", 1.8f, "I:impactPunch_heavy_000", "S:lowFrequency_explosion_001*0.6@0.1^0.8"),
        Rx("sfx_swim_a", 0.3f, "S:slime_000^1.35"), Rx("sfx_swim_b", 0.3f, "S:slime_001^1.45"),
        Rx("sfx_splash", 0.55f, "S:slime_000^0.8", "I:footstep_snow_000*0.8"),
        Rx("sfx_teleport", 0.9f, "S:forceField_001"),
        Rx("sfx_drink", 0.9f, "U:drop_002^0.8", "U:drop_003@0.2^0.75", "U:drop_001@0.4^0.7"),
        Rx("sfx_slash1_a", 0.22f, "R:knifeSlice"), Rx("sfx_slash1_b", 0.22f, "R:knifeSlice^1.12"),
        Rx("sfx_slash2_a", 0.22f, "R:knifeSlice2"), Rx("sfx_slash2_b", 0.22f, "R:knifeSlice2^1.1"),
        Rx("sfx_slash3", 0.3f, "R:drawKnife2^1.1", "R:knifeSlice*0.9@0.02^0.82"),
        Rx("sfx_hit_a", 0.25f, "I:impactPunch_medium_001", "I:impactMetal_light_000*0.35"),
        Rx("sfx_hit_b", 0.25f, "I:impactPunch_medium_002", "I:impactMetal_light_001*0.35"),
        Rx("sfx_enemy_die", 0.5f, "I:impactSoft_heavy_001", "S:slime_001*0.7"),
        Rx("sfx_throw", 0.2f, "R:cloth4^1.6"),
        Rx("sfx_bomb_a", 1.1f, "S:explosionCrunch_000", "S:lowFrequency_explosion_000*0.8"),
        Rx("sfx_bomb_b", 1.1f, "S:explosionCrunch_002", "S:lowFrequency_explosion_000*0.8^1.1"),
        Rx("sfx_water_burst", 0.6f, "S:explosionCrunch_001*0.45^1.4", "S:slime_000^0.7"),
        Rx("sfx_goblin_tell", 0.3f, "U:question_001^0.7"),
        Rx("sfx_coin", 0.35f, "U:glass_001^1.3", "R:handleCoins2*0.5"),
        Rx("sfx_potion_pick", 0.5f, "U:glass_004", "U:confirmation_001*0.5@0.05"),
        Rx("sfx_vase", 0.45f, "I:impactGlass_medium_000", "I:impactGlass_light_001*0.6@0.04"),
        Rx("sfx_chest", 1.0f, "R:metalLatch", "R:doorOpen_1*0.6@0.1", "R:handleCoins*0.9@0.3"),
        Rx("sfx_key", 0.7f, "R:metalClick", "U:confirmation_002*0.9@0.03"),
        Rx("sfx_wall_break", 0.7f, "I:impactMining_000", "I:impactPlate_heavy_000*0.8", "I:impactMining_002*0.7@0.12"),
        Rx("sfx_checkpoint", 2.5f, "I:impactBell_heavy_000", "I:impactBell_heavy_002*0.5@0.25^1.26"),
        Rx("sfx_door", 1.6f, "R:doorOpen_2", "R:creak1*0.8@0.2"),
        Rx("sfx_lever", 0.35f, "R:metalLatch^0.9"),
        Rx("sfx_stone_rise", 1.6f, "S:spaceEngineLow_000", "I:impactMining_001*0.5"),
        Rx("sfx_gate", 0.8f, "R:doorClose_4", "I:impactMetal_heavy_000*0.7@0.05"),
        Rx("sfx_crumble", 0.5f, "I:impactMining_003", "I:impactPlank_medium_000*0.7"),
        Rx("sfx_crumble_shake", 0.35f, "I:footstep_concrete_000", "I:footstep_concrete_001@0.09", "I:footstep_concrete_002@0.18"),
        Rx("sfx_spikes", 0.25f, "R:drawKnife3^1.3"),
        Rx("sfx_mace", 0.45f, "R:cloth1^0.7", "I:impactMetal_light_002*0.2@0.05"),
        Rx("sfx_crusher", 0.7f, "I:impactPlate_heavy_001", "S:lowFrequency_explosion_001*0.8"),
        Rx("sfx_crusher_warn", 0.5f, "R:creak2"),
        Rx("sfx_cannon", 0.4f, "S:explosionCrunch_003^1.25"),
        Rx("sfx_stalactite_crack", 0.45f, "I:impactMining_004^1.2"),
        Rx("sfx_stalactite_break", 0.6f, "I:impactGlass_heavy_001^0.8", "I:impactMining_000*0.7"),
        Rx("sfx_geyser", 1.9f, "S:thrusterFire_000"),
        Rx("sfx_geyser_warn", 0.7f, "S:thrusterFire_001*0.7^1.25"),
        Rx("sfx_bosstell", 0.5f, "S:forceField_002^0.7"),
        Rx("sfx_boss_roar", 1.6f, "S:spaceEngineLarge_000^0.65", "S:slime_001@0.05^0.4"),
        Rx("sfx_boss_land", 0.8f, "S:lowFrequency_explosion_000", "I:impactPlate_heavy_002*0.8"),
        Rx("sfx_boss_shot", 0.35f, "S:laserLarge_002^0.8"),
        Rx("sfx_boss_die", 2.3f, "S:explosionCrunch_004", "S:lowFrequency_explosion_001*0.9@0.4", "S:explosionCrunch_002*0.8@0.9^0.8"),
        Rx("sfx_ui_select", 0.15f, "U:select_001"),
        Rx("sfx_ui_move", 0.08f, "U:tick_002"),
        Rx("sfx_ui_error", 0.3f, "U:error_004"),
        Rx("sfx_pause", 0.3f, "U:toggle_002"),
        Rx("sfx_notice", 0.3f, "U:pluck_001"),
        Rx("sfx_shop_open", 0.9f, "R:bookOpen", "R:handleSmallLeather*0.8@0.15", "U:open_001*0.6@0.3"),
        Rx("sfx_shop_buy", 0.55f, "R:handleCoins", "U:confirmation_001*0.5@0.1"),
        Rx("jingle_sigil", 4f, "J:jingles_STEEL07"),
        Rx("jingle_key", 3f, "J:jingles_PIZZI07"),
        Rx("jingle_victory", 5f, "J:jingles_NES00"),
        Rx("bgm_forest", 0f, "M:bgm_forest"), Rx("bgm_cave", 0f, "M:bgm_cave"), Rx("bgm_rest", 0f, "M:bgm_rest"),
        Rx("bgm_boss", 0f, "M:bgm_boss"), Rx("bgm_menu", 0f, "M:bgm_menu"), Rx("bgm_shop", 0f, "M:bgm_shop"),
    };

    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 ? a[i + 1] : null;
    }

    public static void Run()
    {
        string src = Arg("-src"), backup = Arg("-backup");
        Directory.CreateDirectory(backup);
        var targets = Directory.GetFiles("Assets/Audio", "*.wav", SearchOption.AllDirectories)
            .Select(p => p.Replace('\\', '/')).Where(p => !p.Contains("/AmThanhTaiVe/")).ToDictionary(p => Path.GetFileNameWithoutExtension(p), p => p);
        Directory.CreateDirectory(TempDir);
        int done = 0;
        var errors = new List<string>();
        try
        {
            foreach (var r in Recipes)
            {
                try
                {
                    if (!targets.TryGetValue(r.target, out var dst)) { errors.Add(r.target + ": không thấy file đích"); continue; }
                    bool music = r.target.StartsWith("bgm_");
                    int ch = music ? 2 : 1;
                    var keep = Path.Combine(backup, r.target + ".wav");
                    if (!File.Exists(keep)) File.Copy(dst, keep);
                    float targetRms = Rms(ReadWav(keep));

                    var parts = r.layers.Select(l => (l, data: Load(src, l.file, ch, l.pitch))).ToList();
                    int len = parts.Max(p => p.data.Length / ch + (int)(p.l.delay * Rate));
                    var mix = new float[len * ch];
                    foreach (var (l, data) in parts)
                    {
                        int off = (int)(l.delay * Rate) * ch;
                        for (int i = 0; i < data.Length && i + off < mix.Length; i++) mix[i + off] += data[i] * l.gain;
                    }
                    if (r.max > 0f && mix.Length > (int)(r.max * Rate) * ch) Array.Resize(ref mix, (int)(r.max * Rate) * ch);
                    if (music) LoopEdges(mix, ch);
                    else Fade(mix, ch, 0.002f, Mathf.Min(0.06f, mix.Length / (float)ch / Rate * 0.25f));

                    Normalize(mix, targetRms);
                    WriteWav(dst, mix, ch);
                    done++;
                    Debug.Log("[AudioR] " + r.target + " ← " + string.Join(" + ", r.layers.Select(l => l.file)) + "  " + (mix.Length / (float)ch / Rate).ToString("0.00") + "s");
                }
                catch (Exception e) { errors.Add(r.target + ": " + e.Message); }
            }
        }
        finally
        {
            AssetDatabase.DeleteAsset(TempDir);
            AssetDatabase.Refresh();
        }
        WriteCredits();
        foreach (var e in errors) Debug.LogError("[AudioR] LỖI " + e);
        Debug.Log("[AudioR] Đã thay " + done + "/" + Recipes.Length + " file âm, lỗi " + errors.Count);
        EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
    }

    static float[] Load(string src, string id, int outCh, float pitch)
    {
        var sp = id.Split(':');
        var dir = Path.Combine(src, Packs[sp[0]]);
        var file = Directory.GetFiles(dir, sp[1] + ".*", SearchOption.AllDirectories)
            .FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == sp[1] && new[] { ".ogg", ".mp3", ".wav" }.Contains(Path.GetExtension(f).ToLower()));
        if (file == null) throw new FileNotFoundException("thiếu nguồn " + id);
        string asset = TempDir + "/" + sp[0] + "_" + sp[1] + Path.GetExtension(file);
        if (!File.Exists(asset)) File.Copy(file, asset);
        AssetDatabase.ImportAsset(asset, ImportAssetOptions.ForceSynchronousImport);
        var imp = (AudioImporter)AssetImporter.GetAtPath(asset);
        var s = imp.defaultSampleSettings;
        if (s.loadType != AudioClipLoadType.DecompressOnLoad) { s.loadType = AudioClipLoadType.DecompressOnLoad; imp.defaultSampleSettings = s; imp.SaveAndReimport(); }
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(asset);
        clip.LoadAudioData();
        var raw = new float[clip.samples * clip.channels];
        if (!clip.GetData(raw, 0)) throw new Exception("không đọc được dữ liệu " + id);

        int inCh = clip.channels, frames = clip.samples;
        var conv = new float[frames * outCh];
        for (int f = 0; f < frames; f++)
        {
            if (outCh == 1)
            {
                float sum = 0f;
                for (int c = 0; c < inCh; c++) sum += raw[f * inCh + c];
                conv[f] = sum / inCh;
            }
            else for (int c = 0; c < outCh; c++) conv[f * outCh + c] = raw[f * inCh + Mathf.Min(c, inCh - 1)];
        }
        int a = 0, b = frames - 1;
        Func<int, bool> quiet = f => { for (int c = 0; c < outCh; c++) if (Mathf.Abs(conv[f * outCh + c]) > 0.002f) return false; return true; };
        while (a < b && quiet(a)) a++;
        while (b > a && quiet(b)) b--;
        double step = clip.frequency / (double)Rate * pitch;
        int outFrames = Mathf.Max(1, (int)((b - a + 1) / step));
        var res = new float[outFrames * outCh];
        for (int f = 0; f < outFrames; f++)
        {
            double pos = a + f * step;
            int i0 = Math.Min((int)pos, frames - 1), i1 = Math.Min(i0 + 1, frames - 1);
            float t = (float)(pos - i0);
            for (int c = 0; c < outCh; c++) res[f * outCh + c] = Mathf.Lerp(conv[i0 * outCh + c], conv[i1 * outCh + c], t);
        }
        return res;
    }

    static void Fade(float[] d, int ch, float fadeIn, float fadeOut)
    {
        int frames = d.Length / ch, fi = (int)(fadeIn * Rate), fo = (int)(fadeOut * Rate);
        for (int f = 0; f < frames; f++)
        {
            float g = 1f;
            if (f < fi) g = f / (float)fi;
            if (f > frames - fo) g *= Mathf.Max(0f, (frames - f) / (float)fo);
            if (g < 1f) for (int c = 0; c < ch; c++) d[f * ch + c] *= g;
        }
    }

    static void LoopEdges(float[] d, int ch) => Fade(d, ch, 0.012f, 0.012f);

    static float Rms(float[] d)
    {
        double sum = 0; int n = 0;
        foreach (var v in d) if (Mathf.Abs(v) > 0.003f) { sum += v * v; n++; }
        return n == 0 ? 0.1f : (float)Math.Sqrt(sum / n);
    }

    static void Normalize(float[] d, float targetRms)
    {
        float rms = Rms(d), peak = d.Max(v => Mathf.Abs(v));
        if (peak <= 0f) return;
        float g = Mathf.Min(Mathf.Clamp(targetRms, 0.04f, 0.35f) / Mathf.Max(rms, 0.001f), 0.95f / peak);
        for (int i = 0; i < d.Length; i++) d[i] *= g;
    }

    static float[] ReadWav(string path)
    {
        var b = File.ReadAllBytes(path);
        int p = 12;
        while (p + 8 <= b.Length)
        {
            string id = System.Text.Encoding.ASCII.GetString(b, p, 4);
            int size = BitConverter.ToInt32(b, p + 4);
            if (id == "data")
            {
                size = Math.Min(size, b.Length - p - 8);
                var r = new float[size / 2];
                for (int i = 0; i < r.Length; i++) r[i] = BitConverter.ToInt16(b, p + 8 + i * 2) / 32768f;
                return r;
            }
            p += 8 + size + (size & 1);
        }
        return new float[0];
    }

    static void WriteWav(string path, float[] d, int ch)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + d.Length * 2); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(Rate);
            w.Write(Rate * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(d.Length * 2);
            foreach (var v in d) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }
    }

    static void WriteCredits()
    {
        var lines = new List<string>
        {
            "NGUỒN ÂM THANH",
            "",
            "Hiệu ứng và nhạc ngắn: Kenney (www.kenney.nl), giấy phép CC0 1.0 (theo file License.txt trong từng gói):",
            "  RPG Audio, Impact Sounds, Interface Sounds, Sci-fi Sounds, Music Jingles.",
            "",
            "Nhạc nền: tải từ OpenGameArt.org. CẦN XÁC NHẬN tên bản, tác giả và giấy phép trên đúng trang đã tải trước khi phát hành:",
            "  bgm_forest, bgm_cave, bgm_rest, bgm_boss, bgm_menu, bgm_shop (file \"Buy Something!\").",
            "",
            "Bảng ghép (âm trong game ← nguồn):",
        };
        lines.AddRange(Recipes.Select(r => "  " + r.target + " ← " + string.Join(" + ", r.layers.Select(l => Packs[l.file.Split(':')[0]] + "/" + l.file.Split(':')[1]))));
        lines.Add("");
        lines.Add("Hiệu ứng đã được biên tập lại từ file gốc: cắt khoảng lặng, ghép lớp, đổi cao độ, cân âm lượng.");
        File.WriteAllLines(CreditsPath, lines);
        AssetDatabase.ImportAsset(CreditsPath);
    }
}
