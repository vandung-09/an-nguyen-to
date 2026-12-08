using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;
using static BuildKit;
using static UiKit;

public static class HudBuilder
{
    const string VignettePath = "Assets/_Project/Art/UI/Vignette.png";

    public static GameObject Build(string levelLabel, string levelName)
    {
        EnsureVignette();
        UseGameFontAsDefault();
        var canvasGo = new GameObject("Canvas HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGo.transform;

        var vig = Img(Stretch("DamageVignette", root), "Image", AssetDatabase.LoadAssetAtPath<Sprite>(VignettePath), Vector2.zero, Vector2.zero);
        Fill(vig.rectTransform);
        vig.preserveAspect = false;
        vig.color = new Color(0.85f, 0.08f, 0.08f, 0f);

        BuildStatusHud(canvasGo, root, vig);
        var prompt = BuildPrompt(root);
        BuildAreaTitle(root, levelLabel, levelName);
        BuildBanner(root);
        BuildBossBar(root);
        BuildSaveIndicator(root);
        BuildKeyHints(root);
        BuildDeathScreen(root);
        BuildShop(canvasGo, root);
        BuildMap(root);
        BuildPause(canvasGo, root);
        BuildLevelComplete(root, levelLabel);
        AddCursor(canvasGo, root);

        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Level1Patch.PatchHud(canvasGo);
        EnsureFolder(PrefabDir);
        PrefabUtility.SaveAsPrefabAssetAndConnect(canvasGo, PrefabDir + "/Canvas HUD.prefab", InteractionMode.AutomatedAction);
        return canvasGo;
    }

    public static void UseGameFontAsDefault()
    {
        var settings = TMP_Settings.instance;
        if (settings == null || GameFont == null) return;
        var so = new SerializedObject(settings);
        var p = so.FindProperty("m_defaultFontAsset");
        if (p != null && p.objectReferenceValue != GameFont)
        {
            p.objectReferenceValue = GameFont;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }
    }

    static void EnsureVignette()
    {
        if (File.Exists(VignettePath)) return;
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.15f, d));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        File.WriteAllBytes(Path.GetFullPath(VignettePath), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(VignettePath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(VignettePath);
        imp.filterMode = FilterMode.Bilinear;
        imp.SaveAndReimport();
    }

    static void BuildStatusHud(GameObject canvasGo, Transform root, Image vignette)
    {
        Panel(root, "HudBack", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(480f, 128f), new Color(0.03f, 0.03f, 0.06f, 0.38f));
        var heartsRt = Rect("Hearts", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(8 * 54f, 50f));
        var hlg = heartsRt.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6f;
        hlg.childControlWidth = hlg.childControlHeight = false;
        hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        var full = One("UI/Hud/hearts_hud.png");
        var empty = One("UI/Hud/no_hearts_hud.png");
        var hearts = new Image[8];
        for (int i = 0; i < hearts.Length; i++) hearts[i] = Img(heartsRt, "Heart", full, Vector2.zero, new Vector2(48f, 48f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f));

        var coinIcon = Img(root, "CoinIcon", One("UI/Hud/coins_hud.png"), new Vector2(62f, -112f), new Vector2(36f, 36f), new Vector2(0f, 1f));
        var coinText = Txt(root, "Coins", "0", 34f, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(92f, -112f), new Vector2(160f, 48f), TextAlignmentOptions.Left);
        var potionIcon = Img(root, "PotionIcon", One("Props/health_potion.png"), new Vector2(232f, -112f), new Vector2(32f, 40f), new Vector2(0f, 1f));
        var potionText = Txt(root, "Potions", "x2", 34f, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(258f, -112f), new Vector2(120f, 48f), TextAlignmentOptions.Left);

        Panel(root, "SigilBack", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -18f), new Vector2(330f, 140f), new Color(0.03f, 0.03f, 0.06f, 0.38f));
        string[] seeds = { "Seed_Water", "Seed_Earth", "Seed_Wind", "Seed_Fire" };
        var sigils = new Image[4];
        var keys = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            float x = 72f + (3 - i) * 74f;
            sigils[i] = Img(root, "Sigil " + Elements.Names[i], One("UI/Icons/" + seeds[i] + ".png"), new Vector2(x, -60f), new Vector2(64f, 64f), new Vector2(1f, 1f));
            keys[i] = Img(root, "Key " + Elements.Names[i], One("Props/Key.png"), new Vector2(x, -124f), new Vector2(46f, 46f), new Vector2(1f, 1f));
            keys[i].color = Elements.Colors[i];
        }

        var hud = canvasGo.AddComponent<Hud>();
        hud.hearts = hearts;
        hud.heartFull = full;
        hud.heartEmpty = empty;
        hud.heartBreakFrames = Frames("UI/Hud/lost_hearts_anim_strip_5.png");
        hud.coinText = coinText;
        hud.coinIcon = coinIcon.rectTransform;
        hud.potionText = potionText;
        hud.potionIcon = potionIcon.rectTransform;
        hud.sigilIcons = sigils;
        hud.keyIcons = keys;
        hud.damageVignette = vignette;
    }

    static InteractPrompt BuildPrompt(Transform root)
    {
        var layer = Stretch("PromptLayer", root);
        var rt = Rect("Prompt", layer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(360f, 60f));
        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var row = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 10f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        var badge = Rect("Key", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 56f));
        var bimg = badge.gameObject.AddComponent<Image>();
        SliceButtonImage(bimg, "UI/Panels/Button_Hover.png");
        bimg.raycastTarget = false;
        var key = Txt(badge, "Text", "E", 30f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(64f, 56f), TextAlignmentOptions.Center);
        key.color = Color.white;
        var actRt = Rect("Action", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 48f));
        var actBg = actRt.gameObject.AddComponent<Image>();
        actBg.sprite = One("Props/Pixel.png");
        actBg.color = new Color(0.03f, 0.03f, 0.06f, 0.7f);
        actBg.raycastTarget = false;
        var act = Txt(actRt, "Text", "", 28f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(270f, 46f), TextAlignmentOptions.Center);
        var fitter = actRt.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        var ip = layer.gameObject.AddComponent<InteractPrompt>();
        ip.root = rt;
        ip.group = group;
        ip.keyText = key;
        ip.actionText = act;
        return ip;
    }

    static void BuildAreaTitle(Transform root, string levelLabel, string levelName)
    {
        var holder = Stretch("AreaTitle", root);
        var card = Rect("Card", holder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1400f, 260f));
        var cg = card.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        Panel(card, "Band", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1920f, 230f), new Color(0.02f, 0.02f, 0.05f, 0.55f));
        var top = Txt(card, "Top", levelLabel, 40f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(800f, 56f), TextAlignmentOptions.Center);
        top.color = Gold;
        TitleStyle(top, false);
        top.characterSpacing = 20f;
        var title = Txt(card, "Title", levelName, 112f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1400f, 130f), TextAlignmentOptions.Center);
        TitleStyle(title, false);
        title.characterSpacing = 10f;
        Panel(card, "LineL", new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-260f, 70f), new Vector2(260f, 4f), Gold);
        Panel(card, "LineR", new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(260f, 70f), new Vector2(260f, 4f), Gold);

        var room = Rect("Room", holder, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 110f));
        var rg = room.gameObject.AddComponent<CanvasGroup>();
        rg.blocksRaycasts = false;
        var roomText = Txt(room, "Name", "", 44f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 60f), TextAlignmentOptions.Center);
        roomText.characterSpacing = 6f;
        var roomSub = Txt(room, "Sub", "", 26f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 40f), TextAlignmentOptions.Center);
        roomSub.color = new Color(0.8f, 0.65f, 1f);

        var at = holder.gameObject.AddComponent<AreaTitle>();
        at.card = cg;
        at.cardTop = top;
        at.cardTitle = title;
        at.room = rg;
        at.roomText = roomText;
        at.roomSub = roomSub;
        at.levelLabel = levelLabel;
        at.levelName = levelName;
    }

    static void BuildBanner(Transform root)
    {
        var rt = Rect("Banner", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(1300f, 84f));
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = One("Props/Pixel.png");
        bg.color = new Color(0.03f, 0.04f, 0.08f, 0.78f);
        bg.raycastTarget = false;
        Panel(rt, "EdgeTop", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1300f, 3f), new Color(1f, 0.8f, 0.32f, 0.8f));
        Panel(rt, "EdgeBottom", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1300f, 3f), new Color(1f, 0.8f, 0.32f, 0.8f));
        var text = Txt(rt, "Text", "", 32f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1250f, 80f), TextAlignmentOptions.Center);
        text.textWrappingMode = TextWrappingModes.Normal;
        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        var b = rt.gameObject.AddComponent<Banner>();
        b.label = text;
        b.group = group;
        b.panel = rt;
    }

    static void BuildBossBar(Transform root)
    {
        var holder = Rect("BossBar", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
        var barRoot = Rect("Root", holder, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(980f, 96f));
        var group = barRoot.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var title = Txt(barRoot, "Name", "Thủ Hộ", 34f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 44f), TextAlignmentOptions.Center);
        TitleStyle(title, false);
        Panel(barRoot, "Back", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(960f, 40f), new Color(0.04f, 0.03f, 0.06f, 0.92f));
        var trail = Panel(barRoot, "Trail", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(940f, 28f), new Color(1f, 0.95f, 0.85f, 0.9f));
        trail.type = Image.Type.Filled;
        trail.fillMethod = Image.FillMethod.Horizontal;
        var fill = Img(barRoot, "Fill", One("UI/Panels/Stamina_Fill.png"), new Vector2(0f, 6f), new Vector2(940f, 28f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        fill.preserveAspect = false;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.color = Elements.Colors[0];
        foreach (float k in new[] { 1f / 3f, 2f / 3f })
            Panel(barRoot, "Tick", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-470f + 940f * k, 4f), new Vector2(4f, 32f), new Color(0.04f, 0.03f, 0.06f, 0.9f));
        var bb = holder.gameObject.AddComponent<BossBar>();
        bb.root = barRoot.gameObject;
        bb.group = group;
        bb.fill = fill;
        bb.trail = trail;
        bb.title = title;
    }

    static void BuildKeyHints(Transform root)
    {
        var layer = Stretch("KeyHintsLayer", root);
        var holder = Rect("KeyHints", layer, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 26f), new Vector2(900f, 52f));
        var group = holder.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0.85f;
        var bg = holder.gameObject.AddComponent<Image>();
        bg.sprite = One("Props/Pixel.png");
        bg.color = new Color(0.03f, 0.03f, 0.06f, 0.45f);
        bg.raycastTarget = false;
        var row = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(12, 16, 6, 6);
        row.spacing = 8f;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        var fit = holder.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        string[] labels = { "Đánh", "Bom", "Lăn", "Thuốc", "Bản đồ" };
        var keys = new TMP_Text[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var cap = Rect("Key " + labels[i], holder, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(i == 4 ? 64f : 40f, 38f));
            var capImg = cap.gameObject.AddComponent<Image>();
            SliceButtonImage(capImg, "UI/Panels/Button_Normal.png");
            capImg.pixelsPerUnitMultiplier = ButtonPpuMul * 1.8f;
            capImg.raycastTarget = false;
            keys[i] = Txt(cap, "Text", "", 22f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(64f, 36f), TextAlignmentOptions.Center);
            keys[i].color = Gold;
            var lab = Txt(holder, labels[i], labels[i], 22f, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(labels[i].Length * 11f + 16f, 36f), TextAlignmentOptions.Left);
            lab.color = new Color(1f, 0.93f, 0.76f, 0.9f);
        }
        var kh = layer.gameObject.AddComponent<KeyHints>();
        kh.group = group;
        kh.keys = keys;
    }

    static void BuildSaveIndicator(Transform root)
    {
        var rt = Rect("SaveIndicator", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(300f, 60f));
        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var icon = Img(rt, "Icon", One("UI/Icons/Sprout.png"), new Vector2(26f, 30f), new Vector2(52f, 52f), new Vector2(1f, 0f));
        Txt(rt, "Text", "Đang lưu…", 28f, new Vector2(1f, 0f), new Vector2(1f, 0.5f), new Vector2(-64f, 30f), new Vector2(220f, 40f), TextAlignmentOptions.Right);
        var si = rt.gameObject.AddComponent<SaveIndicator>();
        si.group = group;
        si.icon = icon.rectTransform;
    }

    static void BuildDeathScreen(Transform root)
    {
        var holder = Stretch("DeathScreen", root);
        var group = holder.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var bg = holder.gameObject.AddComponent<Image>();
        bg.sprite = One("Props/Pixel.png");
        bg.color = new Color(0.05f, 0f, 0.02f, 0.8f);
        bg.raycastTarget = false;
        var title = Txt(holder, "Title", "BẠN ĐÃ GỤC NGÃ", 96f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1600f, 130f), TextAlignmentOptions.Center);
        title.color = new Color(0.95f, 0.35f, 0.3f);
        TitleStyle(title, false);
        var tip = Txt(holder, "Tip", "", 30f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1300f, 100f), TextAlignmentOptions.Center);
        tip.textWrappingMode = TextWrappingModes.Normal;
        Txt(holder, "Respawn", "Hồi sinh ở chuông nghỉ gần nhất…", 26f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(1000f, 40f), TextAlignmentOptions.Center).color = new Color(1f, 0.93f, 0.76f, 0.6f);
        var ds = holder.gameObject.AddComponent<DeathScreen>();
        ds.group = group;
        ds.title = title;
        ds.tip = tip;
    }

    static void BuildShop(GameObject canvasGo, Transform root)
    {
        var ui = canvasGo.AddComponent<ShopUI>();
        var frame = Board(root, "ShopPanel", "CỬA HÀNG", new Vector2(1124f, 936f), out var panelGo, 0.55f);
        var coins = Txt(frame, "Coins", ": 0", 34f, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-125f, -150f), new Vector2(220f, 48f), TextAlignmentOptions.Left);
        coins.color = Gold;
        coins.fontStyle = FontStyles.Bold;
        coins.rectTransform.pivot = new Vector2(0f, 0.5f);
        coins.rectTransform.anchoredPosition = new Vector2(-270f, -150f);
        Img(frame, "CoinIcon", One("UI/Hud/coins_hud.png"), new Vector2(285f, -150f), new Vector2(40f, 40f), new Vector2(1f, 1f));
        var items = new (ShopEffect effect, int price, string icon, string name, string desc)[]
        {
            (ShopEffect.Potion, 20, "UI/Icons/Potion.png", "Thuốc hồi máu", "Hồi 2 tim (Q). Mang tối đa 5 lọ."),
            (ShopEffect.BombBag, 50, "UI/Icons/Bomb.png", "Túi bom lớn", "Ném 2 quả bom mỗi lần thay vì 1."),
            (ShopEffect.HeartCrystal, 90, "UI/Icons/Heart_Full.png", "Ngọc tim", "+1 tim tối đa, hồi đầy máu ngay."),
        };
        var rows = new List<ShopUI.Row>();
        for (int i = 0; i < items.Length; i++)
        {
            var it = items[i];
            var row = Rect("Item " + (i + 1), frame, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -195f - i * 180f), new Vector2(880f, 170f));
            Img(row, "Slot", One("UI/Panels/Slot_Normal.png"), Vector2.zero, new Vector2(150f, 150f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            Img(row, "Icon", One(it.icon), new Vector2(75f, 0f), new Vector2(96f, 96f), new Vector2(0f, 0.5f));
            Txt(row, "Name", (i + 1) + ". " + it.name, 32f, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(175f, 10f), new Vector2(330f, 44f), TextAlignmentOptions.Left);
            var desc = Txt(row, "Desc", it.desc, 26f, new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(175f, 0f), new Vector2(330f, 80f), TextAlignmentOptions.TopLeft);
            desc.color = new Color(0.8f, 0.88f, 0.78f);
            desc.textWrappingMode = TextWrappingModes.Normal;
            var price = Txt(row, "Price", it.price + " xu", 32f, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-245f, 0f), new Vector2(120f, 44f), TextAlignmentOptions.Right);
            price.color = Gold;
            var btn = MenuButton(row, "Mua", 0f, 230f, 76f);
            Place((RectTransform)btn.transform, new Vector2(1f, 0.5f), new Vector2(-115f, 0f), new Vector2(230f, 76f));
            var label = btn.GetComponentInChildren<TextMeshProUGUI>();
            label.fontSize = 26f;
            rows.Add(new ShopUI.Row { effect = it.effect, price = it.price, button = btn, buttonLabel = label, priceLabel = price });
        }
        Panel(frame, "HelpLine", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 168f), new Vector2(860f, 3f), new Color(0.75f, 0.85f, 0.72f, 0.3f));
        var help = Txt(frame, "Help", "<color=#FFCC52>1 / 2 / 3</color> hoặc <color=#FFCC52>Enter</color> để mua   ·   <color=#FFCC52>E / Esc</color> để đóng", 27f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 135f), new Vector2(900f, 40f), TextAlignmentOptions.Center);
        help.color = new Color(0.85f, 0.93f, 0.82f);
        ui.panel = panelGo;
        ui.coinText = coins;
        ui.rows = rows.ToArray();
    }

    static void BuildMap(Transform root)
    {
        var frame = Board(root, "MapPanel", "BẢN ĐỒ · SUỐI RÊU", new Vector2(1640f, 1010f), out var panelGo, 0.7f);
        var paper = Panel(frame, "Paper", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1400f, 540f), new Color(0.07f, 0.09f, 0.1f, 0.95f));
        var area = Rect("Area", paper.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1380f, 520f));
        var roomLabel = Txt(frame, "Room", "", 30f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(1200f, 44f), TextAlignmentOptions.Center);
        var stats = Txt(frame, "Stats", "", 28f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 236f), new Vector2(1300f, 40f), TextAlignmentOptions.Center);

        var legend = Rect("Legend", frame, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(1360f, 44f));
        var lrow = legend.gameObject.AddComponent<HorizontalLayoutGroup>();
        lrow.spacing = 10f;
        lrow.childAlignment = TextAnchor.MiddleCenter;
        lrow.childControlWidth = lrow.childControlHeight = false;
        lrow.childForceExpandWidth = lrow.childForceExpandHeight = false;
        void Legend(Sprite s, Color c, string label)
        {
            var i = Img(legend, label + " Icon", s, Vector2.zero, new Vector2(32f, 32f));
            i.color = c;
            Txt(legend, label, label + "   ", 24f, Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(label.Length * 13f + 40f, 40f), TextAlignmentOptions.Left);
        }
        var pixel = One("Props/Pixel.png");
        var heroIcon = Frames("Hero/herochar_idle_anim_strip_4.png")[0];
        var chestIcon = Frames("Props/loot_box_anim_strip_12.png")[0];
        Legend(heroIcon, Color.white, "Bạn");
        Legend(One("UI/Icons/Sprout.png"), Color.white, "Chuông nghỉ");
        Legend(One("UI/Icons/Bag.png"), Color.white, "Quầy hàng");
        Legend(One("UI/Icons/Lock.png"), Color.white, "Cửa ra");
        Legend(One("UI/Icons/Sword.png"), Color.white, "Thủ Hộ");
        Legend(chestIcon, Color.white, "Rương");
        Legend(pixel, new Color(0.55f, 0.38f, 0.7f), "Bí mật");
        Txt(frame, "Help", "M / Tab / Esc để đóng", 24f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 132f), new Vector2(600f, 36f), TextAlignmentOptions.Center).color = new Color(1f, 0.93f, 0.76f, 0.6f);

        var ms = panelGo.transform.parent.gameObject.AddComponent<MapScreen>();
        ms.root = panelGo;
        ms.area = area;
        ms.pixel = pixel;
        ms.roomLabel = roomLabel;
        ms.stats = stats;
        ms.iconCheckpoint = One("UI/Icons/Sprout.png");
        ms.iconShop = One("UI/Icons/Bag.png");
        ms.iconExit = One("UI/Icons/Lock.png");
        ms.iconBoss = One("UI/Icons/Sword.png");
        ms.iconChest = chestIcon;
        ms.iconChestOpen = One("Props/loot_box_open.png");
        ms.iconPlayer = heroIcon;
    }

    static void BuildPause(GameObject canvasGo, Transform root)
    {
        var holder = Stretch("Pause", root);
        var panel = Stretch("PausePanel", holder);
        var dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.02f, 0.05f, 0.72f);
        var title = Txt(panel, "Title", "TẠM DỪNG", 80f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -110f), new Vector2(800f, 100f), TextAlignmentOptions.Left);
        TitleStyle(title, false);
        title.characterSpacing = 10f;
        Panel(panel, "Line", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(154f, -214f), new Vector2(420f, 5f), Gold);
        var list = Rect("Buttons", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -270f), new Vector2(440f, 600f));
        var bResume = MenuButton(list, "Tiếp tục", 0f);
        var bMap = MenuButton(list, "Bản đồ", -92f);
        var bSettings = MenuButton(list, "Cài đặt", -184f);
        var bControls = MenuButton(list, "Điều khiển", -276f);
        var bMenu = MenuButton(list, "Về menu chính", -368f);

        var card = Board(panel, "StatsCard", "", new Vector2(720f, 560f), out var cardGo, 0f);
        ((RectTransform)cardGo.transform.parent).SetAsFirstSibling();
        var cardFrame = (RectTransform)card;
        cardFrame.anchorMin = cardFrame.anchorMax = new Vector2(1f, 0.5f);
        cardFrame.pivot = new Vector2(1f, 0.5f);
        cardFrame.anchoredPosition = new Vector2(-150f, -20f);
        var area = Txt(card, "Area", "", 40f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(600f, 110f), TextAlignmentOptions.Center);
        area.textWrappingMode = TextWrappingModes.Normal;
        var stats = Txt(card, "Stats", "", 32f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(560f, 320f), TextAlignmentOptions.TopLeft);
        stats.lineSpacing = 14f;
        stats.textWrappingMode = TextWrappingModes.NoWrap;
        stats.text = "";

        var settings = BuildSettings(holder, false, out var settingsPanel, out var settingsFirst, out var settingsBack);
        var controlsPanel = BuildControls(holder, out var controlsBack);
        var confirm = BuildConfirm(holder);
        settings.confirm = confirm;

        var pm = canvasGo.AddComponent<PauseMenu>();
        pm.panel = panel.gameObject;
        pm.resume = bResume;
        pm.map = bMap;
        pm.settings = bSettings;
        pm.controls = bControls;
        pm.toMenu = bMenu;
        pm.areaText = area;
        pm.statsText = stats;
        pm.settingsPanel = settingsPanel;
        pm.controlsPanel = controlsPanel;
        pm.settingsFirst = settingsFirst;
        pm.settingsBack = settingsBack;
        pm.controlsBack = controlsBack;
        pm.confirm = confirm;
    }

    static void BuildLevelComplete(Transform root, string levelLabel)
    {
        var frame = Board(root, "LevelComplete", "", new Vector2(1180f, 980f), out var panelGo, 0.75f);
        var group = panelGo.AddComponent<CanvasGroup>();
        var top = Txt(frame, "Top", "HOÀN THÀNH " + levelLabel, 38f, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(900f, 56f), TextAlignmentOptions.Center);
        top.verticalAlignment = VerticalAlignmentOptions.Geometry;
        TitleStyle(top);
        top.characterSpacing = 12f;
        var title = Txt(frame, "Title", "Dòng suối đã thông", 64f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1000f, 90f), TextAlignmentOptions.Center);
        title.color = Gold;
        TitleStyle(title, false);
        var sub = Txt(frame, "Subtitle", "", 28f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -222f), new Vector2(1000f, 40f), TextAlignmentOptions.Center);
        sub.color = new Color(0.8f, 0.9f, 0.78f);
        var left = Txt(frame, "StatsLeft", "", 34f, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -280f), new Vector2(460f, 380f), TextAlignmentOptions.TopRight);
        left.lineSpacing = 4f;
        var right = Txt(frame, "StatsRight", "", 34f, new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(30f, -280f), new Vector2(460f, 380f), TextAlignmentOptions.TopLeft);
        right.lineSpacing = 4f;
        var rank = Txt(frame, "Rank", "", 34f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 262f), new Vector2(1000f, 50f), TextAlignmentOptions.Center);
        var toMenu = MenuButton(frame, "Về menu chính", 0f);
        var stay = MenuButton(frame, "Khám phá tiếp", 0f);
        Place((RectTransform)toMenu.transform, new Vector2(0.5f, 0f), new Vector2(-220f, 175f), new Vector2(400f, 76f));
        Place((RectTransform)stay.transform, new Vector2(0.5f, 0f), new Vector2(220f, 175f), new Vector2(400f, 76f));
        toMenu.navigation = new Navigation { mode = Navigation.Mode.Horizontal };
        stay.navigation = new Navigation { mode = Navigation.Mode.Horizontal };
        var lc = panelGo.transform.parent.gameObject.AddComponent<LevelComplete>();
        lc.root = panelGo;
        lc.group = group;
        lc.title = title;
        lc.subtitle = sub;
        lc.statsLeft = left;
        lc.statsRight = right;
        lc.rank = rank;
        lc.toMenu = toMenu;
        lc.stay = stay;
    }
}

public static class MainMenuBuilder
{
    public const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string Template = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

    public const string GameTitle = "ẤN NGUYÊN TỐ";
    public const string GameSubtitle = "HỒI SINH CÂY THẾ GIỚI";
    public const string Version = "1.0.0";
    public const string Studio = "Nguyễn Văn Dũng GA04";
    public const string Year = "2026";

    [MenuItem("Tools/Game/4. Dựng Menu chính", priority = 3)]
    public static void Build()
    {
        if (GameFont == null) ProjectSetup.Prepare();
        HudBuilder.UseGameFontAsDefault();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art + "/UI/Panels" }))
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);

        if (File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        EnsureFolder("Assets/Scenes");
        if (!AssetDatabase.CopyAsset(Template, ScenePath))
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single), ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;

        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var canvasGo = new GameObject("Canvas Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGo.transform;

        var bgHolder = Stretch("Background", root);
        var bg = Img(bgHolder, "Image", One("UI/Backgrounds/Menu_Background.png"), Vector2.zero, new Vector2(1920f, 1080f));
        bg.preserveAspect = false;
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1672f / 941f;
        bg.gameObject.AddComponent<UISlowZoom>();
        Shade(root, "ShadeLeft", 0f, 760f, 0.5f);
        Shade(root, "ShadeMid", 760f, 960f, 0.28f);
        Shade(root, "ShadeEdge", 960f, 1120f, 0.12f);
        var ff = Stretch("Fireflies", root).gameObject.AddComponent<MenuFireflies>();
        ff.sprite = One("Props/Pixel.png");

        var hero = Img(root, "Hero", One("Hero/herochar_idle_anim_strip_4.png"), new Vector2(880f, 128f), new Vector2(128f, 128f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
        var ha = hero.gameObject.AddComponent<UIImageAnimator>();
        ha.image = hero;
        ha.frames = Frames("Hero/herochar_idle_anim_strip_4.png");
        ha.fps = 6f;
        var seed = Img(root, "Seed", One("UI/Icons/Seed_Water.png"), new Vector2(470f, 300f), new Vector2(72f, 72f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f));
        seed.gameObject.AddComponent<UIBob>().amplitude = 10f;

        var titleRt = Rect("Title", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, -95f), new Vector2(1000f, 260f));
        var titleGroup = titleRt.gameObject.AddComponent<CanvasGroup>();
        var titleText = Txt(titleRt, "Name", GameTitle, 120f, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1000f, 140f), TextAlignmentOptions.Left);
        titleText.color = Cream;
        TitleStyle(titleText, false);
        titleText.characterSpacing = 6f;
        var line = Img(titleRt, "Line", One("Props/Pixel.png"), new Vector2(4f, -150f), new Vector2(560f, 6f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        line.preserveAspect = false;
        line.color = Gold;
        var sub = Txt(titleRt, "Subtitle", GameSubtitle, 40f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(4f, -168f), new Vector2(1000f, 56f), TextAlignmentOptions.Left);
        sub.color = Gold;
        TitleStyle(sub, false);
        sub.characterSpacing = 12f;
        Level1Patch.StyleLogo(titleText, sub);
        titleRt.gameObject.AddComponent<UIBob>().amplitude = 5f;

        var press = Txt(root, "PressStart", "Nhấn phím bất kỳ để bắt đầu", 40f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 170f), new Vector2(1000f, 60f), TextAlignmentOptions.Center);
        press.color = Cream;
        var pressGroup = press.gameObject.AddComponent<CanvasGroup>();
        press.gameObject.AddComponent<UIPulse>().group = pressGroup;

        var mainRoot = Stretch("Main", root);
        var mainGroup = mainRoot.gameObject.AddComponent<CanvasGroup>();
        var panel = Rect("Buttons", mainRoot, new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(150f, 150f), new Vector2(440f, 600f));
        var bContinue = MenuButton(panel, "Tiếp tục", 0f);
        var info = Txt(panel, "ContinueInfo", "", 24f, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -86f), new Vector2(900f, 34f), TextAlignmentOptions.Left);
        info.color = new Color(1f, 0.93f, 0.76f, 0.85f);
        var bNew = MenuButton(panel, "Chơi mới", -130f);
        var bSettings = MenuButton(panel, "Cài đặt", -222f);
        var bControls = MenuButton(panel, "Điều khiển", -314f);
        var bCredits = MenuButton(panel, "Ghi công", -406f);
        var bQuit = MenuButton(panel, "Thoát game", -498f);

        var help = Txt(root, "Help", "↑ ↓  chọn   ·   Enter  xác nhận   ·   Esc  quay lại   ·   ← →  đổi giá trị", 26f,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 26f), new Vector2(1100f, 40f), TextAlignmentOptions.Left);
        help.color = new Color(1f, 0.95f, 0.85f, 0.75f);
        var ver = Txt(root, "Version", "Phiên bản " + Version + "   ·   © " + Year + " " + Studio, 24f,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 26f), new Vector2(900f, 40f), TextAlignmentOptions.Right);
        ver.color = new Color(1f, 0.95f, 0.85f, 0.7f);

        var settings = UiKit.BuildSettings(root, true, out var settingsPanel, out var settingsFirst, out var settingsBack);
        var controlsPanel = UiKit.BuildControls(root, out var controlsBack);
        var creditsPanel = BuildCredits(root, out var creditsBack);
        var confirm = UiKit.BuildConfirm(root);
        settings.confirm = confirm;

        UiKit.AddCursor(canvasGo, root);

        var black = Img(Stretch("Blackout", root), "Black", One("Props/Pixel.png"), Vector2.zero, Vector2.zero);
        Fill(black.rectTransform);
        black.color = Color.black;
        black.raycastTarget = false;
        var blackGroup = black.gameObject.AddComponent<CanvasGroup>();
        blackGroup.blocksRaycasts = false;

        var menu = canvasGo.AddComponent<MainMenu>();
        menu.blackout = blackGroup;
        menu.title = titleGroup;
        menu.pressStart = pressGroup;
        menu.mainGroup = mainGroup;
        menu.mainPanel = panel;
        menu.continueButton = bContinue;
        menu.newGameButton = bNew;
        menu.settingsButton = bSettings;
        menu.controlsButton = bControls;
        menu.creditsButton = bCredits;
        menu.quitButton = bQuit;
        menu.continueInfo = info;
        menu.settingsPanel = settingsPanel;
        menu.controlsPanel = controlsPanel;
        menu.creditsPanel = creditsPanel;
        menu.settingsFirst = settingsFirst;
        menu.settingsBack = settingsBack;
        menu.controlsBack = controlsBack;
        menu.creditsBack = creditsBack;
        menu.settings = settings;
        menu.confirm = confirm;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        AudioAssigner.Assign(ScenePath);
        Debug.Log("[Menu] Đã dựng " + ScenePath);
    }

    public static void BuildFromCommandLine() => Build();

    static void AddToBuildSettings()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath && !s.path.EndsWith("SampleScene.unity")).ToList();
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        if (!list.Any(s => s.path == Level1Builder.ScenePath) && File.Exists(Level1Builder.ScenePath))
            list.Insert(1, new EditorBuildSettingsScene(Level1Builder.ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }


    static GameObject BuildCredits(Transform root, out Button back)
    {
        var board = Board(root, "CreditsPanel", "GHI CÔNG", new Vector2(1240f, 960f), out var panelGo);
        var viewport = Rect("Viewport", board, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1040f, 600f));
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect("Content", viewport, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 1500f));
        string g = "<color=#FFCC52>", e = "</color>";
        string body =
            "<size=56>" + GameTitle + "</size>\n<size=34>" + GameSubtitle + "</size>\n\n\n" +
            g + "THIẾT KẾ & PHÁT TRIỂN" + e + "\n" + Studio + "\n\n" +
            g + "THIẾT KẾ MÀN CHƠI · LẬP TRÌNH" + e + "\n" + Studio + "\n\n" +
            g + "ĐỒ HỌA" + e + "\nPlatformer Metroidvania Asset Pack v1.01\ncủa o_lobster  —  o-lobster.itch.io\n\nBộ mở rộng Người Giữ Mầm V4\n(Thủ Hộ, giao diện, hiệu ứng, nền)\n\n" +
            g + "ÂM THANH & ÂM NHẠC" + e + "\nHiệu ứng và nhạc ngắn: Kenney (kenney.nl), CC0\nNhạc nền: OpenGameArt.org\n\n" +
            g + "PHÔNG CHỮ" + e + "\nGNU Unifont — SIL Open Font License 1.1\nunifoundry.com\n\nDejaVu Sans — DejaVu Fonts License\n\n" +
            g + "CÔNG CỤ" + e + "\nUnity 6\n\n" +
            g + "LẤY CẢM HỨNG TỪ" + e + "\nMomodora: Reverie Under the Moonlight\n(Bombservice)\n\n\n" +
            "<size=40>Cảm ơn bạn đã chơi!</size>\n\n© " + Year + " " + Studio;
        var txt = Txt(content, "Text", body, 32f, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, 1500f), TextAlignmentOptions.Top);
        txt.color = Cream;
        txt.textWrappingMode = TextWrappingModes.Normal;
        txt.lineSpacing = 8f;
        var scroll = panelGo.AddComponent<AutoScroll>();
        scroll.content = content;
        scroll.viewport = viewport;
        back = WideButton(board, "Quay lại", -800f, Cream);
        return panelGo;
    }


    public static void ShootMenu()
    {
        string dir = null;
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-shotDir") dir = args[i + 1];
        dir = dir ?? Path.GetFullPath("Library/LevelShots");
        Directory.CreateDirectory(dir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var go = new GameObject("ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        var menu = canvas.GetComponent<MainMenu>();
        menu.blackout.alpha = 0f;
        menu.continueInfo.text = "Màn 1 · Suối Rêu   ·   Ấn 1/4   ·   126 xu   ·   0:24:51";
        var cursor = canvas.transform.Find("Cursor");

        void Show(string state)
        {
            menu.pressStart.gameObject.SetActive(state == "press");
            menu.mainGroup.alpha = state == "press" ? 0f : state == "main" ? 1f : 0.25f;
            menu.settingsPanel.SetActive(state == "settings");
            menu.controlsPanel.SetActive(state == "controls");
            menu.creditsPanel.SetActive(state == "credits");
            menu.confirm.root.SetActive(state == "confirm");
            if (state == "confirm") menu.confirm.message.text = "Bắt đầu hành trình mới?\nTiến trình đã lưu sẽ bị xóa.";
            var target = state == "main" ? menu.continueButton.transform : state == "settings" ? menu.settingsFirst.transform : null;
            cursor.gameObject.SetActive(target != null);
            if (target != null)
            {
                var rt = (RectTransform)target;
                var corners = new Vector3[4];
                Canvas.ForceUpdateCanvases();
                rt.GetWorldCorners(corners);
                cursor.position = (corners[0] + corners[1]) * 0.5f;
                ((RectTransform)cursor).anchoredPosition += Vector2.left * 26f;
            }
            if (state == "settings")
            {
                foreach (var sel in menu.settingsPanel.GetComponentsInChildren<OptionSelector>(true))
                    sel.valueText.text = sel.name == "Độ phân giải" ? "‹  1920 × 1080  ›" : "‹  Bật  ›";
            }
            if (state == "credits")
                ((RectTransform)menu.creditsPanel.GetComponent<AutoScroll>().content).anchoredPosition = new Vector2(0f, 0f);
        }

        foreach (var s in new[] { "press", "main", "settings", "controls", "credits", "confirm" })
        {
            Show(s);
            LevelSnapshot.RenderScreen(cam, canvas, Path.Combine(dir, "menu_" + s + ".png"));
        }
        Object.DestroyImmediate(go);
        Debug.Log("[Menu] Đã chụp ảnh menu vào " + dir);
    }
}
