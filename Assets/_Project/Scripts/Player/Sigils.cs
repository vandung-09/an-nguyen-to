using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine;

public static class Elements
{
    public static readonly string[] Names = { "Nước", "Đất", "Gió", "Lửa" };

    public static readonly Color[] Colors =
    {
        new Color(0.4f, 0.7f, 1f),
        new Color(0.75f, 0.55f, 0.3f),
        new Color(0.6f, 0.95f, 0.7f),
        new Color(1f, 0.5f, 0.25f)
    };
}

public static class SigilBalance
{
    public const float ArrowPower = 2f;
    public const float ArrowCooldown = 0.8f;

    public const float WaterShieldCooldown = 8f;
    public const float WaterShieldGrace = 0.6f;

    public const int EarthBombBonus = 1;

    public const float WindVolleyCooldown = 3f;
    public const float WindArrowPower = 1.5f;

    public const int FireFinisherBonus = 1;
    public const float BurnSeconds = 3f;
    public const float BurnTick = 1f;
    public const int BurnDamage = 1;

    public const int SigilsPerDamage = 2;

    public static int DamageBonus
    {
        get
        {
            if (GameManager.Instance == null) return 0;
            int owned = 0;
            foreach (bool has in GameManager.Instance.Data.sigils) if (has) owned++;
            return owned / SigilsPerDamage;
        }
    }
}

public class SigilAura : MonoBehaviour
{
    class Part
    {
        public Transform t; public SpriteRenderer r; public int kind;
        public Vector2 pos, vel; public float age, life, seed, size, rotSpeed;
        public Color color; public Vector2 center; public float a0;
    }

    const int Water = 0, Earth = 1, Wind = 2, Fire = 3;
    const int Ring = 10, Flash = 11, Trail = 12;
    static readonly Vector2 Chest = new Vector2(0f, 0.8f);
    static readonly Vector2 Orbit = new Vector2(0f, 0.38f);

    static Sprite glowSprite, ringSprite, pixelSprite;
    readonly List<Part> parts = new List<Part>();
    readonly Transform[] orbs = new Transform[4];
    readonly float[] trailTimer = new float[4];
    readonly bool[] had = new bool[4];
    SpriteRenderer body;
    float spin;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Attach();
        if (FindFirstObjectByType<Booter>() == null)
        {
            var go = new GameObject("SigilAuraBooter");
            go.AddComponent<Booter>();
            DontDestroyOnLoad(go);
        }
    }

    class Booter : MonoBehaviour
    {
        float next;
        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            Attach();
        }
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Attach();

    static void Attach()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null && pc.GetComponent<SigilAura>() == null) pc.gameObject.AddComponent<SigilAura>();
    }

    void Start()
    {
        BuildSprites();
        body = GetComponentInChildren<SpriteRenderer>();
        var d = GameManager.Instance.Data;
        for (int i = 0; i < 4; i++)
        {
            had[i] = d.sigils[i];
            if (had[i]) MakeOrb(i);
        }
    }

    void OnDestroy()
    {
        foreach (var p in parts) if (p.t != null) Destroy(p.t.gameObject);
        for (int i = 0; i < 4; i++) if (orbs[i] != null) Destroy(orbs[i].gameObject);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        var d = gm.Data;
        float dt = Time.unscaledDeltaTime;

        for (int i = 0; i < 4; i++)
        {
            if (d.sigils[i] && !had[i]) { MakeOrb(i); Burst(i); }
            else if (!d.sigils[i] && had[i] && orbs[i] != null) { Destroy(orbs[i].gameObject); orbs[i] = null; }
            had[i] = d.sigils[i];
        }

        int count = 0;
        for (int i = 0; i < 4; i++) if (orbs[i] != null) count++;
        spin += dt * 1.9f;
        int k = 0;
        for (int i = 0; i < 4; i++)
        {
            if (orbs[i] == null) continue;
            float ang = spin + k * Mathf.PI * 2f / Mathf.Max(1, count);
            var off = new Vector2(Mathf.Cos(ang) * 0.7f, Orbit.y + Mathf.Sin(ang) * 0.14f + Mathf.Sin(spin * 2f + k) * 0.04f);
            orbs[i].position = (Vector2)transform.position + off;
            var sr = orbs[i].GetComponent<SpriteRenderer>();
            sr.sortingOrder = (body != null ? body.sortingOrder : 5) + (Mathf.Sin(ang) < 0f ? 1 : -1);
            float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f + i);
            if (i == Fire) pulse = 1f + 0.22f * Mathf.Sin(Time.unscaledTime * 17f + 2f) * Mathf.Sin(Time.unscaledTime * 5f);
            sr.sprite = SkillArt.Frame(SkillArt.I.Orb(i), Time.unscaledTime + i * 0.13f, 9f);
            orbs[i].localScale = Vector3.one * 0.6f * pulse;
            if (i == Water)
            {
                var ws = GetComponent<WaterShield>();
                var wc = sr.color; wc.a = ws != null && !ws.Ready ? 0.25f : 0.95f; sr.color = wc;
                if (ws != null && !ws.Ready) orbs[i].localScale *= 0.7f;
            }

            trailTimer[i] -= dt;
            if (trailTimer[i] <= 0f)
            {
                trailTimer[i] = 0.07f;
                var p = NewPart(Trail, (Vector2)orbs[i].position, Elements.Colors[i]);
                p.life = 0.5f; p.size = 0.16f;
                p.vel = i == Fire ? new Vector2(Random.Range(-0.2f, 0.2f), 1.2f) : i == Water ? new Vector2(0f, -0.6f)
                      : i == Earth ? new Vector2(Random.Range(-0.3f, 0.3f), -1.2f) : new Vector2(Random.Range(-0.5f, 0.5f), 0.2f);
            }
            k++;
        }

        UpdateParts(dt);
    }


    void MakeOrb(int i)
    {
        if (orbs[i] != null) return;
        var go = new GameObject("SigilOrb_" + Elements.Names[i]);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SkillArt.I.Orb(i)[0];
        if (body != null) sr.sortingLayerID = body.sortingLayerID;
        sr.sortingOrder = body != null ? body.sortingOrder + 1 : 5;
        go.transform.position = (Vector2)transform.position + Orbit;
        orbs[i] = go.transform;
    }


    void Burst(int i)
    {
        var col = Elements.Colors[i];
        var c0 = (Vector2)transform.position + Chest;

        var flash = NewPart(Flash, c0, Color.Lerp(col, Color.white, 0.5f));
        flash.life = 0.4f; flash.size = 1.6f;
        for (int r = 0; r < 2; r++)
        {
            var ring = NewPart(Ring, c0, col);
            ring.life = 0.75f; ring.size = 0.9f + r * 0.4f; ring.age = -0.14f * r;
        }

        for (int n = 0; n < 30; n++)
        {
            Part p;
            switch (i)
            {
                case Water:
                    p = NewPart(Water, new Vector2(transform.position.x + Random.Range(-0.55f, 0.55f), transform.position.y + Random.Range(0f, 0.5f)),
                        Color.Lerp(col, Color.white, Random.value * 0.6f));
                    p.vel = new Vector2(0f, Random.Range(2.2f, 4.5f)); p.life = Random.Range(0.8f, 1.3f); p.size = Random.Range(0.14f, 0.26f);
                    p.age = -Random.Range(0f, 0.25f);
                    break;
                case Earth:
                    {
                        float a = Random.Range(0.15f, 0.85f) * Mathf.PI;
                        p = NewPart(Earth, c0, Color.Lerp(new Color(0.55f, 0.38f, 0.22f), col, Random.value * 0.5f));
                        p.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(3f, 6.5f); p.life = Random.Range(0.7f, 1.1f);
                        p.size = Random.Range(0.12f, 0.24f); p.rotSpeed = Random.Range(-540f, 540f);
                    }
                    break;
                case Wind:
                    p = NewPart(Wind, c0, Color.Lerp(col, Color.white, Random.value * 0.7f));
                    p.a0 = Random.Range(0f, 6.28f); p.life = Random.Range(0.7f, 1.0f); p.size = Random.Range(0.12f, 0.22f);
                    p.seed = Random.Range(0.8f, 1.4f);
                    break;
                default:
                    p = NewPart(Fire, new Vector2(transform.position.x + Random.Range(-0.45f, 0.45f), transform.position.y + Random.Range(0f, 0.4f)), col);
                    p.vel = new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(3f, 5.8f)); p.life = Random.Range(0.7f, 1.2f);
                    p.size = Random.Range(0.16f, 0.3f); p.age = -Random.Range(0f, 0.2f);
                    break;
            }
        }
        CameraFollow.Shake(0.1f, 0.25f);
    }


    Part NewPart(int kind, Vector2 pos, Color color)
    {
        var go = new GameObject("SigilFx");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = kind == Ring ? ringSprite : (kind == Flash || kind == Trail || kind == Water || kind == Wind) ? glowSprite : pixelSprite;
        if (body != null) sr.sortingLayerID = body.sortingLayerID;
        sr.sortingOrder = (body != null ? body.sortingOrder : 5) + 2;
        go.transform.position = pos;
        var p = new Part { t = go.transform, r = sr, kind = kind, pos = pos, color = color, center = pos, life = 1f, size = 0.2f };
        sr.color = new Color(color.r, color.g, color.b, 0f);
        parts.Add(p);
        return p;
    }

    void UpdateParts(float dt)
    {
        for (int n = parts.Count - 1; n >= 0; n--)
        {
            var p = parts[n];
            p.age += dt;
            if (p.age >= p.life) { Destroy(p.t.gameObject); parts.RemoveAt(n); continue; }
            if (p.age < 0f) { p.r.color = new Color(p.color.r, p.color.g, p.color.b, 0f); continue; }
            float k = p.age / p.life;
            float alpha = 1f - k;
            float scale = p.size;
            Color c = p.color;
            switch (p.kind)
            {
                case Ring:
                    scale = Mathf.Lerp(0.1f, p.size, 1f - (1f - k) * (1f - k)); alpha = (1f - k) * 0.9f; break;
                case Flash:
                    scale = Mathf.Lerp(p.size * 0.4f, p.size, k); alpha = (1f - k) * (1f - k) * 0.85f; break;
                case Water:
                    p.pos += p.vel * dt; p.pos.x += Mathf.Sin(p.age * 9f + p.seed * 7f) * 0.9f * dt;
                    scale = p.size * (1f - k * 0.5f); break;
                case Earth:
                    p.vel.y -= 16f * dt; p.pos += p.vel * dt; p.t.Rotate(0f, 0f, p.rotSpeed * dt);
                    scale = p.size; alpha = k < 0.7f ? 1f : (1f - k) / 0.3f; break;
                case Wind:
                    {
                        float r = 0.3f + p.age * 2.6f * p.seed;
                        float th = p.a0 + p.age * 9f;
                        p.pos = p.center + new Vector2(Mathf.Cos(th) * r, Mathf.Sin(th) * r * 0.55f + p.age * 0.9f);
                        scale = p.size * (1f - k * 0.4f); alpha = Mathf.Sin(k * Mathf.PI) * 0.9f; break;
                    }
                case Fire:
                    p.pos += p.vel * dt; p.vel.x += Mathf.Sin(p.age * 14f + p.a0) * 2f * dt;
                    c = k < 0.4f ? Color.Lerp(new Color(1f, 0.95f, 0.5f), p.color, k / 0.4f) : Color.Lerp(p.color, new Color(0.55f, 0.1f, 0.05f), (k - 0.4f) / 0.6f);
                    scale = p.size * (1f - k * 0.7f); break;
                case Trail:
                    p.pos += p.vel * dt; scale = p.size * (1f - k); alpha = (1f - k) * 0.7f; break;
            }
            p.t.position = p.pos;
            p.t.localScale = Vector3.one * scale;
            p.r.color = new Color(c.r, c.g, c.b, alpha);
        }
    }


    static void BuildSprites()
    {
        if (glowSprite != null) return;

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
        glowSprite = Sprite.Create(gt, new Rect(0, 0, G, G), new Vector2(0.5f, 0.5f), 16f);

        const int R = 64;
        var rt = new Texture2D(R, R, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < R; y++)
            for (int x = 0; x < R; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                float a = 1f - Mathf.Abs(d - 0.86f) / 0.12f;
                rt.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }
        rt.Apply();
        ringSprite = Sprite.Create(rt, new Rect(0, 0, R, R), new Vector2(0.5f, 0.5f), 16f);

        var pt = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) pt.SetPixel(x, y, Color.white);
        pt.Apply();
        pixelSprite = Sprite.Create(pt, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }
}

public class Burning : MonoBehaviour
{
    IDamageable target;
    Collider2D col;
    SpriteRenderer like;
    float until, nextTick, nextFx, nextEmber;
    FrameFx flame;

    public static void Apply(IDamageable t)
    {
        var comp = t as Component;
        if (comp == null) return;
        var b = comp.GetComponent<Burning>();
        if (b == null) b = comp.gameObject.AddComponent<Burning>();
        b.target = t;
        b.Refresh();
    }

    void Refresh()
    {
        col = GetComponentInChildren<Collider2D>();
        like = GetComponentInChildren<SpriteRenderer>();
        if (TutorialTips.First("burn")) GameManager.Announce("Ấn Lửa: kẻ địch bị thiêu đốt, mất máu mỗi giây trong " + Mathf.RoundToInt(SigilBalance.BurnSeconds) + " giây");
        bool fresh = Time.time > until;
        until = Time.time + SigilBalance.BurnSeconds;
        if (fresh) nextTick = Time.time + SigilBalance.BurnTick;
        Ignite();
    }

    void Ignite()
    {
        if (col == null) return;
        var b = col.bounds;
        float scale = Mathf.Clamp(b.size.x * 1.1f, 0.7f, 2.4f);
        FrameFx.Play(SkillArt.I.ignite, 18f, new Vector2(b.center.x, b.min.y + b.size.y * 0.35f), like, 3, false, scale * 0.8f, transform);
        if (flame == null) flame = FrameFx.Play(SkillArt.I.flame, 12f, new Vector2(b.center.x, b.min.y), like, 1, true, scale, transform);
        flame.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.78f);
        for (int i = 0; i < 4; i++)
            SigilFx.Dot(new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.center.y)), new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(2f, 4f)),
                new Color(1f, 0.9f, 0.4f), new Color(0.9f, 0.2f, 0.05f), 0.55f, Random.Range(0.14f, 0.26f), false, -2f, like);
    }

    void OnDestroy()
    {
        if (flame != null) Destroy(flame.gameObject);
    }

    void Update()
    {
        if (col == null || !col.enabled || Time.time > until + 0.05f) { Destroy(this); return; }
        var b = col.bounds;

        if (Time.time >= nextFx)
        {
            nextFx = Time.time + 0.12f;
            var p = new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y + 0.05f, b.center.y + b.extents.y * 0.4f));
            SigilFx.Dot(p, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(1.6f, 3.2f)),
                new Color(1f, 0.85f, 0.3f), new Color(0.85f, 0.15f, 0.05f), Random.Range(0.35f, 0.6f), Random.Range(0.12f, 0.24f), false, -3f, like);
        }
        if (Time.time >= nextEmber)
        {
            nextEmber = Time.time + 0.18f;
            SigilFx.Dot(b.center, new Vector2(Random.Range(-0.3f, 0.3f), 0.8f), new Color(1f, 0.5f, 0.15f, 0.55f), new Color(1f, 0.3f, 0.1f, 0f), 0.4f, Mathf.Max(b.size.x, 0.6f) * 1.2f, true, 0f, like, 2);
        }

        if (Time.time >= nextTick && nextTick <= until + 0.05f)
        {
            nextTick += SigilBalance.BurnTick;
            target.TakeHit(new HitInfo { damage = SigilBalance.BurnDamage, origin = transform.position, source = HitSource.Sword, fire = true, dot = true });
            for (int i = 0; i < 5; i++)
                SigilFx.Dot(b.center, new Vector2(Random.Range(-2f, 2f), Random.Range(1f, 3.5f)), new Color(1f, 0.7f, 0.2f), new Color(0.6f, 0.1f, 0.05f), 0.5f, 0.16f, false, 3f, like);
        }
    }
}
