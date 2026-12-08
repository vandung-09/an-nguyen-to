using System.Collections;
using TMPro;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine;

public class FxDot : MonoBehaviour
{
    public Vector2 vel;
    public float gravity, life, size, drag;
    public Color c0, c1;
    public float scaleDiv = 1f;
    float age;
    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= life) { Destroy(gameObject); return; }
        float k = age / life;
        vel.y -= gravity * dt;
        if (drag > 0f) vel *= Mathf.Max(0f, 1f - drag * dt);
        transform.position += (Vector3)(vel * dt);
        transform.localScale = Vector3.one * (size / scaleDiv) * (1f - k * 0.55f);
        var c = Color.Lerp(c0, c1, k);
        c.a *= 1f - k * k;
        sr.color = c;
    }
}

public static class SigilFx
{
    static Sprite glow, pixel;

    static void Build()
    {
        if (glow != null) return;
        const int G = 32;
        var gt = new Texture2D(G, G, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < G; y++)
            for (int x = 0; x < G; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                float a = Mathf.Clamp01(1f - d); a = a * a * (d < 0.35f ? 1.6f : 1f);
                gt.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }
        gt.Apply();
        glow = Sprite.Create(gt, new Rect(0, 0, G, G), new Vector2(0.5f, 0.5f), 16f);
        var pt = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) pt.SetPixel(x, y, Color.white);
        pt.Apply();
        pixel = Sprite.Create(pt, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    public static Sprite Glow { get { Build(); return glow; } }

    public static FxDot Dot(Vector2 pos, Vector2 vel, Color c0, Color c1, float life, float size, bool soft, float gravity, SpriteRenderer like, int order = 3, float drag = 0f)
    {
        Build();
        var go = new GameObject("Fx");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = soft ? glow : pixel;
        if (!soft) go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
        if (like != null) { sr.sortingLayerID = like.sortingLayerID; sr.sortingOrder = like.sortingOrder + order; }
        else sr.sortingOrder = 30;
        var d = go.AddComponent<FxDot>();
        d.vel = vel; d.c0 = c0; d.c1 = c1; d.life = life; d.size = size; d.gravity = gravity; d.drag = drag;
        d.scaleDiv = soft ? 2f : 1f;
        go.transform.localScale = Vector3.one * (size / d.scaleDiv);
        sr.color = c0;
        return d;
    }

    public static void EarthDebris(Vector2 at, SpriteRenderer like)
    {
        for (int i = 0; i < 16; i++)
        {
            float a = Random.Range(0.1f, 0.9f) * Mathf.PI;
            var c = Color.Lerp(new Color(0.55f, 0.38f, 0.22f), new Color(0.8f, 0.62f, 0.35f), Random.value);
            Dot(at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(3f, 7f), c, new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f, 1f),
                Random.Range(0.5f, 0.9f), Random.Range(0.1f, 0.22f), false, 16f, like);
        }
    }
}

public class FrameFx : MonoBehaviour
{
    Sprite[] frames;
    float fps, age;
    bool loop;
    SpriteRenderer sr;
    Transform follow;
    Vector3 offset;

    public static FrameFx Play(Sprite[] frames, float fps, Vector2 position, SpriteRenderer like, int order = 3, bool loop = false, float scale = 1f, Transform follow = null)
    {
        var go = new GameObject("FrameFx");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        if (like != null) { sr.sortingLayerID = like.sortingLayerID; sr.sortingOrder = like.sortingOrder + order; }
        else sr.sortingOrder = 30;
        var fx = go.AddComponent<FrameFx>();
        fx.frames = frames; fx.fps = fps; fx.loop = loop; fx.sr = sr; fx.follow = follow;
        if (follow != null) fx.offset = go.transform.position - follow.position;
        return fx;
    }

    public float Duration => frames.Length / fps;

    void LateUpdate()
    {
        age += Time.deltaTime;
        if (follow != null) transform.position = follow.position + offset;
        int i = (int)(age * fps);
        if (!loop && i >= frames.Length) { Destroy(gameObject); return; }
        sr.sprite = frames[i % frames.Length];
    }
}

public class HitSpark : MonoBehaviour
{
    static Sprite pixel;

    struct Bit { public Transform t; public SpriteRenderer sr; public Vector2 v; }
    Bit[] bits;
    float age;
    float life = 0.22f;

    static Sprite Pixel()
    {
        if (pixel != null) return pixel;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        pixel = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
        return pixel;
    }

    public static void Spawn(Vector2 pos, Vector2 dir, Color color, int count = 6, float size = 1f)
    {
        var go = new GameObject("HitSpark");
        go.transform.position = pos;
        var hs = go.AddComponent<HitSpark>();
        hs.bits = new Bit[count];
        for (int i = 0; i < count; i++)
        {
            var c = new GameObject("b");
            c.transform.SetParent(go.transform, false);
            var sr = c.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel();
            sr.sortingLayerName = "Effects";
            sr.sortingOrder = 20;
            sr.color = color;
            float scale = Random.Range(0.12f, 0.26f) * size;
            c.transform.localScale = new Vector3(scale * 2f, scale, 1f);
            float ang = (Random.Range(-70f, 70f)) * Mathf.Deg2Rad;
            var d = dir.sqrMagnitude < 0.01f ? Vector2.right : dir.normalized;
            var v = new Vector2(d.x * Mathf.Cos(ang) - d.y * Mathf.Sin(ang), d.x * Mathf.Sin(ang) + d.y * Mathf.Cos(ang)) * Random.Range(3f, 7f);
            c.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
            hs.bits[i] = new Bit { t = c.transform, sr = sr, v = v };
        }
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(age / life);
        for (int i = 0; i < bits.Length; i++)
        {
            if (bits[i].t == null) continue;
            bits[i].t.position += (Vector3)(bits[i].v * Time.unscaledDeltaTime);
            bits[i].v *= 0.92f;
            var c = bits[i].sr.color;
            c.a = 1f - k;
            bits[i].sr.color = c;
        }
        if (age >= life) Destroy(gameObject);
    }
}

public static class PotionFx
{
    static Sprite potionSprite;
    static Sprite[] sparkFrames;

    static void FindAssets(PlayerController pc)
    {
        if (potionSprite == null)
        {
            var hud = Object.FindFirstObjectByType<Hud>();
            if (hud != null && hud.potionIcon != null) potionSprite = hud.potionIcon.GetComponent<Image>()?.sprite;
        }
        if (sparkFrames == null && pc.bubbles != null) sparkFrames = pc.bubbles.frames;
    }

    public static IEnumerator Drink(PlayerController pc, PlayerHealth health, float duration, System.Action<bool> done)
    {
        FindAssets(pc);
        int hpBefore = health.Current;
        int facing = pc.Facing;
        var bottle = new GameObject("PotionBottle");
        bottle.transform.SetParent(pc.transform, false);
        var sr = bottle.AddComponent<SpriteRenderer>();
        sr.sprite = potionSprite;
        sr.sortingLayerName = "Actors";
        sr.sortingOrder = 12;
        bottle.transform.localScale = Vector3.one * 0.55f;

        Vector3 hip = new Vector3(0.32f * facing, 0.38f, 0f);
        Vector3 mouth = new Vector3(0.22f * facing, 0.78f, 0f);
        float t = 0f;
        bool interrupted = false;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = t / duration;
            if (health.Current < hpBefore || health.Dead) { interrupted = true; break; }
            if (k < 0.25f)
            {
                float u = Mathf.SmoothStep(0f, 1f, k / 0.25f);
                bottle.transform.localPosition = Vector3.Lerp(hip, mouth, u);
                bottle.transform.localRotation = Quaternion.Euler(0f, 0f, -25f * u * facing);
                pc.ExtraTilt = 6f * u;
            }
            else if (k < 0.82f)
            {
                float u = (k - 0.25f) / 0.57f;
                bottle.transform.localPosition = mouth + Vector3.up * 0.05f * u;
                bottle.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, -115f, u) * facing);
                pc.ExtraTilt = 6f + 8f * u;
                pc.ExtraLift = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f)) * 0.05f;
            }
            else
            {
                float u = (k - 0.82f) / 0.18f;
                pc.ExtraTilt = Mathf.Lerp(14f, 0f, u);
                pc.ExtraLift = 0f;
                sr.color = new Color(1f, 1f, 1f, 1f - u);
                bottle.transform.localPosition = mouth + Vector3.down * 0.25f * u;
            }
            yield return null;
        }
        pc.ExtraTilt = 0f;
        pc.ExtraLift = 0f;
        if (interrupted)
        {
            bottle.transform.SetParent(null, true);
            var rb = bottle.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.5f;
            rb.linearVelocity = new Vector2(-facing * 2f, 3f);
            rb.angularVelocity = 540f * facing;
            Object.Destroy(bottle, 0.8f);
        }
        else Object.Destroy(bottle);
        done?.Invoke(!interrupted);
    }

    public static void HealBurst(PlayerController pc, int amount)
    {
        FindAssets(pc);
        var host = new GameObject("HealFx");
        host.transform.position = pc.transform.position;
        host.AddComponent<HealBurstFx>().Play(pc, amount, sparkFrames);
    }
}

public class HealBurstFx : MonoBehaviour
{
    public void Play(PlayerController pc, int amount, Sprite[] spark) => StartCoroutine(Run(pc, amount, spark));

    IEnumerator Run(PlayerController pc, int amount, Sprite[] spark)
    {
        var body = pc.visual.GetComponent<SpriteRenderer>();

        var lightGo = new GameObject("HealLight");
        lightGo.transform.SetParent(pc.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(0.65f, 1f, 0.6f);
        light.pointLightOuterRadius = 3.2f;
        light.pointLightInnerRadius = 0.4f;

        var parts = new System.Collections.Generic.List<(Transform t, SpriteRenderer sr, Vector2 v, float delay)>();
        if (spark != null && spark.Length >= 3)
            for (int i = 0; i < 14; i++)
            {
                var g = new GameObject("Spark");
                g.transform.position = pc.transform.position + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.05f, 0.9f), 0f);
                g.transform.localScale = Vector3.one * Random.Range(0.35f, 0.6f);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = spark[Random.Range(1, 3)];
                sr.sortingLayerName = "Effects";
                sr.sortingOrder = 20;
                sr.color = i % 3 == 0 ? new Color(1f, 0.55f, 0.6f) : new Color(0.55f, 1f, 0.55f);
                parts.Add((g.transform, sr, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(1.4f, 2.4f)), i * 0.02f));
            }

        var textGo = new GameObject("HealText");
        textGo.transform.position = pc.transform.position + new Vector3(0f, 1.4f, 0f);
        var tmp = textGo.AddComponent<TextMeshPro>();
        tmp.text = "+" + amount + " <color=#FF6070>♥</color>";
        tmp.fontSize = 4.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.6f, 1f, 0.6f);
        tmp.fontStyle = FontStyles.Bold;
        tmp.sortingLayerID = SortingLayer.NameToID("Effects");
        tmp.sortingOrder = 25;

        float t = 0f;
        const float dur = 0.9f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = t / dur;
            if (body != null) body.color = Color.Lerp(new Color(0.6f, 1f, 0.6f), Color.white, Mathf.Clamp01(k * 2.2f));
            light.intensity = Mathf.Lerp(1.6f, 0f, k);
            if (pc != null) lightGo.transform.position = pc.transform.position + Vector3.up * 0.5f;
            foreach (var p in parts)
            {
                if (t < p.delay) continue;
                p.t.position += (Vector3)(p.v * Time.deltaTime);
                p.sr.color = new Color(p.sr.color.r, p.sr.color.g, p.sr.color.b, 1f - k);
            }
            textGo.transform.position += Vector3.up * 1.2f * Time.deltaTime;
            tmp.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            yield return null;
        }
        if (body != null) body.color = Color.white;
        foreach (var p in parts) Destroy(p.t.gameObject);
        Destroy(lightGo);
        Destroy(textGo);
        Destroy(gameObject);
    }
}
