using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine;
using static BuildKit;

public static class BuildKit
{
    public const string Art = "Assets/_Project/Art";
    public const string PrefabDir = "Assets/_Project/Prefabs";
    public const string FontPath = "Assets/_Project/Art/UI/Fonts/Unifont Pixel.asset";
    public const string FallbackFontPath = "Assets/_Project/Art/UI/Fonts/DejaVuSans SDF.asset";
    public const string NoFrictionPath = "Assets/_Project/Physics/NoFriction.physicsMaterial2D";


    static int Suffix(string name)
    {
        int i = name.LastIndexOf('_');
        if (i < 0) return 0;
        int.TryParse(name.Substring(i + 1), out int v);
        return v;
    }

    public static Sprite[] Frames(string rel)
    {
        string path = Art + "/" + rel;
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => Suffix(s.name)).ToArray();
        if (sprites.Length == 0) Debug.LogError("[Build] Không tìm thấy sprite: " + path);
        return sprites;
    }

    static readonly Dictionary<string, Texture2D> artCache = new Dictionary<string, Texture2D>();
    public static Rect ArtRect(Sprite s)
    {
        string path = AssetDatabase.GetAssetPath(s.texture);
        if (!artCache.TryGetValue(path, out var tex) || tex == null)
        {
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(System.IO.File.ReadAllBytes(path));
            artCache[path] = tex;
        }
        var r = s.rect;
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
        for (int y = (int)r.yMin; y < (int)r.yMax; y++)
            for (int x = (int)r.xMin; x < (int)r.xMax; x++)
                if (tex.GetPixel(x, y).a > 0.08f)
                {
                    if (x < x0) x0 = x; if (x > x1) x1 = x;
                    if (y < y0) y0 = y; if (y > y1) y1 = y;
                }
        if (x1 < 0) return new Rect(0f, 0f, 0f, 0f);
        float ppu = s.pixelsPerUnit;
        return Rect.MinMaxRect((x0 - r.xMin - s.pivot.x) / ppu, (y0 - r.yMin - s.pivot.y) / ppu,
                               (x1 + 1 - r.xMin - s.pivot.x) / ppu, (y1 + 1 - r.yMin - s.pivot.y) / ppu);
    }

    public static Sprite One(string rel)
    {
        var f = Frames(rel);
        return f.Length > 0 ? f[0] : null;
    }

    public static Sprite[] Seq(string relPrefix, int count)
    {
        var list = new List<Sprite>();
        for (int i = 0; i < count; i++)
        {
            var s = One(relPrefix + i.ToString("00") + ".png");
            if (s != null) list.Add(s);
        }
        return list.ToArray();
    }

    public static Sprite[] Pick(Sprite[] frames, params int[] idx)
    {
        return idx.Where(i => i < frames.Length).Select(i => frames[i]).ToArray();
    }

    public static SpriteAnimator.Clip Clip(string name, Sprite[] frames, float fps, bool loop)
    {
        return new SpriteAnimator.Clip { name = name, frames = frames, fps = fps, loop = loop };
    }


    public static GameObject Go(string name, Transform parent, Vector2 worldPos)
    {
        var g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        g.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
        return g;
    }

    public static GameObject Child(string name, Transform parent, Vector2 localPos)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        return g;
    }

    public static SpriteRenderer Sr(GameObject g, Sprite s, string sortingLayer, int order = 0)
    {
        var sr = g.GetComponent<SpriteRenderer>();
        if (sr == null) sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = order;
        return sr;
    }

    public static SpriteAnimator Anim(GameObject g, string start, params SpriteAnimator.Clip[] clips)
    {
        var a = g.AddComponent<SpriteAnimator>();
        a.clips = clips.Where(c => c.frames != null && c.frames.Length > 0).ToList();
        a.startClip = start;
        var sr = g.GetComponent<SpriteRenderer>();
        var first = a.clips.Find(c => c.name == start);
        if (sr != null && first != null) sr.sprite = first.frames[0];
        return a;
    }

    public static BoxCollider2D Box(GameObject g, Vector2 size, Vector2 offset, bool trigger)
    {
        var b = g.AddComponent<BoxCollider2D>();
        b.size = size;
        b.offset = offset;
        b.isTrigger = trigger;
        return b;
    }

    public static Rigidbody2D Body(GameObject g, RigidbodyType2D type, float gravity = 1f)
    {
        var rb = g.AddComponent<Rigidbody2D>();
        rb.bodyType = type;
        rb.gravityScale = gravity;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        return rb;
    }

    public static int Layer(string name)
    {
        int l = LayerMask.NameToLayer(name);
        if (l < 0) Debug.LogError("[Build] Thiếu layer " + name + " (xem mục 3)");
        return Mathf.Max(0, l);
    }

    public static LayerMask Mask(params string[] names)
    {
        LayerMask m = LayerMask.GetMask(names);
        return m;
    }

    public static void SetLayerRecursive(GameObject g, int layer)
    {
        g.layer = layer;
        foreach (Transform t in g.transform) SetLayerRecursive(t.gameObject, layer);
    }

    public static T Load<T>(string path) where T : Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) Debug.LogError("[Build] Không tải được " + path);
        return a;
    }

    public static TMP_FontAsset GameFont => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
    public static PhysicsMaterial2D NoFriction => AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath);

    public static GameObject SavePrefab(GameObject temp, string name)
    {
        EnsureFolder(PrefabDir);
        var path = PrefabDir + "/" + name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    public static GameObject Place(GameObject prefab, Transform parent, Vector2 pos, string name = null)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        if (name != null) g.name = name;
        return g;
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        string parent = path.Substring(0, i);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(i + 1));
    }

    public static TextMeshPro WorldText(string name, Transform parent, Vector2 pos, string text, float size = 3.2f, Color? color = null)
    {
        var g = Go(name, parent, pos);
        var t = g.AddComponent<TextMeshPro>();
        t.font = GameFont;
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.color = color ?? new Color(1f, 0.95f, 0.8f);
        t.rectTransform.sizeDelta = new Vector2(8f, 1.2f);
        var mr = g.GetComponent<MeshRenderer>();
        mr.sortingLayerName = "Props";
        mr.sortingOrder = 30;
        return t;
    }
}

public static class UiKit
{
    public static readonly Color Cream = new Color(1f, 0.93f, 0.76f);
    public static readonly Color Gold = new Color(1f, 0.8f, 0.32f);
    public static readonly Color Ink = new Color(0.14f, 0.08f, 0.04f);
    public static readonly Color TitleColor = new Color(1f, 0.93f, 0.5f);

    public static void TitleStyle(TMP_Text t, bool gold = true)
    {
        if (gold) t.color = TitleColor;
        t.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
        t.characterSpacing = 8f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMax = t.fontSize;
        t.fontSizeMin = Mathf.Min(18f, t.fontSize);
        t.overflowMode = TextOverflowModes.Overflow;
    }

    public const float ButtonPpuMul = 4.1667f;
    public const float FramePpuMul = 3.125f;


    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        var rt = (RectTransform)g.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent)
    {
        var rt = Rect(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Fill(rt);
        return rt;
    }

    public static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static Image Img(Transform parent, string name, Sprite s, Vector2 pos, Vector2 size, Vector2? anchor = null, Vector2? pivot = null)
    {
        var rt = Rect(name, parent, anchor ?? new Vector2(0.5f, 0.5f), pivot ?? new Vector2(0.5f, 0.5f), pos, size);
        if (anchor.HasValue && anchor.Value.x == 1f) rt.anchoredPosition = new Vector2(-pos.x, pos.y);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
    {
        var rt = Rect(name, parent, anchor, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = One("Props/Pixel.png");
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Txt(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box, TextAlignmentOptions align)
    {
        var rt = Rect(name, parent, anchor, pivot, pos, box);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = GameFont;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.color = Cream;
        return t;
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }


    public static void SliceButtonImage(Image img, string sprite)
    {
        img.sprite = One(sprite);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = ButtonPpuMul;
    }

    public static Button MenuButton(Transform parent, string label, float y, float width = 440f, float height = 78f)
    {
        var rt = Rect(label, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(width, height));
        var img = rt.gameObject.AddComponent<Image>();
        SliceButtonImage(img, "UI/Panels/Button_Normal.png");
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.SpriteSwap;
        btn.spriteState = new SpriteState
        {
            highlightedSprite = One("UI/Panels/Button_Hover.png"),
            selectedSprite = One("UI/Panels/Button_Hover.png"),
            pressedSprite = One("UI/Panels/Button_Pressed.png"),
            disabledSprite = One("UI/Panels/Button_Disabled.png"),
        };
        btn.navigation = new Navigation { mode = Navigation.Mode.Vertical };
        var text = Txt(rt, "Label", label, 34f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(width - 20f, height - 8f), TextAlignmentOptions.Center);
        text.color = Cream;
        rt.gameObject.AddComponent<MenuSelectable>();
        return btn;
    }

    public static Button WideButton(RectTransform board, string label, float y, Color textColor, float width = 460f)
    {
        var b = MenuButton(board, label, 0f);
        var rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(width, 72f);
        b.GetComponentInChildren<TextMeshProUGUI>().color = textColor;
        return b;
    }

    public static RectTransform Board(Transform root, string name, string title, Vector2 size, out GameObject panelGo, float dim = 0.62f)
    {
        var holder = Stretch(name + " Holder", root);
        var cover = Stretch(name, holder);
        panelGo = cover.gameObject;
        var dimImg = cover.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, dim);
        var frame = Rect("Frame", cover, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        var img = frame.gameObject.AddComponent<Image>();
        img.sprite = One("UI/Panels/Shop_Frame.png");
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = FramePpuMul;
        if (!string.IsNullOrEmpty(title))
        {
            var t = Txt(frame, "Title", title, 42f, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(size.x - 260f, 60f), TextAlignmentOptions.Center);
            t.verticalAlignment = VerticalAlignmentOptions.Geometry;
            TitleStyle(t);
        }
        return frame;
    }

    public static void Shade(Transform root, string name, float x0, float x1, float alpha)
    {
        var rt = Rect(name, root, Vector2.zero, Vector2.zero, new Vector2(x0, 0f), new Vector2(x1 - x0, 0f));
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(x1 - x0, 0f);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.04f, 0.02f, 0.04f, alpha);
        img.raycastTarget = false;
    }


    public static SettingsPanel BuildSettings(Transform root, bool includeDeleteSave, out GameObject panelGo, out Selectable first, out Button back)
    {
        var board = Board(root, "SettingsPanel", "CÀI ĐẶT", new Vector2(1100f, includeDeleteSave ? 920f : 840f), out panelGo);
        var sp = panelGo.AddComponent<SettingsPanel>();
        float y = -170f;
        const float step = 80f;
        sp.music = SliderRow(board, "Âm lượng nhạc", y); y -= step;
        sp.sfx = SliderRow(board, "Âm lượng hiệu ứng", y); y -= step;
        sp.fullscreen = SelectorRow(board, "Toàn màn hình", y); y -= step;
        sp.resolution = SelectorRow(board, "Độ phân giải", y); y -= step;
        sp.shake = SelectorRow(board, "Rung màn hình", y); y -= step;
        sp.keyHints = SelectorRow(board, "Gợi ý phím", y); y -= step;
        if (includeDeleteSave)
        {
            sp.deleteSave = WideButton(board, "Xóa dữ liệu lưu", y - 6f, new Color(1f, 0.75f, 0.7f), RowRight - RowLeft);
            ((RectTransform)sp.deleteSave.transform).anchoredPosition = new Vector2((RowLeft + RowRight) * 0.5f, y - 6f);
            y -= step;
        }
        back = WideButton(board, "Quay lại", y - 12f, Cream, RowRight - RowLeft);
        ((RectTransform)back.transform).anchoredPosition = new Vector2((RowLeft + RowRight) * 0.5f, y - 12f);
        first = sp.music;
        return sp;
    }

    static Slider SliderRow(RectTransform board, string label, float y)
    {
        RowLabel(board, label, y);
        var res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
        };
        var go = DefaultControls.CreateSlider(res);
        go.name = label;
        go.transform.SetParent(board, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(ControlX, y);
        rt.sizeDelta = new Vector2(ControlW - 24f, 26f);
        var s = go.GetComponent<Slider>();
        s.minValue = 0f;
        s.maxValue = 1f;
        s.navigation = new Navigation { mode = Navigation.Mode.Vertical };
        go.transform.Find("Background").GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.9f);
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Gold;
        go.transform.Find("Handle Slide Area/Handle").GetComponent<Image>().rectTransform.sizeDelta = new Vector2(34f, 0f);
        s.transition = Selectable.Transition.ColorTint;
        s.colors = new ColorBlock { normalColor = new Color(0.85f, 0.8f, 0.7f), highlightedColor = Color.white, selectedColor = new Color(1f, 0.95f, 0.5f), pressedColor = Gold, disabledColor = Color.gray, colorMultiplier = 1f, fadeDuration = 0.08f };
        go.AddComponent<MenuSelectable>();
        return s;
    }

    static OptionSelector SelectorRow(RectTransform board, string label, float y)
    {
        RowLabel(board, label, y);
        var rt = Rect(label, board, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(ControlX, y), new Vector2(ControlW, 64f));
        var img = rt.gameObject.AddComponent<Image>();
        SliceButtonImage(img, "UI/Panels/Button_Normal.png");
        var sel = rt.gameObject.AddComponent<OptionSelector>();
        sel.targetGraphic = img;
        sel.transition = Selectable.Transition.SpriteSwap;
        sel.spriteState = new SpriteState { highlightedSprite = One("UI/Panels/Button_Hover.png"), selectedSprite = One("UI/Panels/Button_Hover.png"), pressedSprite = One("UI/Panels/Button_Pressed.png"), disabledSprite = One("UI/Panels/Button_Disabled.png") };
        sel.navigation = new Navigation { mode = Navigation.Mode.Vertical };
        sel.valueText = Txt(rt, "Value", "", 30f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ControlW - 10f, 60f), TextAlignmentOptions.Center);
        rt.gameObject.AddComponent<MenuSelectable>();
        return sel;
    }

    const float RowLeft = -440f, RowRight = 430f, ControlW = 420f;
    const float ControlX = RowRight - ControlW * 0.5f;

    static void RowLabel(RectTransform board, string label, float y)
    {
        Txt(board, label + " Label", label, 32f, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(RowLeft, y), new Vector2(400f, 50f), TextAlignmentOptions.Left);
    }


    public static GameObject BuildControls(Transform root, out Button back)
    {
        var board = Board(root, "ControlsPanel", "ĐIỀU KHIỂN", new Vector2(1320f, 960f), out var panelGo);
        var rows = new (string action, string keys, string pad)[]
        {
            ("Di chuyển", "A / D  ·  ← / →", "Cần trái"),
            ("Nhảy  ·  Nhảy đôi", "Space  (2 lần)", "A  (2 lần)"),
            ("Bơi lên", "Space trong nước", "A trong nước"),
            ("Đánh (combo 3 đòn)", "J", "X"),
            ("Ném bom", "K", "Y"),
            ("Bắn cung", "L", "Nhấn cần phải"),
            ("Lăn né", "Shift", "B"),
            ("Tương tác · Rương · Nghỉ", "E", "RB"),
            ("Uống thuốc", "Q", "LB"),
            ("Bản đồ", "M  ·  Tab", "Back / View"),
            ("Tạm dừng", "Esc", "Start / Menu"),
        };
        var head = new Color(0.75f, 0.85f, 0.72f);
        const float colAction = -520f, colKeys = -60f, colPad = 290f;
        foreach (var (x, text, w) in new[] { (colAction, "Thao tác", 440f), (colKeys, "Bàn phím", 330f), (colPad, "Tay cầm", 250f) })
        {
            var h = Txt(board, "Head " + text, text, 28f, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(x, -140f), new Vector2(w, 40f), TextAlignmentOptions.Left);
            h.color = head;
            h.fontStyle = FontStyles.Bold;
        }
        Panel(board, "HeadLine", new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-5f, -166f), new Vector2(1050f, 3f), new Color(0.75f, 0.85f, 0.72f, 0.35f));
        float y = -200f;
        foreach (var r in rows)
        {
            Txt(board, r.action, r.action, 30f, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(colAction, y), new Vector2(440f, 46f), TextAlignmentOptions.Left);
            Txt(board, r.action + " Key", r.keys, 30f, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(colKeys, y), new Vector2(330f, 46f), TextAlignmentOptions.Left).color = Gold;
            Txt(board, r.action + " Pad", r.pad, 30f, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(colPad, y), new Vector2(250f, 46f), TextAlignmentOptions.Left).color = Gold;
            y -= 44f;
        }
        var tip = Txt(board, "Tip", "Mẹo: kẻ địch và bẫy luôn nháy màu hoặc rung trước khi ra đòn — lăn (Shift) đúng lúc là né được.\nẤn Nước: khiên đỡ 1 đòn (hồi 8 giây) · Ấn Đất: bom mạnh hơn · Ấn Gió: nhảy ba, cung bắn loạt 2 tên (hồi 3 giây) · Ấn Lửa: chém thiêu đốt 3 giây.",
            24f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-5f, y - 4f), new Vector2(1060f, 120f), TextAlignmentOptions.Top);
        tip.color = new Color(0.8f, 0.9f, 0.78f);
        tip.textWrappingMode = TextWrappingModes.Normal;
        back = WideButton(board, "Quay lại", -820f, Cream);
        return panelGo;
    }


    public static ConfirmDialog BuildConfirm(Transform root)
    {
        var board = Board(root, "ConfirmDialog", "", new Vector2(860f, 440f), out var panelGo);
        var msg = Txt(board, "Message", "", 32f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(740f, 170f), TextAlignmentOptions.Center);
        msg.textWrappingMode = TextWrappingModes.Normal;
        var yes = MenuButton(board, "Đồng ý", 0f);
        var no = MenuButton(board, "Không", 0f);
        Place((RectTransform)yes.transform, new Vector2(0.5f, 1f), new Vector2(-170f, -320f), new Vector2(280f, 72f));
        Place((RectTransform)no.transform, new Vector2(0.5f, 1f), new Vector2(170f, -320f), new Vector2(280f, 72f));
        yes.navigation = new Navigation { mode = Navigation.Mode.Horizontal };
        no.navigation = new Navigation { mode = Navigation.Mode.Horizontal };
        var cd = panelGo.transform.parent.gameObject.AddComponent<ConfirmDialog>();
        cd.root = panelGo;
        cd.message = msg;
        cd.yes = yes;
        cd.no = no;
        return cd;
    }


    public static void AddCursor(GameObject canvasGo, Transform root)
    {
        var frames = Frames("UI/Hud/select_icon_anim_strip_5.png");
        var cursorImg = Img(root, "Cursor", frames[0], Vector2.zero, new Vector2(42f, 42f));
        var ca = cursorImg.gameObject.AddComponent<UIImageAnimator>();
        ca.image = cursorImg;
        ca.frames = frames;
        ca.fps = 10f;
        var mc = canvasGo.AddComponent<MenuCursor>();
        mc.cursor = cursorImg.rectTransform;
    }
}

public static class ProjectSetup
{
    public const string TileDir = "Assets/_Project/Tiles/Moss";
    const string Tileset = BuildKit.Art + "/Tiles/tileset.png";

    [MenuItem("Tools/Game/1. Chuẩn bị project (cắt sprite, tile, font)", priority = 0)]
    public static void Prepare()
    {
        foreach (var f in new[] { "Assets/_Project/Prefabs", "Assets/Scenes", "Assets/_Project/Tiles", "Assets/_Project/Physics", "Assets/_Project/Resources/Audio" })
            BuildKit.EnsureFolder(f);

        ImportTmpEssentials();
        SliceAll();
        CreateTiles();
        CreateNoFriction();
        CreateFont();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Setup] Chuẩn bị xong.");
    }

    [MenuItem("Tools/Game/Xóa dữ liệu lưu (PlayerPrefs)", priority = 50)]
    public static void ClearSave()
    {
        PlayerPrefs.DeleteAll();
        Debug.Log("Đã xóa dữ liệu lưu.");
    }

    static void ImportTmpEssentials()
    {
        if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) return;
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
        string pkg = info != null ? Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage") : null;
        if (pkg == null || !File.Exists(pkg))
        {
            Debug.LogWarning("[Setup] Không tìm thấy TMP Essential Resources. Hãy vào Window > TextMeshPro > Import TMP Essential Resources.");
            return;
        }
        AssetDatabase.ImportPackage(pkg, false);
        Debug.Log("[Setup] Đã nhập TMP Essential Resources.");
    }

    static bool AlreadySliced(string path, int expected)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null || importer.spriteImportMode != SpriteImportMode.Multiple) return false;
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count() == expected;
    }

    static void SliceStripFolder(string folder)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            int count = SpriteSlicer.StripCount(path);
            if (count <= 0) continue;
            if (path.Contains("trap_suspended")) continue;
            if (AlreadySliced(path, count) && SpriteSlicer.PivotIs(path, SpriteSlicer.DefaultPivot(path))) continue;
            SpriteSlicer.SliceStrip(path);
        }
    }

    static void SliceAll()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { BuildKit.Art }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null && (imp.spritePixelsPerUnit != 16 || imp.filterMode != FilterMode.Point)) imp.SaveAndReimport();
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        foreach (var folder in new[] { BuildKit.Art + "/Bosses", BuildKit.Art + "/Enemies" })
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (SpriteSlicer.StripCount(p) > 0) continue;
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) continue;
                if (imp.spriteImportMode != SpriteImportMode.Single || !SpriteSlicer.PivotIs(p, new Vector2(0.5f, 0f)))
                {
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.SaveAndReimport();
                }
            }
        }

        SliceStripFolder(BuildKit.Art + "/Hero");
        SliceStripFolder(BuildKit.Art + "/Enemies");
        SliceStripFolder(BuildKit.Art + "/Props");
        SliceStripFolder(BuildKit.Art + "/UI/Hud");

        string mace = BuildKit.Art + "/Props/trap_suspended_anim_strip_18.png";
        if (!AlreadySliced(mace, 18) || !SpriteSlicer.PivotIs(mace, new Vector2(0.5f, 0.75f))) SpriteSlicer.SliceStrip(mace, new Vector2(0.5f, 0.75f));

        if (!AlreadySliced(Tileset, 72)) SpriteSlicer.Slice(Tileset, 16, 16, new Vector2(0.5f, 0.5f));
    }

    static void CreateTiles()
    {
        BuildKit.EnsureFolder(TileDir);
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Tileset).OfType<Sprite>().ToArray();
        foreach (var s in sprites)
        {
            int idx = int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1));
            string path = TileDir + "/moss_" + idx.ToString("00") + ".asset";
            if (File.Exists(path)) continue;
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = s;
            tile.colliderType = Tile.ColliderType.Grid;
            AssetDatabase.CreateAsset(tile, path);
        }
    }

    public static TileBase TileAt(int index)
    {
        return AssetDatabase.LoadAssetAtPath<TileBase>(TileDir + "/moss_" + index.ToString("00") + ".asset");
    }

    static void CreateNoFriction()
    {
        if (File.Exists(BuildKit.NoFrictionPath)) return;
        var m = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(m, BuildKit.NoFrictionPath);
    }

    const string Basic = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·–—…←→↑↓";
    const string Viet = "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯưẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";

    static void CreateFont()
    {
        CreateFallbackFont();
        CreatePixelFont();
    }

    static void CreatePixelFont()
    {
        if (File.Exists(BuildKit.FontPath))
        {
            var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BuildKit.FontPath);
            if (old != null && old.atlasRenderMode == GlyphRenderMode.SDFAA) return;
            AssetDatabase.DeleteAsset(BuildKit.FontPath);
        }
        var font = AssetDatabase.LoadAssetAtPath<Font>(BuildKit.Art + "/UI/Fonts/Unifont.otf");
        if (font == null)
        {
            Debug.LogError("[Setup] Thiếu Unifont.otf");
            return;
        }
        var fa = TMP_FontAsset.CreateFontAsset(font, 64, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        fa.name = "Unifont Pixel";
        AssetDatabase.CreateAsset(fa, BuildKit.FontPath);
        var atlas = fa.atlasTextures[0];
        atlas.name = "Unifont Pixel Atlas";
        AssetDatabase.AddObjectToAsset(atlas, fa);
        var mat = fa.material;
        mat.name = "Unifont Pixel Material";
        mat.SetFloat("_FaceDilate", 0.1f);
        mat.SetFloat("_OutlineWidth", 0.22f);
        mat.SetColor("_OutlineColor", new Color(0.07f, 0.04f, 0.06f, 1f));
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.6f));
        mat.SetFloat("_UnderlayOffsetX", 0.6f);
        mat.SetFloat("_UnderlayOffsetY", -0.6f);
        mat.SetFloat("_UnderlayDilate", 0.2f);
        AssetDatabase.AddObjectToAsset(mat, fa);
        fa.TryAddCharacters(Basic + Viet, out _);
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BuildKit.FallbackFontPath);
        if (fallback != null) fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        Debug.Log("[Setup] Đã tạo font pixel " + BuildKit.FontPath);
    }

    static void CreateFallbackFont()
    {
        if (File.Exists(BuildKit.FallbackFontPath)) return;
        var font = AssetDatabase.LoadAssetAtPath<Font>(BuildKit.Art + "/UI/Fonts/DejaVuSans.ttf");
        if (font == null)
        {
            Debug.LogError("[Setup] Thiếu DejaVuSans.ttf");
            return;
        }
        var fa = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = "DejaVuSans SDF";
        AssetDatabase.CreateAsset(fa, BuildKit.FallbackFontPath);
        fa.atlasTextures[0].name = "DejaVuSans SDF Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = "DejaVuSans SDF Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);

        fa.TryAddCharacters(Basic + Viet, out _);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        Debug.Log("[Setup] Đã tạo font " + BuildKit.FallbackFontPath);
    }
}
