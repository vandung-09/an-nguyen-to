using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    public AudioClip slash3Sound;
    public AudioClip landSound;
    public AudioClip throwSound;
    public AudioClip slash2Sound;
    public AudioClip geyserSound;
    public AudioClip slash1Sound;
    public AudioClip hitSound;

    public SpriteAnimator anim;
    public SpriteAnimator slashFx;
    public Transform firePoint;
    [Tooltip("Bom thường (K), có từ đầu game")]
    public Projectile projectilePrefab;
    [Tooltip("Bom Nước: thay bom thường sau khi có Ấn Nước, tính là đòn Nước (kích hoạt pha lê)")]
    public Projectile waterBombPrefab;
    public Vector2 throwVelocity = new Vector2(6.5f, 6.5f);
    public LayerMask hitMask;

    public int[] damage = { 1, 1, 2 };
    public float windup = 0.08f;
    public float[] recover = { 0.2f, 0.2f, 0.32f };
    public Vector2 hitSize = new Vector2(1.6f, 1.1f);
    public float hitOffset = 0.9f;

    public int heavyDamage = 3;
    public float heavyWindup = 0.35f;
    public float heavyRecover = 0.45f;
    public Vector2 heavySize = new Vector2(2f, 1.4f);
    public float heavyOffset = 1.1f;

    public float shotCooldown = 0.6f;
    public int maxShots = 2;
    public float attackMoveMultiplier = 0.35f;

    const float InputBuffer = 0.22f;
    static readonly float[] LungeSpeed = { 2.8f, 3.2f, 5.0f };
    static readonly float[] LungeTime = { 0.09f, 0.09f, 0.13f };
    static readonly float[] HitStopTime = { 0.045f, 0.055f, 0.1f };
    static readonly float[] ShakePower = { 0.05f, 0.06f, 0.11f };
    static readonly float[] KnockBonus = { 0f, 0f, 0.9f };
    const float CancelAt = 0.7f;

    PlayerController controller;
    int pending;
    float bufferAttackUntil = -1f;
    float nextShot;
    float nextArrow;
    Transform bowT;
    SpriteRenderer nockR;
    float slashFxX;

    public bool Busy { get; private set; }

    int BombLevel => GameManager.Instance != null ? GameManager.Instance.Data.BombLevel : 0;
    int BombsPerThrow => BombLevel >= 3 ? 3 : BombLevel >= 1 ? 2 : 1;
    int MaxBombs => maxShots * BombsPerThrow;

    bool Has(int sigil) => GameManager.Instance != null && GameManager.Instance.Data.sigils[sigil];

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        if (slashFx != null) slashFxX = Mathf.Abs(slashFx.transform.localPosition.x);
        windup = 0.055f;
        recover = new[] { 0.17f, 0.17f, 0.30f };
        hitSize = new Vector2(1.85f, 1.2f);
        hitOffset = 1.0f;
        attackMoveMultiplier = 0.55f;
    }

    void Update()
    {
        bool paused = GameManager.Instance != null && GameManager.Instance.Paused;
        if (!paused && GameInput.Attack)
        {
            bufferAttackUntil = Time.unscaledTime + InputBuffer;
            if (Busy) pending = Mathf.Min(pending + 1, 2);
        }
        if (Time.timeScale == 0f) return;
        if (controller.Locked || controller.IsRolling) return;
        if (controller.Stunned)
        {
            if (Busy) Cancel();
            return;
        }

        if (Busy) return;

        if (Time.unscaledTime <= bufferAttackUntil)
        {
            bufferAttackUntil = -1f;
            StartCoroutine(Combo());
        }

        else if (GameInput.Bomb && Time.time >= nextShot && Projectile.PlayerShots < MaxBombs) StartCoroutine(Throw());
        else if (GameInput.Bow && Time.time >= nextArrow && PlayerArrow.Alive < 3) StartCoroutine(Shoot());
    }

    void Begin()
    {
        Busy = true;
        controller.MoveMultiplier = attackMoveMultiplier;
    }

    void End()
    {
        Busy = false;
        controller.MoveMultiplier = 1f;
        slashFx.gameObject.SetActive(false);
        if (bowT != null) { Destroy(bowT.gameObject); bowT = null; }
        if (nockR != null) { Destroy(nockR.gameObject); nockR = null; }
        if (nock2R != null) { Destroy(nock2R.gameObject); nock2R = null; }
    }

    void Cancel()
    {
        StopAllCoroutines();
        End();
    }

    Vector3 slashBaseScale = Vector3.zero;

    void PlaySlashFx(Color tint, float size = 1f)
    {
        var t = slashFx.transform;
        if (slashBaseScale == Vector3.zero) slashBaseScale = t.localScale;
        var s = slashBaseScale * size;
        s.x = Mathf.Abs(s.x) * controller.Facing;
        t.localScale = s;
        var p = t.localPosition;
        p.x = slashFxX * controller.Facing;
        t.localPosition = p;
        slashFx.GetComponent<SpriteRenderer>().color = tint;
        slashFx.gameObject.SetActive(true);
        slashFx.Play("slash", true);
    }

    Color SlashTint => Has(3) ? new Color(1f, 0.6f, 0.3f) : Color.white;

    IEnumerator Combo()
    {
        Begin();
        int stage = 0;
        pending = 0;
        bufferAttackUntil = -1f;
        while (true)
        {
            anim.Play("attack", true);
            PlaySlashFx(SlashTint, stage == 2 ? 1.25f : 1f);
            if (TargetAhead(3.5f) && !TargetAhead(1.2f)) controller.Lunge(controller.Facing * LungeSpeed[stage], LungeTime[stage]);
            yield return new WaitForSeconds(stage == 2 ? windup + 0.015f : windup);
            Sound.Play(stage == 0 ? slash1Sound : stage == 1 ? slash2Sound : slash3Sound, stage == 2 ? 0.75f : 0.6f);
            Strike(damage[stage] + SigilBalance.DamageBonus + (Has(3) && stage == 2 ? SigilBalance.FireFinisherBonus : 0), hitSize, hitOffset, HitSource.Sword, stage);

            bool last = stage >= damage.Length - 1;
            float t = 0f, rec = recover[stage];
            bool chain = false;
            while (t < rec)
            {
                t += Time.deltaTime;
                if (pending > 0 && t >= rec * CancelAt) { pending--; chain = true; break; }
                yield return null;
            }
            if (!chain && pending > 0) { pending--; chain = true; }
            if (!chain) break;
            stage = last ? 0 : stage + 1;
        }
        End();
    }
    float nextVolley;
    SpriteRenderer nock2R, bowSr;

    IEnumerator Shoot()
    {
        Begin();
        nextArrow = Time.time + SigilBalance.ArrowCooldown;
        bool volley = Has(2) && Time.time >= nextVolley;
        if (volley)
        {
            nextVolley = Time.time + SigilBalance.WindVolleyCooldown;
            if (TutorialTips.First("volley")) GameManager.Announce("Ấn Gió: bắn loạt 2 mũi tên, hồi chiêu " + Mathf.RoundToInt(SigilBalance.WindVolleyCooldown) + " giây");
        }
        var body = GetComponentInChildren<SpriteRenderer>();
        int f = controller.Facing;
        bowT = PlayerArrow.MakeBow(null, body);
        bowSr = bowT.GetComponent<SpriteRenderer>();
        nockR = PlayerArrow.MakeNock(null, body, volley);
        if (volley)
        {
            nock2R = PlayerArrow.MakeNock(null, body, true);
        }
        Sound.Play(throwSound, 0.24f);
        float draw = volley ? 0.24f : 0.16f;
        float t = 0f;
        while (t < draw)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / draw);
            PlaceBow(f, k, volley);
            if (volley)
            {
                var hc = BowHand(f);
                float ang = Random.Range(0f, 6.28f);
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                SigilFx.Dot(hc + dir * 0.75f, -dir * 3f + new Vector2(0f, 0.6f), new Color(0.7f, 1f, 0.85f, 0.9f), new Color(0.4f, 0.9f, 0.7f, 0f), 0.25f, 0.18f, true, 0f, body, 3);
            }
            yield return null;
        }
        var hand = BowHand(f);
        var ground = projectilePrefab != null ? projectilePrefab.groundMask : (LayerMask)0;
        if (volley)
        {
            Sound.Play(slash2Sound, 0.48f);
            Sound.Play(geyserSound, 0.19f);
            PlayerArrow.Fire(hand + new Vector2(f * 0.55f, 0.11f), f, hitMask, ground, SigilBalance.WindArrowPower + SigilBalance.DamageBonus, body, hitSound, landSound, true, 4f);
            PlayerArrow.Fire(hand + new Vector2(f * 0.55f, -0.11f), f, hitMask, ground, SigilBalance.WindArrowPower + SigilBalance.DamageBonus, body, hitSound, landSound, true, -4f);
            SigilFx.Dot(hand, Vector2.zero, new Color(0.75f, 1f, 0.9f, 0.9f), new Color(0.4f, 0.9f, 0.7f, 0f), 0.22f, 1.8f, true, 0f, body, 4);
            for (int i = 0; i < 10; i++)
            {
                float a2 = Random.Range(-0.7f, 0.7f);
                var d2 = new Vector2(Mathf.Cos(a2) * f, Mathf.Sin(a2));
                SigilFx.Dot(hand + d2 * 0.3f, d2 * Random.Range(4f, 8f), new Color(0.75f, 1f, 0.9f), new Color(0.4f, 0.9f, 0.7f, 0f), 0.3f, Random.Range(0.1f, 0.2f), true, 0f, body, 3, 2f);
            }
        }
        else
        {
            Sound.Play(slash1Sound, 0.42f);
            PlayerArrow.Fire(hand + new Vector2(f * 0.55f, 0f), f, hitMask, ground, SigilBalance.ArrowPower + SigilBalance.DamageBonus, body, hitSound, landSound);
        }
        if (nockR != null) { Destroy(nockR.gameObject); nockR = null; }
        if (nock2R != null) { Destroy(nock2R.gameObject); nock2R = null; }
        var release = volley ? SkillArt.I.bowWindRelease : SkillArt.I.bowRelease;
        if (volley) FrameFx.Play(SkillArt.I.windBurst, 20f, hand, body, 4);
        for (float r = 0f; r < 0.12f; r += Time.deltaTime)
        {
            if (bowT != null)
            {
                bowT.position = BowHand(f);
                bowSr.sprite = release[Mathf.Min(release.Length - 1, (int)(r * 24f))];
            }
            yield return null;
        }
        End();
    }

    Vector2 BowHand(int f)
    {
        return (Vector2)transform.position + new Vector2(f * 0.45f, 0.58f);
    }

    void PlaceBow(int f, float pull, bool volley)
    {
        var hand = BowHand(f);
        if (bowT != null)
        {
            bowT.position = hand;
            bowSr.sprite = PlayerArrow.BowSprite(pull, volley);
            bowT.localScale = new Vector3(f * 0.6f, 0.6f, 1f);
        }
        float back = f * (0.35f - 0.32f * pull);
        if (nockR != null)
        {
            float a = volley ? 4f : 0f;
            nockR.transform.position = hand + new Vector2(back, volley ? 0.11f : 0f);
            nockR.transform.rotation = Quaternion.Euler(0f, 0f, f > 0 ? a : 180f - a);
        }
        if (nock2R != null)
        {
            nock2R.transform.position = hand + new Vector2(back, -0.11f);
            nock2R.transform.rotation = Quaternion.Euler(0f, 0f, f > 0 ? -4f : 184f);
        }
    }

    IEnumerator Throw()
    {
        Begin();
        nextShot = Time.time + shotCooldown;
        anim.Play("attack", true);
        yield return new WaitForSeconds(0.08f);
        var prefab = projectilePrefab;
        Sound.Play(throwSound, 0.4f);
        var pos = (Vector2)transform.position + new Vector2(firePoint.localPosition.x * controller.Facing, firePoint.localPosition.y);
        float[][] spread = BombsPerThrow == 1 ? new[] { new[] { 1f, 1f } }
            : BombsPerThrow == 2 ? new[] { new[] { 0.7f, 1.12f }, new[] { 1.3f, 0.88f } }
            : new[] { new[] { 0.6f, 1.15f }, new[] { 1f, 1f }, new[] { 1.4f, 0.85f } };
        for (int i = 0; i < spread.Length; i++)
        {
            var bomb = Instantiate(prefab, pos + new Vector2(controller.Facing * 0.05f * i, 0f), Quaternion.identity);
            if (BombLevel >= 2) bomb.explodeRadius *= 1.4f;
            if (BombLevel >= 3) bomb.damage += 1;
            if (Has(1))
            {
                bomb.damage += SigilBalance.EarthBombBonus;
                bomb.earthBurst = true;
                foreach (var bsr in bomb.GetComponentsInChildren<SpriteRenderer>()) bsr.color = new Color(0.95f, 0.72f, 0.45f);
            }
            bomb.Launch(new Vector2(controller.Facing * throwVelocity.x * spread[i][0], throwVelocity.y * spread[i][1]));
        }
        yield return new WaitForSeconds(0.12f);
        End();
    }

    bool TargetAhead(float dist)
    {
        var c = (Vector2)transform.position + new Vector2(controller.Facing * (dist * 0.5f + 0.2f), 0.45f);
        foreach (var h in Physics2D.OverlapBoxAll(c, new Vector2(dist, 1.0f), 0f, hitMask))
            if (h.GetComponentInParent<IDamageable>() != null) return true;
        return false;
    }

    void Strike(int dmg, Vector2 size, float offset, HitSource source, int stage = 0)
    {
        var center = (Vector2)transform.position + new Vector2(controller.Facing * offset, 0.45f);
        var info = new HitInfo { damage = dmg, origin = transform.position, source = source, fire = Has(3), knockBonus = KnockBonus[Mathf.Clamp(stage, 0, 2)] };
        var seen = new HashSet<IDamageable>();
        bool landed = false;
        foreach (var c in Physics2D.OverlapBoxAll(center, size, 0f, hitMask))
        {
            var target = c.GetComponentInParent<IDamageable>();
            if (target == null || !seen.Add(target)) continue;
            target.TakeHit(info);
            if (Has(3) && source == HitSource.Sword) Burning.Apply(target);
            landed = true;
            var at = c.ClosestPoint(center);
            HitSpark.Spawn(at, new Vector2(controller.Facing, 0.25f), Has(3) ? new Color(1f, 0.7f, 0.35f) : new Color(1f, 1f, 0.9f), stage == 2 ? 9 : 6, stage == 2 ? 1.4f : 1f);
        }
        if (landed)
        {
            int s = Mathf.Clamp(stage, 0, 2);
            Sound.Play(hitSound, 0.6f * (s == 2 ? 1f : 0.85f));
            HitStop.Do(HitStopTime[s]);
            CameraFollow.Shake(ShakePower[s], 0.1f);
        }
    }
    void OnDrawGizmosSelected()
    {
        if (controller == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position + new Vector3(controller.Facing * hitOffset, 0.45f), hitSize);
    }
}

public class PlayerArrow : MonoBehaviour
{
    public const float Speed = 17f;
    public const float Gravity = 1.6f;
    public const float Lifetime = 1.15f;
    public static int Alive;


    public static readonly Color WindTint = new Color(0.72f, 1f, 0.86f);
    static float carry;

    Vector2 vel;
    LayerMask targets, ground;
    float power;
    bool wind;
    SpriteRenderer like, sr;
    float age, nextTrail;
    bool done;
    AudioClip hitSound, stickSound;

    public static void Fire(Vector2 pos, int facing, LayerMask targets, LayerMask ground, float power, SpriteRenderer like, AudioClip hit, AudioClip stick, bool wind = false, float angle = 0f)
    {
        var go = new GameObject("PlayerArrow");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ArrowFrames(wind)[0];
        if (like != null) { sr.sortingLayerID = like.sortingLayerID; sr.sortingOrder = like.sortingOrder + 1; }
        var a = go.AddComponent<PlayerArrow>();
        float rad = angle * Mathf.Deg2Rad;
        a.vel = new Vector2(facing * Speed * Mathf.Cos(rad), Speed * Mathf.Sin(rad) + 0.25f);
        a.targets = targets; a.ground = ground; a.power = power; a.wind = wind; a.like = like; a.sr = sr;
        go.transform.rotation = Quaternion.Euler(0f, 0f, facing > 0 ? angle : 180f - angle);
        a.hitSound = hit; a.stickSound = stick;
        Alive++;
    }

    void OnDestroy() { Alive--; }

    void Update()
    {
        if (done) return;
        float dt = Time.deltaTime;
        age += dt;
        sr.sprite = SkillArt.Frame(ArrowFrames(wind), age, 16f);
        vel.y -= Gravity * (age > 0.45f ? 1f : 0.2f) * dt * 3f;
        var from = (Vector2)transform.position;
        var step = vel * dt;
        var to = from + step;
        float ang = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, ang);

        var g = Physics2D.Linecast(from, to + step.normalized * 0.45f, ground);
        if (g.collider != null && !g.collider.isTrigger)
        {
            transform.position = g.point - step.normalized * 0.35f;
            Hit(false, g.point);
            return;
        }
        var hits = Physics2D.OverlapCircleAll(to + step.normalized * 0.4f, 0.14f, targets);
        foreach (var c in hits)
        {
            var t = c.GetComponentInParent<IDamageable>();
            if (t == null || c.GetComponentInParent<PlayerController>() != null) continue;
            float total = power + carry;
            int dmg = Mathf.Max(1, Mathf.FloorToInt(total));
            carry = Mathf.Max(0f, total - dmg);
            t.TakeHit(new HitInfo { damage = dmg, origin = from, source = HitSource.Arrow });
            Hit(true, c.ClosestPoint(to));
            return;
        }
        transform.position = to;
        if (wind && Time.time >= nextTrail)
        {
            nextTrail = Time.time + 0.025f;
            var back = -vel.normalized;
            SigilFx.Dot((Vector2)transform.position + back * 0.35f + Random.insideUnitCircle * 0.04f, back * 1.2f + Random.insideUnitCircle * 0.5f,
                new Color(0.7f, 1f, 0.85f, 0.85f), new Color(0.4f, 0.9f, 0.7f, 0f), 0.35f, 0.2f, true, 0f, like);
        }
        if (age >= Lifetime) Destroy(gameObject);
    }

    void Hit(bool target, Vector2 at)
    {
        done = true;
        Sound.PlayAt(target ? hitSound : stickSound, at, target ? 0.48f : 0.16f);
        HitSpark.Spawn(at, -vel.normalized, wind ? WindTint : target ? new Color(1f, 1f, 0.9f) : new Color(0.75f, 0.65f, 0.5f), target ? 6 : 4, 0.8f);
        if (target) { Destroy(gameObject); return; }
        StartCoroutine(Stick());
    }

    IEnumerator Stick()
    {
        var sr = GetComponent<SpriteRenderer>();
        var basePos = transform.position;
        float t = 0f;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            float k = t / 0.7f;
            transform.position = basePos + new Vector3(Mathf.Sin(t * 70f) * 0.03f * (1f - k), 0f, 0f);
            var c = sr.color; c.a = k < 0.5f ? 1f : (1f - k) * 2f; sr.color = c;
            yield return null;
        }
        Destroy(gameObject);
    }

    static Sprite[] ArrowFrames(bool wind) => wind ? SkillArt.I.arrowWind : SkillArt.I.arrow;

    public static Sprite BowSprite(float pull, bool wind)
    {
        var frames = wind ? SkillArt.I.bowWindDraw : SkillArt.I.bowDraw;
        return frames[Mathf.Clamp(Mathf.RoundToInt(pull * (frames.Length - 1)), 0, frames.Length - 1)];
    }

    public static Transform MakeBow(Transform parent, SpriteRenderer like)
    {
        var go = new GameObject("Bow");
        if (parent != null) go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = BowSprite(0f, false);
        if (like != null) { sr.sortingLayerID = like.sortingLayerID; sr.sortingOrder = like.sortingOrder + 2; }
        return go.transform;
    }

    public static SpriteRenderer MakeNock(Transform parent, SpriteRenderer like, bool wind = false)
    {
        var go = new GameObject("Nock");
        if (parent != null) go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ArrowFrames(wind)[0];
        if (like != null) { sr.sortingLayerID = like.sortingLayerID; sr.sortingOrder = like.sortingOrder + 1; }
        return sr;
    }
}
