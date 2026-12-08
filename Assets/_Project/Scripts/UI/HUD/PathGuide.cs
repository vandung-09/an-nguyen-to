using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class PathGuide : MonoBehaviour
{
    public class Goal
    {
        public Vector2 position;
        public string label;
    }

    public class Route
    {
        public Goal goal;
        public List<Vector2> points = new List<Vector2>();
        public bool blocked;
    }

    const string PrefKey = "guide_off";
    const int Buckets = 8;
    const int HintCount = 2;
    const int Down = 0, Up = 1, Portal = 2;

    class Hint
    {
        public Component source;
        public string text;
        public Vector2 point;
        public float distance;
    }

    Tilemap terrain;
    int ground;
    RectInt area;
    Route route;
    float nextSearch;
    float alpha;
    bool hidden;
    CanvasGroup group;
    CanvasGroup signs;
    TMP_Text label;
    AreaTitle title;
    RectTransform sign;
    RectTransform signArrow;
    TMP_Text signLabel;
    bool anchored;
    Vector2 anchor;
    Vector2 anchorDir;
    int anchorKind;
    string anchorText;
    Vector2 chain;
    int chainKind = -1;
    string signGoal;
    readonly RectTransform[] hints = new RectTransform[HintCount];
    readonly TMP_Text[] hintLabels = new TMP_Text[HintCount];
    readonly List<Hint> found = new List<Hint>();
    static Sprite chevron;

    public string SignText { get; private set; }
    public Vector2 SignAt { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Spawn(SceneManager.GetActiveScene());
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Spawn(s);

    static void Spawn(Scene s)
    {
        if (!s.name.StartsWith("Level")) return;
        if (FindFirstObjectByType<PathGuide>() != null) return;
        new GameObject("PathGuide").AddComponent<PathGuide>();
    }

    public Route Current => route;

    public struct Cave
    {
        public int left, right, floor;
        public Vector2 Sign => new Vector2((left + right + 1) * 0.5f, floor + 2.6f);
    }

    const string CaveText = "Có hang phía trước, hãy khám phá";
    const float CaveShow = 4f, CaveHide = 5f;
    const int CaveDepth = 5;

    readonly List<Cave> caves = new List<Cave>();
    int cave = -1;

    public List<Cave> Caves => caves;

    void FindCaves()
    {
        caves.Clear();
        if (terrain == null) return;
        for (int y = area.yMin; y < area.yMax; y++)
            for (int x = area.xMin; x < area.xMax; x++)
            {
                if (!IsFloor(x, y) || Solid(x + 1, y)) continue;
                int end = x + 1;
                while (end - x <= 9 && !Solid(end, y)) end++;
                int width = end - x - 1;
                if (width < 2 || width > 8 || !IsFloor(end, y)) continue;
                var found = new Cave { left = x + 1, right = end - 1, floor = y };
                if (LeadsDown(found)) caves.Add(found);
            }
    }

    bool Solid(int x, int y) => terrain.HasTile(new Vector3Int(x, y, 0));

    bool IsFloor(int x, int y) => Solid(x, y) && !Solid(x, y + 1);

    bool LeadsDown(Cave c)
    {
        int deep = 0, best = 0;
        for (int x = c.left; x <= c.right; x++)
        {
            int d = 1;
            while (d <= CaveDepth && !Solid(x, c.floor - d)) d++;
            deep = d > CaveDepth ? deep + 1 : 0;
            best = Mathf.Max(best, deep);
        }
        if (best < 2) return false;
        var middle = new Vector2((c.left + c.right + 1) * 0.5f, c.floor - CaveDepth + 0.5f);
        if (CameraZone.Find(middle) == null) return false;

        int bottom = c.floor - CaveDepth;
        while (bottom > area.yMin && !Solid(Mathf.FloorToInt(middle.x), bottom)) bottom--;
        if (!Solid(Mathf.FloorToInt(middle.x), bottom)) return false;

        var size = new Vector2(c.right - c.left + 0.6f, c.floor - bottom);
        var center = new Vector2(middle.x, (c.floor + bottom + 1) * 0.5f);
        foreach (var hit in Physics2D.OverlapBoxAll(center, size, 0f))
            if (hit.GetComponentInParent<KillZone>() != null || hit.GetComponentInParent<LavaZone>() != null
                || hit.GetComponentInParent<Hazard>() != null) return false;
        return true;
    }

    bool Covered(Cave c)
    {
        var center = new Vector2((c.left + c.right + 1) * 0.5f, c.floor + 0.5f);
        var size = new Vector2(c.right - c.left + 0.4f, 0.6f);
        foreach (var hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (hit.isTrigger || hit.GetComponentInParent<Tilemap>() != null) continue;
            if (hit.GetComponentInParent<Breakable>() != null) return true;
            if (((1 << hit.gameObject.layer) & ground) != 0 && hit.GetComponent<PlatformEffector2D>() == null) return true;
        }
        return false;
    }

    static float Gap(Cave c, float x) => x < c.left ? c.left - x : x > c.right + 1 ? x - (c.right + 1) : 0f;

    bool NearCave(Cave c, Vector2 player, float range) =>
        Gap(c, player.x) <= range && player.y > c.floor + 0.5f && player.y < c.floor + 4.5f;

    void ChooseCave(Vector2 player)
    {
        if (cave >= 0 && (!NearCave(caves[cave], player, CaveHide) || Covered(caves[cave]))) cave = -1;
        if (cave >= 0) return;
        float best = float.MaxValue;
        for (int i = 0; i < caves.Count; i++)
        {
            float gap = Gap(caves[i], player.x);
            if (gap >= best || !NearCave(caves[i], player, CaveShow) || Covered(caves[i])) continue;
            best = gap;
            cave = i;
        }
    }

    void Start()
    {
        hidden = PlayerPrefs.GetInt(PrefKey, 0) == 1;
        Prepare();
        FindCaves();
        BuildUi();
    }

    void Prepare()
    {
        ground = LayerMask.GetMask("Ground");
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            if (tm.name == "Terrain") terrain = tm;
        bool any = false;
        var all = new Bounds();
        foreach (var z in CameraZone.All)
        {
            if (!any) { all = z.Bounds; any = true; }
            else all.Encapsulate(z.Bounds);
        }
        area = new RectInt(Mathf.FloorToInt(all.min.x), Mathf.FloorToInt(all.min.y),
            Mathf.CeilToInt(all.size.x) + 1, Mathf.CeilToInt(all.size.y) + 1);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H))
        {
            hidden = !hidden;
            PlayerPrefs.SetInt(PrefKey, hidden ? 1 : 0);
            GameManager.Announce(hidden ? "Đã ẩn chỉ đường (H để bật)" : "Đã bật chỉ đường");
        }

        var player = PlayerController.Instance;
        bool show = !hidden && player != null && GameManager.Instance != null && !GameManager.Instance.Paused
            && !player.Locked && !ShopUI.IsOpen && !MapScreen.IsOpen && !BossFighting() && !BossBarShown();

        bool settled = player != null && (player.Grounded || player.InWater || Time.unscaledTime >= nextSearch + 1.5f);
        if (show && Time.unscaledTime >= nextSearch && (route == null || settled))
        {
            nextSearch = Time.unscaledTime + 0.5f;
            if (terrain == null || area.width <= 1) { Prepare(); FindCaves(); }
            route = Search(player.transform.position);
            if (route != null && label != null)
                label.text = "Mục tiêu: " + route.goal.label + (route.blocked ? "  (đường đang chặn: tìm cần gạt / công tắc)" : "") + "   <size=70%><color=#ffffff99>H: ẩn</color></size>";
            ChooseSign(player.transform.position);
            CollectHints(player.transform.position);
        }

        alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        if (group != null) group.alpha = alpha * (1f - Mathf.Clamp01(TitleAlpha() * 4f));
        if (signs != null) signs.alpha = alpha;
        if (show)
        {
            ChooseCave(player.transform.position);
            PlaceSign(player.transform.position);
            PlaceHints();
        }
    }

    BossBar bossBar;

    float TitleAlpha()
    {
        if (title == null) title = FindFirstObjectByType<AreaTitle>();
        if (title == null) return 0f;
        float a = title.room != null ? title.room.alpha : 0f;
        return title.card != null ? Mathf.Max(a, title.card.alpha) : a;
    }

    bool BossBarShown()
    {
        if (bossBar == null) bossBar = FindFirstObjectByType<BossBar>();
        return bossBar != null && bossBar.Shown;
    }

    static bool BossFighting()
    {
        foreach (var b in FindObjectsByType<BossController>(FindObjectsSortMode.None))
            if (b.Active && !b.Dead) return true;
        return false;
    }

    void PlaceSign(Vector2 player)
    {
        var cam = Camera.main;
        if (cam == null) { HideSign(); return; }
        if (anchored && (Mathf.Abs(anchor.x - player.x) > 10f || Mathf.Abs(anchor.y - player.y) > 7f)) anchored = false;

        if (!anchored && cave < 0)
        {
            HideSign();
            return;
        }

        var at = cave >= 0 ? caves[cave].Sign : anchor;
        var dir = cave >= 0 ? Vector2.down : anchorDir;
        var text = cave >= 0 ? CaveText : anchorText;
        var view = (Vector2)cam.WorldToViewportPoint(at);
        if (view.x < 0.03f || view.x > 0.97f || view.y < 0.08f || view.y > 0.82f) { HideSign(); return; }

        sign.gameObject.SetActive(true);
        sign.anchorMin = sign.anchorMax = view;
        sign.anchoredPosition = Vector2.zero;
        SignText = text;
        SignAt = at;
        signLabel.text = text;
        signArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        signArrow.anchoredPosition = dir * (Mathf.PingPong(Time.unscaledTime * 28f, 14f) - 7f);
    }

    void HideSign()
    {
        sign.gameObject.SetActive(false);
        SignText = null;
    }

    void ChooseSign(Vector2 player)
    {
        if (route == null || route.points.Count < 2) return;
        if (route.goal.label != signGoal) { signGoal = route.goal.label; anchored = false; chainKind = -1; }
        if (!FindTurn(0, player, out var at, out float baseY, out int kind) || kind == Down)
        {
            if (Mathf.Abs(player.x - chain.x) > 8f) chainKind = -1;
            return;
        }

        Vector2 target = kind == Up ? new Vector2(at.x, baseY + 1.8f)
            : at + Vector2.up * 1.6f;
        bool near = Mathf.Abs(target.x - player.x) <= 7f && Mathf.Abs(target.y - player.y) <= 5f;
        if (kind == chainKind && Mathf.Abs(target.x - chain.x) < 3.5f && Mathf.Abs(target.y - chain.y) < 9f)
        {
            if (near && kind == anchorKind && (target - anchor).sqrMagnitude < 4f) anchored = true;
            chain = target;
            return;
        }
        if (!near) return;

        chainKind = kind;
        chain = target;

        anchored = true;
        anchor = target;
        anchorKind = kind;
        anchorDir = kind == Up ? Vector2.up : Vector2.down;
        anchorText = kind == Up ? UpText(new Vector2(at.x, baseY)) : "Vào cổng dịch chuyển";
    }

    bool FindTurn(int start, Vector2 player, out Vector2 at, out float baseY, out int kind)
    {
        var pts = route.points;
        baseY = pts[start].y;
        at = pts[start];
        kind = Down;
        for (int i = start + 1; i < pts.Count; i++)
        {
            if (Vector2.Distance(pts[i], pts[i - 1]) > 3f) { at = pts[i - 1]; kind = Portal; return true; }
            float dy = pts[i].y - baseY;
            if (Mathf.Abs(dy) < 0.5f)
            {
                if (Mathf.Abs(pts[i].x - player.x) > 13f) break;
                continue;
            }
            float sign = Mathf.Sign(dy);
            float extreme = 0f;
            int back = -1;
            for (int j = i; j < pts.Count && j < i + 40; j++)
            {
                float rise = (pts[j].y - baseY) * sign;
                if (rise < 0.5f && Mathf.Abs(pts[j].x - pts[i].x) <= 14f) { back = j; break; }
                extreme = Mathf.Max(extreme, rise);
            }
            if (back >= 0) { i = back; continue; }
            if (extreme >= 5f)
            {
                at = pts[i];
                kind = sign < 0f ? Down : Up;
                return true;
            }
            baseY = pts[i].y;
        }
        return false;
    }

    string UpText(Vector2 at)
    {
        foreach (var pad in FindObjectsByType<BouncePad>(FindObjectsSortMode.None))
            if (Mathf.Abs(pad.transform.position.x - at.x) < 3f && Mathf.Abs(pad.transform.position.y - at.y) < 3f) return "Giẫm hoa để bật lên";
        foreach (var wind in FindObjectsByType<global::WindZone>(FindObjectsSortMode.None))
        {
            var c = wind.GetComponent<Collider2D>();
            if (c == null) continue;
            var b = c.bounds;
            if (at.x > b.min.x - 2f && at.x < b.max.x + 2f && at.y + 2f > b.min.y && at.y < b.max.y) return "Theo luồng gió lên";
        }
        return "Đi lên";
    }

    void CollectHints(Vector2 player)
    {
        found.Clear();
        var data = GameManager.Instance.Data;
        foreach (var b in FindObjectsByType<Breakable>(FindObjectsSortMode.None))
        {
            string text = b.anySource ? "Vách nứt: chém (J) để phá"
                : b.requiresFire ? (data.sigils[3] ? "Chém (J) để đốt cháy" : "Cần Ấn Lửa mới phá được")
                : data.sigils[1] ? "Chém (J) để phá" : "Cần Ấn Đất mới phá được";
            Consider(b, text, player, 0f);
        }
        foreach (var l in FindObjectsByType<Lever>(FindObjectsSortMode.None))
            if (!l.On) Consider(l, "Cần gạt: bấm E", player, 1.8f);
        foreach (var c in FindObjectsByType<CrystalSwitch>(FindObjectsSortMode.None))
            if (!c.Lit) Consider(c, "Pha lê: ném bom (K) vào", player, 0f);
        foreach (var g in FindObjectsByType<CrystalGate>(FindObjectsSortMode.None))
            if (!g.Opened) Consider(g, "Cổng khóa: thắp đủ pha lê", player, 0f);
        foreach (var p in FindObjectsByType<PushBlock>(FindObjectsSortMode.None))
            if (!p.Broken) Consider(p, "Khối đá: đẩy được", player, 0f);
        foreach (var w in FindObjectsByType<WaterBud>(FindObjectsSortMode.None))
            if (!w.Open) Consider(w, data.sigils[0] ? "Đài mầm: ném bom (K)" : "Đài mầm: cần Ấn Nước", player, 0f);
        foreach (var pad in FindObjectsByType<BouncePad>(FindObjectsSortMode.None))
            Consider(pad, "Nhảy lên hoa để bật cao", player, 0f);
        found.Sort((x, y) => x.distance.CompareTo(y.distance));
    }

    void Consider(Component source, string text, Vector2 player, float tooClose)
    {
        var col = source.GetComponentInChildren<Collider2D>();
        var bounds = col != null ? col.bounds : new Bounds(source.transform.position, Vector3.one);
        var body = player + Vector2.up * 0.5f;
        var near = (Vector2)bounds.ClosestPoint(new Vector3(body.x, body.y, bounds.center.z));
        if (Mathf.Abs(near.x - body.x) > 5f || Mathf.Abs(near.y - body.y) > 3.5f) return;
        float distance = Vector2.Distance(near, body);
        if (distance < tooClose) return;
        var hint = new Hint { source = source, text = text, point = new Vector2(bounds.center.x, bounds.max.y + 0.45f), distance = distance };
        for (int i = 0; i < found.Count; i++)
            if (found[i].text == text)
            {
                if (distance < found[i].distance) { hint.point.y = Mathf.Max(hint.point.y, found[i].point.y); found[i] = hint; }
                else if (Mathf.Abs(found[i].point.x - hint.point.x) < 0.6f) found[i].point.y = Mathf.Max(found[i].point.y, hint.point.y);
                return;
            }
        found.Add(hint);
    }

    void PlaceHints()
    {
        var cam = Camera.main;
        for (int i = 0; i < HintCount; i++)
        {
            bool on = cam != null && i < found.Count && found[i].source != null;
            Vector2 view = Vector2.zero;
            if (on)
            {
                view = cam.WorldToViewportPoint(found[i].point);
                on = view.x > 0.02f && view.x < 0.98f && view.y > 0.05f && view.y < 0.85f;
            }
            hints[i].gameObject.SetActive(on);
            if (!on) continue;
            view.x = Mathf.Clamp(view.x, 0.1f, 0.9f);
            hints[i].anchorMin = hints[i].anchorMax = view;
            hints[i].anchoredPosition = Vector2.zero;
            hintLabels[i].text = found[i].text;
        }
    }


    public static List<Goal> Goals()
    {
        var list = new List<Goal>();
        var data = GameManager.Instance.Data;
        int level = LevelInfo.Current != null ? LevelInfo.Current.levelIndex : 0;
        BossArena arena = null;
        foreach (var a in FindObjectsByType<BossArena>(FindObjectsSortMode.None)) arena = a;

        if (level < 4)
        {
            var pickups = FindObjectsByType<Pickup>(FindObjectsSortMode.None);
            if (!data.keys[level] && !data.doorsOpened[level])
                foreach (var p in pickups)
                    if (p.kind == PickupKind.Key && p.index == level) list.Add(new Goal { position = p.transform.position, label = "tìm Chìa khóa" });
            if (!data.bosses[level])
            {
                if (arena != null && arena.boss != null) list.Add(new Goal { position = arena.boss.transform.position, label = "đánh bại " + arena.boss.displayName });
            }
            else if (!data.sigils[level])
                foreach (var p in pickups)
                    if (p.kind == PickupKind.Sigil && p.index == level) list.Add(new Goal { position = p.transform.position, label = "nhặt Ấn " + Elements.Names[level] });
            if (list.Count == 0)
                foreach (var d in FindObjectsByType<ExitDoor>(FindObjectsSortMode.None))
                    list.Add(new Goal { position = d.transform.position, label = "tới cửa sang màn kế (E)" });
            return list;
        }

        foreach (var altar in FindObjectsByType<Altar>(FindObjectsSortMode.None))
            if (!data.altarsPlaced[altar.element])
                list.Add(new Goal { position = altar.transform.position, label = "đặt Ấn " + Elements.Names[altar.element] + " lên bệ" });
        if (list.Count > 0) return list;
        if (!data.finalBossDefeated && arena != null && arena.boss != null)
            list.Add(new Goal { position = arena.boss.transform.position, label = "đối đầu " + arena.boss.displayName });
        return list;
    }

    public Route Search(Vector2 playerPosition)
    {
        if (GameManager.Instance == null) return null;
        var goals = Goals();
        if (goals.Count == 0) return null;
        var strict = Flood(playerPosition, goals, true);
        if (strict != null) return strict;
        var loose = Flood(playerPosition, goals, false);
        if (loose != null) { loose.blocked = true; return loose; }
        Goal nearest = goals[0];
        foreach (var g in goals)
            if ((g.position - playerPosition).sqrMagnitude < (nearest.position - playerPosition).sqrMagnitude) nearest = g;
        var fallback = new Route { goal = nearest };
        var from = playerPosition + Vector2.up * 0.5f;
        var dir = (nearest.position - from).normalized;
        for (int i = 0; i <= 14; i++) fallback.points.Add(from + dir * i);
        return fallback;
    }

    Route Flood(Vector2 start, List<Goal> goals, bool useObjects)
    {
        int w = area.width, h = area.height;
        if (w <= 1 || h <= 1) return null;
        var cost = new int[w * h];
        var parent = new int[w * h];
        var state = new byte[w * h];
        for (int i = 0; i < cost.Length; i++) { cost[i] = int.MaxValue; parent[i] = -1; }

        var links = new Dictionary<int, int>();
        foreach (var t in FindObjectsByType<Teleport>(FindObjectsSortMode.None))
        {
            if (t.target == null) continue;
            int a = Index((Vector2)t.transform.position + Vector2.up * 0.5f);
            int b = Index((Vector2)t.target.position + Vector2.up * 0.5f);
            if (a >= 0 && b >= 0) links[a] = b;
        }

        bool InZone(int x, int y)
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            return CameraZone.Find(p) != null;
        }

        bool Open(int i)
        {
            if (state[i] != 0) return state[i] == 1;
            int x = area.xMin + i % w, y = area.yMin + i / w;
            bool free = InZone(x, y) && (terrain == null || !terrain.HasTile(new Vector3Int(x, y, 0)));
            if (free && useObjects)
                foreach (var c in Physics2D.OverlapPointAll(new Vector2(x + 0.5f, y + 0.5f), ground))
                    if (!c.isTrigger && c.GetComponent<PlatformEffector2D>() == null && c.GetComponentInParent<Tilemap>() == null) { free = false; break; }
            state[i] = (byte)(free ? 1 : 2);
            return free;
        }

        int Weight(int i)
        {
            int x = area.xMin + i % w, y = area.yMin + i / w;
            if (terrain == null) return 1;
            for (int d = 1; d <= 3; d++)
                if (terrain.HasTile(new Vector3Int(x, y - d, 0))) return d == 1 ? 1 : 2;
            return 4;
        }

        int source = Index(start + Vector2.up * 0.5f);
        if (source < 0) return null;
        var queues = new Queue<int>[Buckets];
        for (int i = 0; i < Buckets; i++) queues[i] = new Queue<int>();
        cost[source] = 0;
        queues[0].Enqueue(source);
        int pending = 1;
        var neighbours = new int[5];

        for (int level = 0; pending > 0; level++)
        {
            var q = queues[level % Buckets];
            while (q.Count > 0)
            {
                int at = q.Dequeue();
                pending--;
                if (cost[at] != level) continue;
                int x = at % w, y = at / w;
                var here = new Vector2(area.xMin + x + 0.5f, area.yMin + y + 0.5f);
                foreach (var g in goals)
                    if ((g.position + Vector2.up * 0.5f - here).sqrMagnitude <= 2.6f) return Build(g, parent, at);

                neighbours[0] = x > 0 ? at - 1 : -1;
                neighbours[1] = x < w - 1 ? at + 1 : -1;
                neighbours[2] = y > 0 ? at - w : -1;
                neighbours[3] = y < h - 1 ? at + w : -1;
                neighbours[4] = links.TryGetValue(at, out var jump) ? jump : -1;
                for (int n = 0; n < 5; n++)
                {
                    int to = neighbours[n];
                    if (to < 0 || !Open(to)) continue;
                    int next = level + (n == 4 ? 1 : Weight(to));
                    if (next >= cost[to]) continue;
                    cost[to] = next;
                    parent[to] = at;
                    queues[next % Buckets].Enqueue(to);
                    pending++;
                }
            }
        }
        return null;
    }

    int Index(Vector2 p)
    {
        int x = Mathf.FloorToInt(p.x) - area.xMin, y = Mathf.FloorToInt(p.y) - area.yMin;
        return x < 0 || y < 0 || x >= area.width || y >= area.height ? -1 : y * area.width + x;
    }

    Route Build(Goal goal, int[] parent, int end)
    {
        var r = new Route { goal = goal };
        for (int i = end; i >= 0; i = parent[i])
            r.points.Add(new Vector2(area.xMin + i % area.width + 0.5f, area.yMin + i / area.width + 0.5f));
        r.points.Reverse();
        return r;
    }

    static Sprite Chevron()
    {
        if (chevron != null) return chevron;
        const int n = 12;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var clear = new Color(0f, 0f, 0f, 0f);
        bool Body(int x, int y)
        {
            int dy = y < 6 ? 5 - y : y - 6;
            int tip = 9 - dy;
            return x <= tip && x >= tip - 2 && dy <= 4;
        }
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var c = clear;
                if (Body(x, y)) c = Color.white;
                else if (Body(x - 1, y) || Body(x + 1, y) || Body(x, y - 1) || Body(x, y + 1)) c = new Color(0.2f, 0.12f, 0.05f, 1f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        chevron = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 24f);
        return chevron;
    }

    void BuildUi()
    {
        TMP_FontAsset font = null;
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.font != null) { font = t.font; break; }

        signs = MakeCanvas("GuideSigns", 4);
        group = MakeCanvas("GuideCanvas", 5);

        var top = MakePlate(group.transform, font, 26f, out label);
        top.anchorMin = top.anchorMax = top.pivot = new Vector2(0.5f, 1f);
        top.anchoredPosition = new Vector2(0f, -22f);

        for (int i = 0; i < HintCount; i++)
        {
            hints[i] = MakePlate(signs.transform, font, 24f, out hintLabels[i]);
            hints[i].pivot = new Vector2(0.5f, 0f);
            hints[i].gameObject.SetActive(false);
        }

        var go = new GameObject("Sign", typeof(RectTransform));
        go.transform.SetParent(signs.transform, false);
        sign = (RectTransform)go.transform;
        sign.sizeDelta = Vector2.zero;

        var holder = new GameObject("ArrowHolder", typeof(RectTransform));
        holder.transform.SetParent(sign, false);
        ((RectTransform)holder.transform).sizeDelta = Vector2.zero;
        var arrow = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
        arrow.transform.SetParent(holder.transform, false);
        signArrow = (RectTransform)arrow.transform;
        signArrow.sizeDelta = new Vector2(72f, 72f);
        var img = arrow.GetComponent<Image>();
        img.sprite = Chevron();
        img.color = new Color(1f, 0.9f, 0.35f);
        img.raycastTarget = false;

        var plate = MakePlate(sign, font, 28f, out signLabel);
        plate.anchorMin = plate.anchorMax = new Vector2(0.5f, 0.5f);
        plate.pivot = new Vector2(0.5f, 0f);
        plate.anchoredPosition = new Vector2(0f, 46f);
        sign.gameObject.SetActive(false);
    }

    CanvasGroup MakeCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var result = go.GetComponent<CanvasGroup>();
        result.alpha = 0f;
        result.blocksRaycasts = false;
        return result;
    }

    static RectTransform MakePlate(Transform parent, TMP_FontAsset font, float size, out TMP_Text text)
    {
        var plate = new GameObject("Plate", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        plate.transform.SetParent(parent, false);
        var img = plate.GetComponent<Image>();
        img.color = new Color(0.04f, 0.03f, 0.07f, 0.82f);
        img.raycastTarget = false;
        var layout = plate.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 7, 7);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var fit = plate.GetComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(plate.transform, false);
        text = textGo.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = new Color(1f, 0.9f, 0.55f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return (RectTransform)plate.transform;
    }
}
