using System.Collections.Generic;
using System.IO;
using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class FxForge
{
    const string Dir = "Assets/_Project/Art/FX/Water/";

    public static void EnsureAll()
    {
        bool any = false;
        for (int i = 0; i < 4; i++) any |= Write("Bubble_0" + i, 8, (x, y) => BubblePixel(i, x, y));
        for (int i = 0; i < 2; i++) any |= Write("Urchin_0" + i, 20, (x, y) => UrchinPixel(i, x, y));
        any |= Write("../Earth/Boulder_00", 24, BoulderPixel);
        any |= WriteRect("../Earth/Arrow_00", 16, 5, ArrowPixel);
        any |= Write("../Earth/WallCrack_00", 16, CrackPixel);
        any |= Write("../Earth/Empty_00", 4, (x, y) => Clear);
        any |= Write("../Wind/DangerRing_00", 32, RingPixel);
        any |= WriteRect("../Wind/StormCloud_00", 40, 20, CloudPixel);
        for (int i = 0; i < 2; i++) any |= WriteRect("../Wind/Lightning_0" + i, 12, 32, (x, y) => BoltPixel(i, x, y));
        for (int i = 0; i < 2; i++) any |= Write("../Fire/Fireball_0" + i, 12, (x, y) => FireballPixel(i, x, y));
        any |= Write("../Fire/HeatPlate_00", 16, HeatPlatePixel);
        for (int i = 0; i < 2; i++)
        {
            any |= WriteRect("../Finale/BounceFlower_0" + i, 24, 14, (x, y) => FlowerPixel(i, x, y));
            any |= Write("../Finale/SporePod_0" + i, 16, (x, y) => PodPixel(i, x, y));
        }
        any |= Write("../Finale/CorruptSeed_00", 12, SeedPixel);
        any |= WriteRect("../Finale/TendrilSeg_00", 16, 8, TendrilPixel);
        any |= Write("../Finale/TendrilKnot_00", 16, KnotPixel);
        any |= Write("../Finale/Bramble_00", 16, BramblePixel);
        any |= Write("../Finale/SealStone_00", 16, SealStonePixel);
        any |= WriteRect("../Finale/SourceSky_00", 8, 128, SkyPixel);
        var layered = new System.Collections.Generic.List<string>();
        foreach (var el in new[] { "Water", "Earth", "Wind", "Fire" })
            foreach (var ly in new[] { "Far", "Mid", "Near" })
            {
                string src = "Assets/_Project/Art/Backgrounds/Parallax/" + el + "/" + el + "_" + ly + ".png";
                string dst = "Assets/_Project/Art/Backgrounds/Source/" + el + "_" + ly + ".png";
                layered.Add(dst);
                if (File.Exists(dst) || !File.Exists(src)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(src, dst);
                any = true;
            }
        foreach (var el in new[] { "Water", "Earth", "Wind", "Fire" })
            foreach (var ly in new[] { "Far", "Mid", "Near" })
            {
                string src = "Assets/_Project/Art/Backgrounds/Source/" + el + "_" + ly + ".png";
                any |= Crop(src, "../../Backgrounds/Source/" + el + "_" + ly + "_T", (x, y) => x >= 8 && x <= 1015);
                layered.Add("Assets/_Project/Art/Backgrounds/Source/" + el + "_" + ly + "_T.png");
            }
        for (int i = 0; i < 4; i++)
            any |= Crop("Assets/_Project/Art/FX/Fire/FireJet_0" + i + ".png", "../Fire/VentFlame_0" + i,
                (x, rowTop) => rowTop <= 48 && (rowTop < 44 || (x >= 26 && x <= 37)));
        for (int i = 0; i < 4; i++)
        {
            any |= Crop("Assets/_Project/Art/FX/Wind/WindGust_0" + i + ".png", "../Wind/GustStreak_0" + i, (x, y) => true);
            any |= Crop("Assets/_Project/Art/FX/Wind/WingTrail_0" + i + ".png", "../Wind/Feather_0" + i, (x, y) => true);
            any |= Crop("Assets/_Project/Art/FX/Wind/Updraft_0" + i + ".png", "../Wind/UpdraftWisp_0" + i, (x, y) => true);
        }
        any |= Crop("Assets/_Project/Art/Props/Mech/Expansion/Wind_UpdraftFX.png", "../Wind/WindColumn_00", (x, y) => true);
        if (any) AssetDatabase.Refresh();
        var single = new System.Collections.Generic.List<string>();
        for (int i = 0; i < 4; i++)
        {
            single.Add("Assets/_Project/Art/FX/Fire/VentFlame_0" + i + ".png");
            single.Add("Assets/_Project/Art/FX/Wind/GustStreak_0" + i + ".png");
            single.Add("Assets/_Project/Art/FX/Wind/Feather_0" + i + ".png");
            single.Add("Assets/_Project/Art/FX/Wind/UpdraftWisp_0" + i + ".png");
        }
        single.Add("Assets/_Project/Art/FX/Wind/WindColumn_00.png");
        foreach (var el in new[] { "Water", "Earth", "Wind", "Fire" })
            foreach (var ly in new[] { "Far", "Mid", "Near" })
            {
                single.Add("Assets/_Project/Art/Backgrounds/Source/" + el + "_" + ly + ".png");
                single.Add("Assets/_Project/Art/Backgrounds/Source/" + el + "_" + ly + "_T.png");
            }
        foreach (var path in single)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && imp.spriteImportMode != SpriteImportMode.Single)
            {
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.SaveAndReimport();
            }
        }
    }

    static bool Crop(string src, string name, System.Func<int, int, bool> keep)
    {
        if (!File.Exists(src)) return false;
        var s = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        s.LoadImage(File.ReadAllBytes(src));
        int w = s.width, h = s.height;
        var px = s.GetPixels();
        Object.DestroyImmediate(s);
        return WriteRect(name, w, h, (x, y) => keep(x, h - 1 - y) ? px[y * w + x] : Clear);
    }

    static bool Write(string name, int n, System.Func<int, int, Color> pixel) => WriteRect(name, n, n, pixel);

    static bool WriteRect(string name, int w, int h, System.Func<int, int, Color> pixel)
    {
        string path = Dir + name + ".png";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, pixel(x, y));
        var png = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);
        if (File.Exists(path) && System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), png)) return false;
        File.WriteAllBytes(Path.GetFullPath(path), png);
        return true;
    }

    static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

    static Color BubblePixel(int frame, int x, int y)
    {
        float cx = 3.5f, cy = 3.5f;
        float dx = x - cx, dy = y - cy;
        if (frame == 3)
        {
            bool dot = (Mathf.Abs(dx) < 0.6f && Mathf.Abs(Mathf.Abs(dy) - 2.5f) < 0.6f) || (Mathf.Abs(dy) < 0.6f && Mathf.Abs(Mathf.Abs(dx) - 2.5f) < 0.6f);
            return dot ? new Color(1f, 1f, 1f, 0.85f) : Clear;
        }
        float r = 1.6f + frame;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > r + 0.35f) return Clear;
        if (frame > 0 && dx < -0.5f && dy > 0.5f && Mathf.Abs(d - (r - 1.1f)) < 0.6f) return Color.white;
        if (d > r - 0.75f) return new Color(1f, 1f, 1f, 0.95f);
        return new Color(1f, 1f, 1f, 0.22f);
    }

    static Color BoulderPixel(int x, int y)
    {
        float c = 11.5f, dx = x - c, dy = y - c;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > 11.6f) return Clear;
        var outline = new Color(0.16f, 0.11f, 0.09f);
        if (d > 10.6f) return outline;
        var baseC = new Color(0.47f, 0.4f, 0.35f);
        var light = new Color(0.62f, 0.55f, 0.47f);
        var dark = new Color(0.33f, 0.27f, 0.23f);
        if (Mathf.Abs(dy - 0.6f * dx - 1f) < 0.6f && dx > -6f && dx < 4f) return outline;
        if (Mathf.Abs(dx + 0.3f * dy - 5f) < 0.55f && dy < 2f && dy > -7f) return outline;
        if (dx < -2f && dy > 2f && d < 8.5f) return light;
        if (dx + dy < -6f) return dark;
        return baseC;
    }

    static Color CrackPixel(int x, int y)
    {
        int[] path = { 3, 4, 4, 5, 6, 6, 7, 8, 8, 9, 10, 9, 10, 11, 12, 12 };
        var dark = new Color(0.08f, 0.04f, 0.05f, 0.9f);
        var light = new Color(1f, 0.85f, 0.7f, 0.35f);
        if (x == path[y]) return dark;
        if (x == path[y] + 1) return light;
        if (y >= 9 && y <= 12 && x == 15 - y + 1) return dark;
        if (y >= 3 && y <= 5 && x == path[y] - (y - 2)) return dark;
        return Clear;
    }

    static Color CloudPixel(int x, int y)
    {
        float best = 9f;
        float[,] puffs = { { 9f, 8f, 6.5f }, { 18f, 11f, 8f }, { 28f, 9.5f, 7f }, { 34f, 6.5f, 5f }, { 20f, 5.5f, 6f } };
        for (int i = 0; i < puffs.GetLength(0); i++)
        {
            float dx = x - puffs[i, 0], dy = y - puffs[i, 1];
            best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy) - puffs[i, 2]);
        }
        if (y < 2 || best > 0.4f) return Clear;
        if (best > -1.2f) return new Color(0.2f, 0.18f, 0.28f);
        float shade = Mathf.Clamp01((y - 3f) / 14f);
        var c = Color.Lerp(new Color(0.36f, 0.34f, 0.48f), new Color(0.62f, 0.6f, 0.74f), shade);
        if (((x * 7 + y * 3) % 11) == 0) c = Color.Lerp(c, Color.white, 0.15f);
        return c;
    }

    static Color BoltPixel(int frame, int x, int y)
    {
        float t = y / 32f;
        float zig = frame == 0 ? Mathf.Sin(t * Mathf.PI * 2f) * 3.2f + Mathf.Sin(t * Mathf.PI * 6f) * 1.2f
                               : -Mathf.Sin(t * Mathf.PI * 2f) * 3f + Mathf.Sin(t * Mathf.PI * 4f) * 1.5f;
        float d = Mathf.Abs(x - (5.5f + zig));
        if (d < 0.8f) return Color.white;
        if (d < 1.7f) return new Color(1f, 0.97f, 0.6f);
        if (d < 3.2f) return new Color(0.55f, 0.85f, 1f, 0.55f);
        return Clear;
    }

    static Color RingPixel(int x, int y)
    {
        float dx = x - 15.5f, dy = y - 15.5f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > 15.6f) return Clear;
        if (d > 14.1f) return Color.white;
        return new Color(1f, 1f, 1f, 0.25f);
    }

    static Color FireballPixel(int frame, int x, int y)
    {
        float dx = x - 5.5f, dy = y - 5.5f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        float core = frame == 0 ? 2f : 2.6f;
        if (d > 5.6f) return Clear;
        if (d > 4.7f) return new Color(0.55f, 0.1f, 0.05f, 0.9f);
        if (d > 3.6f) return new Color(1f, 0.38f, 0.08f);
        if (d > core) return new Color(1f, 0.72f, 0.2f);
        return new Color(1f, 0.97f, 0.8f);
    }

    static Color HeatPlatePixel(int x, int y)
    {
        var edge = new Color(0.32f, 0.32f, 0.34f);
        var face = new Color(0.78f, 0.78f, 0.8f);
        var slot = new Color(0.42f, 0.42f, 0.45f);
        var rivet = new Color(0.95f, 0.95f, 0.97f);
        if (y == 15 || y == 0 || x == 0 || x == 15) return edge;
        if ((x == 2 || x == 13) && (y == 2 || y == 13)) return rivet;
        if ((y == 5 || y == 9 || y == 12) && x >= 3 && x <= 12) return slot;
        return face;
    }

    static Color FlowerPixel(int frame, int x, int y)
    {
        var stem = new Color(0.2f, 0.45f, 0.2f);
        var leaf = new Color(0.45f, 0.8f, 0.3f);
        var petal = new Color(1f, 0.85f, 0.35f);
        var petalDark = new Color(0.85f, 0.5f, 0.2f);
        var core = new Color(1f, 1f, 0.8f);
        float cx = 11.5f;
        if (y <= 2) return Mathf.Abs(x - cx) < 9f - y ? (y == 0 ? stem : leaf) : Clear;
        if (frame == 0)
        {
            float dx = (x - cx) / 6f, dy = (y - 6f) / 3.6f;
            float d = dx * dx + dy * dy;
            if (d > 1f) return Mathf.Abs(x - cx) < 1f && y < 4 ? stem : Clear;
            if (d > 0.7f) return petalDark;
            return d < 0.18f ? core : petal;
        }
        float ex = (x - cx) / 11f, ey = (y - 5f) / 4.2f;
        float e = ex * ex + ey * ey;
        if (e > 1f) return Clear;
        if (e > 0.75f) return petalDark;
        if (Mathf.Abs(x - cx) < 2.2f && Mathf.Abs(y - 6f) < 2f) return core;
        return ((x + y) % 5 == 0) ? petalDark : petal;
    }

    static Color PodPixel(int frame, int x, int y)
    {
        float dx = (x - 7.5f) / 6.5f, dy = (y - 7.5f) / 7f;
        float d = dx * dx + dy * dy;
        if (d > 1f) return Clear;
        var outline = new Color(0.12f, 0.04f, 0.14f);
        var shell = new Color(0.38f, 0.15f, 0.42f);
        var vein = new Color(0.85f, 0.35f, 0.7f);
        var glow = new Color(1f, 0.75f, 1f);
        if (d > 0.78f) return outline;
        if (frame == 1 && Mathf.Abs(x - 7.5f) < 2.2f && y > 3 && y < 12) return Mathf.Abs(x - 7.5f) < 1.1f ? Color.white : glow;
        if (x == 7 || x == 8 || (y == 10 && x > 3 && x < 12)) return vein;
        return shell;
    }

    static Color SeedPixel(int x, int y)
    {
        float dx = x - 5.5f, dy = y - 5f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (y >= 10 && (x == 5 || x == 6)) return new Color(0.4f, 0.7f, 0.3f);
        if (d > 5.2f) return Clear;
        if (d > 4.3f) return new Color(0.15f, 0.05f, 0.16f);
        if ((x == 4 && y == 6) || (x == 7 && y == 4) || (x == 5 && y == 3)) return new Color(1f, 0.55f, 0.85f);
        return d < 2f ? new Color(0.55f, 0.25f, 0.58f) : new Color(0.42f, 0.18f, 0.45f);
    }

    static Color TendrilPixel(int x, int y)
    {
        var body = new Color(0.4f, 0.16f, 0.42f);
        var dark = new Color(0.15f, 0.05f, 0.17f);
        var thorn = new Color(0.95f, 0.75f, 0.95f);
        if (y >= 3 && y <= 4) return x % 4 == 0 ? dark : body;
        if (y == 2 || y == 5) return dark;
        if (y == 6 && (x % 8 == 2)) return thorn;
        if (y == 7 && (x % 8 == 2)) return thorn;
        if (y == 1 && (x % 8 == 6)) return thorn;
        if (y == 0 && (x % 8 == 6)) return thorn;
        return Clear;
    }

    static Color KnotPixel(int x, int y)
    {
        float dx = x - 7.5f, dy = y - 7.5f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > 7.4f) return Clear;
        if (d > 6.4f) return new Color(0.12f, 0.04f, 0.13f);
        if (d < 2.2f) return new Color(1f, 0.5f, 0.85f);
        float a = Mathf.Atan2(dy, dx);
        return Mathf.Sin(a * 3f + d * 1.3f) > 0f ? new Color(0.45f, 0.18f, 0.48f) : new Color(0.3f, 0.1f, 0.33f);
    }

    static Color BramblePixel(int x, int y)
    {
        bool a = (x + y) % 6 <= 1, b = (x - y + 16) % 6 <= 1;
        if ((x * 7 + y * 3) % 11 == 0) return new Color(1f, 0.8f, 0.95f);
        if (a || b) return (x + y) % 2 == 0 ? new Color(0.35f, 0.12f, 0.36f) : new Color(0.22f, 0.07f, 0.24f);
        return new Color(0.1f, 0.03f, 0.11f, 0.9f);
    }

    static Color SealStonePixel(int x, int y)
    {
        if (x == 0 || y == 0 || x == 15 || y == 15) return new Color(0.18f, 0.2f, 0.24f);
        if (x == 1 || y == 14) return new Color(0.7f, 0.74f, 0.8f);
        if ((x == y && x > 3 && x < 12) || (x == 15 - y && x > 8 && x < 13)) return new Color(0.25f, 0.27f, 0.32f);
        return (x / 4 + y / 4) % 2 == 0 ? new Color(0.5f, 0.54f, 0.6f) : new Color(0.46f, 0.5f, 0.56f);
    }

    static Color SkyPixel(int x, int y)
    {
        float k = y / 127f;
        float v = Mathf.Lerp(0.95f, 0.22f, Mathf.Pow(k, 0.8f));
        return new Color(v, v, v, 1f);
    }

    static Color ArrowPixel(int x, int y)
    {
        var wood = new Color(0.55f, 0.36f, 0.2f);
        var iron = new Color(0.78f, 0.8f, 0.84f);
        var feather = new Color(0.85f, 0.25f, 0.2f);
        if (x >= 12)
        {
            int half = 15 - x;
            return Mathf.Abs(y - 2) <= half ? iron : Clear;
        }
        if (x <= 3) return (y == 0 || y == 4 || (y == 2 && x <= 1)) ? feather : (y == 2 ? wood : Clear);
        return y == 2 ? wood : Clear;
    }

    static Color UrchinPixel(int frame, int x, int y)
    {
        float c = 9.5f;
        float dx = x - c, dy = y - c;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        var body = new Color(0.32f, 0.16f, 0.42f);
        var bodyLight = new Color(0.55f, 0.3f, 0.62f);
        var outline = new Color(0.12f, 0.05f, 0.16f);
        var spike = new Color(1f, 0.9f, 0.72f);
        if (d <= 4.2f)
        {
            if (d > 3.4f) return outline;
            if (dx < -0.5f && dy > 0.5f && d < 2.6f) return bodyLight;
            if (Mathf.Abs(dx + 1f) < 0.6f && Mathf.Abs(dy + 0.5f) < 0.6f) return new Color(1f, 0.85f, 0.3f);
            if (Mathf.Abs(dx - 1.5f) < 0.6f && Mathf.Abs(dy + 0.5f) < 0.6f) return new Color(1f, 0.85f, 0.3f);
            return body;
        }
        float len = frame == 0 ? 8.2f : 9.3f;
        if (d > len) return Clear;
        float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
        float k = Mathf.Repeat(ang + 22.5f, 45f) - 22.5f;
        float half = Mathf.Lerp(16f, 3f, Mathf.InverseLerp(4f, len, d));
        if (Mathf.Abs(k) < half) return d > len - 1.2f ? Color.white : spike;
        if (Mathf.Abs(k) < half + 7f && d < 5.4f) return outline;
        return Clear;
    }
}

public static class SkillArtBuilder
{
    const string Root = "Assets/_Project/Art/CungVaAn";
    const string AssetPath = "Assets/_Project/Resources/SkillArt.asset";

    class Canvas2D
    {
        public readonly int w, h;
        public readonly Color[] px;

        public Canvas2D(int w, int h)
        {
            this.w = w; this.h = h;
            px = new Color[w * h];
        }

        public void Set(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            var d = px[y * w + x];
            float a = c.a + d.a * (1f - c.a);
            if (a <= 0f) return;
            var rgb = (c * c.a + d * d.a * (1f - c.a)) / a;
            px[y * w + x] = new Color(rgb.r, rgb.g, rgb.b, a);
        }

        public void Dot(float x, float y, Color c) => Set(Mathf.RoundToInt(x), Mathf.RoundToInt(y), c);

        public void Line(float x0, float y0, float x1, float y1, Color c)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))));
            int lx = int.MinValue, ly = int.MinValue;
            for (int i = 0; i <= n; i++)
            {
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)n)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)n));
                if (x == lx && y == ly) continue;
                lx = x; ly = y;
                Set(x, y, c);
            }
        }

        public void Disc(float cx, float cy, float r, Color c)
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Set(x, y, c);
        }

        public void Arc(float cx, float cy, float r, float from, float to, Color c)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(r * Mathf.Abs(to - from) * Mathf.Deg2Rad * 1.5f));
            int lx = int.MinValue, ly = int.MinValue;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad;
                int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * r), y = Mathf.RoundToInt(cy + Mathf.Sin(a) * r);
                if (x == lx && y == ly) continue;
                lx = x; ly = y;
                Set(x, y, c);
            }
        }
    }

    static Color C(int hex, float a = 1f) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, a);

    [MenuItem("Tools/Game/Dựng asset cung và bốn Ấn", priority = 41)]
    public static void Build()
    {
        var art = AssetDatabase.LoadAssetAtPath<SkillArt>(AssetPath);
        if (art == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            art = ScriptableObject.CreateInstance<SkillArt>();
            AssetDatabase.CreateAsset(art, AssetPath);
        }

        art.bowDraw = Set("Cung", "cung_keo", 4, 14, 22, 16, new Vector2(10f / 14f, 0.5f), 18, false, (c, i) => Bow(c, i / 3f, 0f, false));
        art.bowRelease = Set("Cung", "cung_tha", 3, 14, 22, 16, new Vector2(10f / 14f, 0.5f), 24, false, (c, i) => Bow(c, 0f, i == 0 ? 1.6f : i == 1 ? -1f : 0f, false));
        art.bowWindDraw = Set("Cung", "cung_gio_keo", 4, 14, 22, 16, new Vector2(10f / 14f, 0.5f), 18, false, (c, i) => Bow(c, i / 3f, 0f, true));
        art.bowWindRelease = Set("Cung", "cung_gio_tha", 3, 14, 22, 16, new Vector2(10f / 14f, 0.5f), 24, false, (c, i) => Bow(c, 0f, i == 0 ? 1.6f : i == 1 ? -1f : 0f, true));

        art.arrow = Set("MuiTen", "mui_ten", 1, 16, 5, 16, new Vector2(0.5f, 0.5f), 10, true, (c, i) => Arrow(c, 0, false, i));
        art.arrowWind = Set("MuiTen", "mui_ten_gio", 4, 24, 9, 16, new Vector2(16f / 24f, 0.5f), 16, true, (c, i) => Arrow(c, 8, true, i));

        art.shieldIdle = Set("AnNuoc", "khien_cho", 6, 56, 56, 32, new Vector2(0.5f, 0.5f), 8, true, (c, i) => Bubble(c, 26f, i / 6f, 1f));
        art.shieldForm = Set("AnNuoc", "khien_hien", 5, 56, 56, 32, new Vector2(0.5f, 0.5f), 16, false, (c, i) => Bubble(c, Mathf.Lerp(8f, 26f, (i + 1) / 5f), i / 6f, 0.4f + 0.6f * (i + 1) / 5f));
        art.shieldBreak = Set("AnNuoc", "khien_vo", 6, 80, 80, 32, new Vector2(0.5f, 0.5f), 18, false, (c, i) => Break(c, i / 5f));
        art.orbWater = Set("AnNuoc", "cau_nuoc", 4, 16, 16, 32, new Vector2(0.5f, 0.5f), 8, true, OrbWater);

        art.orbEarth = Set("AnDat", "cau_dat", 4, 16, 16, 32, new Vector2(0.5f, 0.5f), 8, true, OrbEarth);
        art.earthBurst = Set("AnDat", "no_dat", 6, 48, 40, 16, new Vector2(0.5f, 0.4f), 16, false, (c, i) => EarthBurst(c, i / 5f));

        art.orbWind = Set("AnGio", "cau_gio", 4, 16, 16, 32, new Vector2(0.5f, 0.5f), 10, true, OrbWind);
        art.windBurst = Set("AnGio", "luong_gio", 5, 32, 32, 16, new Vector2(0.5f, 0.5f), 20, false, (c, i) => WindBurst(c, i / 4f));

        art.orbFire = Set("AnLua", "cau_lua", 4, 16, 16, 32, new Vector2(0.5f, 0.5f), 10, true, OrbFire);
        art.flame = Set("AnLua", "lua_chay", 6, 16, 24, 16, new Vector2(0.5f, 0.08f), 12, true, (c, i) => Flame(c, i / 6f, 1f));
        art.ignite = Set("AnLua", "lua_bung", 5, 32, 32, 16, new Vector2(0.5f, 0.35f), 18, false, (c, i) => Ignite(c, i / 4f));

        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();
        Debug.Log("[SkillArt] xong: " + Root);
    }

    public static void BuildFromCommandLine()
    {
        Build();
        EditorApplication.Exit(0);
    }

    static Sprite[] Set(string folder, string name, int count, int w, int h, int ppu, Vector2 pivot, int fps, bool loop, Action<Canvas2D, int> draw)
    {
        string dir = Root + "/" + folder;
        Directory.CreateDirectory(dir);
        var sprites = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            var c = new Canvas2D(w, h);
            draw(c, i);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(c.px);
            tex.Apply();
            string path = dir + "/" + name + "_" + i.ToString("00") + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spritePixelsPerUnit = ppu;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.filterMode = FilterMode.Point;
            s.mipmapEnabled = false;
            s.alphaIsTransparency = true;
            s.wrapMode = TextureWrapMode.Clamp;
            s.npotScale = TextureImporterNPOTScale.None;
            imp.SetTextureSettings(s);
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        Clip(dir + "/" + name + ".anim", sprites, fps, loop);
        return sprites;
    }

    static void Clip(string path, Sprite[] sprites, int fps, bool loop)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool fresh = clip == null;
        if (fresh) clip = new AnimationClip();
        clip.frameRate = fps;
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < sprites.Length; i++) keys.Add(new ObjectReferenceKeyframe { time = i / (float)fps, value = sprites[i] });
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        var set = AnimationUtility.GetAnimationClipSettings(clip);
        set.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, set);
        if (fresh) AssetDatabase.CreateAsset(clip, path);
        else EditorUtility.SetDirty(clip);
    }

    static void Bow(Canvas2D c, float pull, float snap, bool wind)
    {
        Color wood = wind ? C(0x4FA586) : C(0x9E6633), dark = wind ? C(0x23604F) : C(0x5C381C);
        Color grip = wind ? C(0xD6FFE9) : C(0xCC9940), str = wind ? C(0xE8FFF4) : C(0xF2EDD9);
        float tip = 7f - pull;
        for (int y = 0; y < 22; y++)
        {
            float k = (y - 10.5f) / 10.5f;
            int x = Mathf.RoundToInt(11f - (4f + pull) * k * k);
            if (wind) { c.Set(x - 1, y, C(0xB8FFD9, 0.35f)); c.Set(x + 2, y, C(0xB8FFD9, 0.35f)); }
            c.Set(x, y, wood);
            c.Set(x + 1, y, dark);
        }
        for (int y = 9; y <= 12; y++) c.Set(11, y, grip);
        c.Set(Mathf.RoundToInt(tip), 0, grip);
        c.Set(Mathf.RoundToInt(tip), 21, grip);
        float nock = tip - pull * 5f + snap;
        c.Line(tip, 0, nock, 10.5f, str);
        c.Line(nock, 10.5f, tip, 21, str);
    }

    static void Arrow(Canvas2D c, int ox, bool wind, int frame)
    {
        int my = c.h / 2;
        Color shaft = wind ? C(0xCFF5E0) : C(0x9E6B38), shaftD = wind ? C(0x8FD9B6) : C(0x664224);
        Color tip = wind ? C(0xFFFFFF) : C(0xDBE0EB), tipD = wind ? C(0x9FE8C8) : C(0x808A9E);
        Color fea = wind ? C(0x5FD3A2) : C(0xD94033), feaD = wind ? C(0x2E8F6B) : C(0x8C1F1F);
        if (wind)
        {
            for (int x = 0; x < ox + 6; x++)
            {
                float a = x / (float)(ox + 6);
                float wave = Mathf.Sin((x * 0.8f) - frame * Mathf.PI * 0.5f);
                c.Dot(x, my + wave * 3f * (1f - a * 0.5f), C(0xB8FFD9, 0.15f + 0.6f * a));
                c.Dot(x, my - wave * 2f, C(0x7FE0B8, 0.1f + 0.4f * a));
            }
        }
        for (int x = 2; x <= 12; x++) c.Set(ox + x, my, x % 2 == 1 && x >= 3 && x <= 11 ? shaftD : shaft);
        for (int x = 13; x <= 15; x++) c.Set(ox + x, my, tip);
        c.Set(ox + 12, my - 1, tipD); c.Set(ox + 12, my + 1, tipD); c.Set(ox + 13, my - 1, tip); c.Set(ox + 13, my + 1, tip);
        c.Set(ox, my - 1, fea); c.Set(ox, my + 1, fea); c.Set(ox + 1, my - 1, fea); c.Set(ox + 1, my + 1, fea);
        c.Set(ox + 1, my - 2, feaD); c.Set(ox + 1, my + 2, feaD); c.Set(ox + 2, my - 1, feaD); c.Set(ox + 2, my + 1, feaD);
    }

    static void Bubble(Canvas2D c, float r, float phase, float alpha)
    {
        float cx = 27.5f, cy = 27.5f, wob = Mathf.Sin(phase * Mathf.PI * 2f) * 0.7f;
        for (int y = 0; y < c.h; y++)
            for (int x = 0; x < c.w; x++)
            {
                float dx = (x - cx) / (r + wob), dy = (y - cy) / (r - wob);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 1f) continue;
                if (d > 0.93f) c.Set(x, y, C(0xE8FBFF, 0.85f * alpha));
                else if (d > 0.82f) c.Set(x, y, C(0x8FD8FF, 0.5f * alpha));
                else c.Set(x, y, C(0x5FB8FF, (0.1f + 0.14f * d) * alpha));
            }
        float a = 140f + Mathf.Sin(phase * Mathf.PI * 2f) * 14f;
        c.Arc(cx, cy, r * 0.7f, a - 24f, a + 24f, C(0xFFFFFF, 0.85f * alpha));
        c.Arc(cx, cy, r * 0.7f - 1f, a - 14f, a + 14f, C(0xFFFFFF, 0.6f * alpha));
        c.Arc(cx, cy, r * 0.72f, a + 170f, a + 195f, C(0xCFF2FF, 0.55f * alpha));
        for (int i = 0; i < 3; i++)
        {
            float t = (phase + i / 3f) % 1f;
            c.Dot(cx + (i - 1) * r * 0.35f, cy - r * 0.5f + t * r * 0.9f, C(0xFFFFFF, 0.7f * (1f - t) * alpha));
        }
    }

    static void Break(Canvas2D c, float t)
    {
        float cx = 39.5f, cy = 39.5f, r = Mathf.Lerp(26f, 37f, t), fade = 1f - t * 0.85f;
        if (t < 0.15f) c.Disc(cx, cy, 24f, C(0xDFF6FF, 0.6f));
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f + 10f;
            float len = 30f * (1f - t * 0.7f);
            c.Arc(cx, cy, r, a, a + len, C(0xE8FBFF, fade));
            c.Arc(cx, cy, r - 1.5f, a + 3f, a + len - 3f, C(0x6FC4FF, fade * 0.8f));
        }
        for (int i = 0; i < 14; i++)
        {
            float a = (i / 14f * 360f + 17f) * Mathf.Deg2Rad;
            float d = Mathf.Lerp(14f, 36f, t) * (i % 2 == 0 ? 1f : 0.75f);
            float x = cx + Mathf.Cos(a) * d, y = cy + Mathf.Sin(a) * d - t * t * 8f;
            c.Disc(x, y, i % 3 == 0 ? 1.8f : 1.1f, C(0x9FDCFF, fade));
            c.Dot(x, y + 1f, C(0xFFFFFF, fade));
        }
    }

    static void OrbWater(Canvas2D c, int i)
    {
        float bob = i == 1 || i == 2 ? 1f : 0f;
        c.Disc(7.5f, 7.5f, 7f, C(0x4FA8FF, 0.22f));
        c.Disc(7.5f, 6f + bob * 0.5f, 4.2f, C(0x1F5FBF));
        c.Disc(7.5f, 6.3f + bob * 0.5f, 3.3f, C(0x3F9BF0));
        for (int y = 9; y <= 13; y++)
        {
            int half = Mathf.Max(0, (13 - y) / 2);
            for (int x = 7 - half; x <= 8 + half; x++) c.Set(x, y + (int)bob - 1, y > 11 ? C(0x1F5FBF) : C(0x3F9BF0));
        }
        c.Set(5 + i % 2, 7, C(0xFFFFFF)); c.Set(6, 8, C(0xCFEFFF));
    }

    static void OrbEarth(Canvas2D c, int i)
    {
        c.Disc(7.5f, 7.5f, 7f, C(0xC9964F, 0.2f));
        c.Disc(7.5f, 7.5f, 4.6f, C(0x4A301A));
        c.Disc(7.5f, 7.8f, 3.6f, C(0x8C6238));
        float a = i * 90f * Mathf.Deg2Rad + 0.6f;
        c.Disc(7.5f + Mathf.Cos(a) * 1.6f, 7.5f + Mathf.Sin(a) * 1.6f, 1.5f, C(0xBE9256));
        c.Disc(7.5f - Mathf.Cos(a) * 2f, 7.5f - Mathf.Sin(a) * 2f, 1f, C(0x6B4726));
        c.Dot(7.5f + Mathf.Cos(a) * 2f, 7.5f + Mathf.Sin(a) * 2f, C(0xF0D090));
        float b = a + 2.4f;
        c.Disc(7.5f + Mathf.Cos(b) * 6f, 7.5f + Mathf.Sin(b) * 6f, 1f, C(0xA9793F));
    }

    static void OrbWind(Canvas2D c, int i)
    {
        c.Disc(7.5f, 7.5f, 7f, C(0x8FF0C0, 0.2f));
        float spin = i * 30f;
        for (int k = 0; k < 3; k++)
        {
            float a = spin + k * 120f;
            c.Arc(7.5f, 7.5f, 5.5f, a, a + 70f, C(0xD8FFEA));
            c.Arc(7.5f, 7.5f, 4f, a + 30f, a + 100f, C(0x66D6A4));
            c.Arc(7.5f, 7.5f, 2.5f, a + 60f, a + 130f, C(0x2F9E74));
        }
        c.Disc(7.5f, 7.5f, 1.2f, C(0xFFFFFF));
    }

    static void OrbFire(Canvas2D c, int i)
    {
        c.Disc(7.5f, 7f, 7f, C(0xFF8030, 0.22f));
        float sway = i == 1 ? 1f : i == 3 ? -1f : 0f;
        c.Disc(7.5f, 5.5f, 4.2f, C(0xC4321A));
        for (int y = 6; y <= 14; y++)
        {
            float k = (y - 6) / 8f;
            float half = 4f * (1f - k), mid = 7.5f + sway * k * 2f;
            for (int x = Mathf.RoundToInt(mid - half); x <= Mathf.RoundToInt(mid + half); x++) c.Set(x, y, C(0xC4321A));
        }
        c.Disc(7.5f, 5.5f, 3f, C(0xFF8A26));
        c.Line(7.5f, 7f, 7.5f + sway * 1.5f, 11f + (i % 2), C(0xFF8A26));
        c.Disc(7.5f, 4.8f, 1.8f, C(0xFFE070));
        c.Set(7, 4, C(0xFFFFE0));
    }

    static void EarthBurst(Canvas2D c, float t)
    {
        float cx = 23.5f, cy = 16f, fade = t > 0.6f ? 1f - (t - 0.6f) / 0.45f : 1f;
        float r = Mathf.Lerp(6f, 20f, Mathf.Sqrt(t));
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * Mathf.PI * 2f + 0.35f;
            float x = cx + Mathf.Cos(a) * r, y = cy + Mathf.Sin(a) * r * 0.75f - t * t * 9f;
            float size = (i % 3 == 0 ? 3f : 2f) * (1f - t * 0.4f);
            c.Disc(x, y, size, C(0x4A301A, fade));
            c.Disc(x, y + 0.6f, size - 0.9f, C(0x9A6E3E, fade));
            c.Dot(x - 0.6f, y + size * 0.5f, C(0xE6C182, fade));
        }
        for (int i = 0; i < 7; i++)
        {
            float x = cx + (i - 3) * (3f + t * 4f);
            c.Disc(x, cy - 6f + (i % 2) * 2f + t * 4f, Mathf.Lerp(4f, 2f, t), C(0xC9A877, 0.45f * (1f - t)));
        }
        if (t < 0.35f)
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                c.Line(cx, cy, cx + Mathf.Cos(a) * (8f + t * 20f), cy + Mathf.Sin(a) * (6f + t * 14f), C(0xFFE0A0, 0.9f - t));
            }
    }

    static void WindBurst(Canvas2D c, float t)
    {
        float cx = 15.5f, cy = 15.5f, fade = 1f - t * 0.8f;
        float r = Mathf.Lerp(4f, 14f, t);
        for (int k = 0; k < 3; k++)
        {
            float a = k * 120f + t * 140f;
            c.Arc(cx, cy, r, a, a + 85f, C(0xE4FFF0, fade));
            c.Arc(cx, cy, r - 1.5f, a + 15f, a + 70f, C(0x7FE0B8, fade * 0.8f));
            c.Arc(cx, cy, r * 0.55f, a + 60f, a + 130f, C(0x4FBF92, fade * 0.7f));
        }
        for (int i = -1; i <= 1; i++) c.Line(cx + r * 0.4f, cy + i * 4f, cx + r + 2f, cy + i * 5f, C(0xCFFFE6, fade * 0.8f));
    }

    static void Flame(Canvas2D c, float phase, float size)
    {
        float w = phase * Mathf.PI * 2f;
        Layer(c, 6.5f * size, 21f * size, w, C(0xB02A14, 0.85f));
        Layer(c, 4.8f * size, 16f * size, w + 1.7f, C(0xFF7A1F, 0.95f));
        Layer(c, 3f * size, 10f * size, w + 3.1f, C(0xFFD24A));
        Layer(c, 1.5f * size, 5f * size, w + 4.2f, C(0xFFF6C8));
        float sy = (phase * 14f) % 14f;
        c.Dot(4f + Mathf.Sin(w) * 2f, 9f + sy, C(0xFFB040, 1f - sy / 14f));
        c.Dot(12f - Mathf.Sin(w) * 2f, 7f + (sy + 7f) % 14f, C(0xFF6020, 0.8f));
    }

    static void Layer(Canvas2D c, float half, float height, float wave, Color color)
    {
        float cx = (c.w - 1) * 0.5f;
        for (int y = 0; y < height + 2; y++)
        {
            float k = y / height;
            if (k > 1f) break;
            float hw = half * (k < 0.2f ? 0.65f + k * 1.75f : 1f - (k - 0.2f) / 0.8f);
            float mid = cx + Mathf.Sin(wave + k * 5f) * 2.2f * k;
            for (int x = Mathf.CeilToInt(mid - hw); x <= Mathf.FloorToInt(mid + hw); x++) c.Set(x, y + 1, color);
        }
    }

    static void Ignite(Canvas2D c, float t)
    {
        float cx = 15.5f, cy = 11f, fade = 1f - t * 0.75f;
        float r = Mathf.Lerp(4f, 13f, Mathf.Sqrt(t));
        c.Disc(cx, cy, r * (1f - t * 0.8f), C(0xFFD24A, fade * 0.8f));
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            float len = 4f * (1f - t) + 1f;
            float x0 = cx + Mathf.Cos(a) * r, y0 = cy + Mathf.Sin(a) * r + t * 5f;
            c.Line(x0, y0, x0 + Mathf.Cos(a) * len, y0 + Mathf.Sin(a) * len + len, C(i % 2 == 0 ? 0xFF8A26 : 0xE0401A, fade));
            c.Dot(x0, y0 + 1f, C(0xFFF0B0, fade));
        }
    }
}
