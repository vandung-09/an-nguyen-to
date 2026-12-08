using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapScreen : MonoBehaviour
{
    public AudioClip shopOpenSound;
    public AudioClip uiMoveSound;

    public static MapScreen Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.root.activeSelf;
    public static int ClosedFrame { get; private set; } = -1;

    public GameObject root;
    public RectTransform area;
    public Sprite pixel;
    public TMP_Text roomLabel;
    public TMP_Text stats;
    public Sprite iconCheckpoint, iconShop, iconExit, iconBoss, iconChest, iconChestOpen, iconPlayer;

    static readonly Color Forest = new Color(0.36f, 0.55f, 0.32f);
    static readonly Color Cave = new Color(0.45f, 0.33f, 0.3f);
    static readonly Color Secret = new Color(0.55f, 0.38f, 0.7f);
    static readonly Color Border = new Color(0.08f, 0.06f, 0.07f);
    static readonly Color Edge = new Color(1f, 0.93f, 0.76f, 0.55f);

    readonly List<GameObject> built = new List<GameObject>();
    RectTransform playerDot;
    Bounds world;
    float scale;
    bool fromPause;

    void Awake()
    {
        Instance = this;
        root.SetActive(false);
    }

    public void Open(bool openedFromPause)
    {
        fromPause = openedFromPause;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            if (t.name == "Title") { t.text = "BẢN ĐỒ · " + LevelInfo.Name; break; }
        Build();
        root.SetActive(true);
        Sound.Play(shopOpenSound, 0.5f);
        if (!fromPause)
        {
            Time.timeScale = 0f;
            if (PlayerController.Instance != null) PlayerController.Instance.Locked = true;
        }
    }

    public void Close()
    {
        if (!IsOpen) return;
        root.SetActive(false);
        ClosedFrame = Time.frameCount;
        Sound.Play(uiMoveSound, 0.2f);
        if (fromPause)
        {
            if (PauseMenu.Instance != null) PauseMenu.Instance.OnMapClosed();
            return;
        }
        Time.timeScale = 1f;
        if (PlayerController.Instance != null) PlayerController.Instance.Locked = false;
    }

    void Update()
    {
        if (!IsOpen) return;
        if (fromPause && (Input.GetButtonDown("Cancel") || GameInput.Map)) { Close(); return; }
        if (playerDot != null) playerDot.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f));
    }

    Vector2 ToMap(Vector2 p)
    {
        return new Vector2((p.x - world.center.x) * scale, (p.y - world.center.y) * scale);
    }

    void Build()
    {
        foreach (var g in built) Destroy(g);
        built.Clear();
        var d = GameManager.Instance.Data;
        var zones = CameraZone.All;
        if (zones.Count == 0) return;

        world = zones[0].Bounds;
        foreach (var z in zones) world.Encapsulate(z.Bounds);
        var size = area.rect.size;
        scale = Mathf.Min((size.x - 40f) / world.size.x, (size.y - 40f) / world.size.y);

        var current = CameraFollow.CurrentZone;
        foreach (var z in zones)
        {
            if (!d.visitedRooms.Contains(z.roomId)) continue;
            var b = z.Bounds;
            var c = z.secret ? Secret : z.cave ? Cave : Forest;
            if (z == current) c = Color.Lerp(c, Color.white, 0.35f);
            var sz = new Vector2(b.size.x, b.size.y) * scale;
            Box(ToMap(b.center), sz + Vector2.one * 6f, Border);
            if (z == current) Box(ToMap(b.center), sz + Vector2.one * 2f, Edge);
            Box(ToMap(b.center), sz, c);
            Box(ToMap(b.center) + new Vector2(0f, sz.y * 0.5f - 2f), new Vector2(sz.x, 4f), Color.Lerp(c, Color.white, 0.3f));
            Box(ToMap(b.center) - new Vector2(0f, sz.y * 0.5f - 2f), new Vector2(sz.x, 4f), Color.Lerp(c, Color.black, 0.3f));
        }

        foreach (var m in FindObjectsByType<MapMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var zone = CameraZone.Find(m.transform.position + Vector3.up * 0.5f);
            if (zone == null || !d.visitedRooms.Contains(zone.roomId)) continue;
            bool chest = m.kind == MapMarker.Kind.Chest;
            var icon = m.kind == MapMarker.Kind.Checkpoint ? iconCheckpoint : m.kind == MapMarker.Kind.Shop ? iconShop
                : m.kind == MapMarker.Kind.Exit ? iconExit : m.kind == MapMarker.Kind.Boss ? iconBoss
                : m.Done && iconChestOpen != null ? iconChestOpen : iconChest;
            var img = Icon(icon, ToMap(m.transform.position + Vector3.up * 0.5f), chest ? 46f : 38f);
            if (m.Done) img.color = new Color(1f, 1f, 1f, 0.45f);
        }

        if (PlayerController.Instance != null)
        {
            var dot = Icon(iconPlayer, ToMap(PlayerController.Instance.transform.position + Vector3.up * 0.5f), 40f);
            playerDot = dot.rectTransform;
        }

        roomLabel.text = current != null ? "Đang ở: <color=#FFCC52>" + current.roomName + "</color>" : "";
        var s = LevelStats.Collect();
        stats.text = "Khám phá <color=#FFCC52>" + s.roomsVisited + "/" + s.roomsTotal + "</color>   ·   Bí mật <color=#FFCC52>"
            + s.secretsFound + "/" + s.secretsTotal + "</color>   ·   Rương <color=#FFCC52>" + s.chestsOpened + "/" + s.chestsTotal + "</color>";
    }

    Image Box(Vector2 pos, Vector2 size, Color c)
    {
        var go = new GameObject("Room", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(area, false);
        var img = go.GetComponent<Image>();
        img.sprite = pixel;
        img.color = c;
        img.raycastTarget = false;
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
        built.Add(go);
        return img;
    }

    Image Icon(Sprite s, Vector2 pos, float size)
    {
        var img = Box(pos, new Vector2(size, size), Color.white);
        img.sprite = s;
        img.preserveAspect = true;
        return img;
    }
}
