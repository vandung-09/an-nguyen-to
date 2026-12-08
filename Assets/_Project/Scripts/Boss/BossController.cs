using System.Collections.Generic;
using System.Collections;
using System;
using UnityEngine.Events;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class BossController : MonoBehaviour, IDamageable
{
    public AudioClip bossRoarSound;
    public AudioClip bossDieSound;
    public AudioClip bossTellSound;

    public static event Action<BossController> Engaged;
    public static event Action<float> HpChanged;
    public static event Action Ended;

    public string displayName;
    public int bossIndex;
    public bool isFinalBoss;
    public int maxHp = 18;
    public bool vulnerableOnlyWhileResting;
    public int contactDamage = 1;
    public float[] restTimes = { 2.4f, 2.0f, 1.6f };
    public bool spriteFacesRight = true;
    public SpriteAnimator anim;
    public LayerMask playerMask;
    public BossAttack[] attacks;
    public UnityEvent onDefeated;

    public static int TunedHp(bool finalBoss, int index, int fallback)
    {
        if (finalBoss) return 300;
        switch (index)
        {
            case 0: return 100;
            case 1: return 150;
            case 2: return 170;
            case 3: return 220;
            default: return fallback;
        }
    }

    const float BombHitInterval = 0.9f;
    float nextBombHit;

    Rigidbody2D rb;
    Collider2D col;
    SpriteRenderer sr;
    int hp;

    public Rigidbody2D Rb => rb;
    public Transform Player { get; private set; }
    public Vector2 Home { get; private set; }
    public float MinX { get; private set; }
    public float MaxX { get; private set; }
    public int Phase { get; private set; }
    public int Facing { get; private set; } = 1;
    public bool Resting { get; private set; }
    public bool Active { get; private set; }
    public bool Dead { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = anim.GetComponent<SpriteRenderer>();
        maxHp = TunedHp(isFinalBoss, bossIndex, maxHp);
        hp = maxHp;
    }

    public void Setup(Bounds area)
    {
        MinX = area.min.x + 1.5f;
        MaxX = area.max.x - 1.5f;
        if (!isFinalBoss && bossIndex == 2)
        {
            var low = new Vector2(rb.position.x, rb.position.y - 3f);
            rb.position = low;
            transform.position = low;
        }
        Home = rb.position;
    }

    public void Begin()
    {
        if (Active || Dead) return;
        Active = true;
        Player = PlayerController.Instance.transform;
        Engaged?.Invoke(this);
        Sound.Play(bossRoarSound, 0.8f);
        HpChanged?.Invoke(1f);
        StartCoroutine(Brain());
    }

    IEnumerator Brain()
    {
        yield return new WaitForSeconds(1f);
        BossAttack last = null;
        while (!Dead)
        {
            Resting = true;
            anim.Play("idle");
            yield return new WaitForSeconds(restTimes[Mathf.Min(Phase, restTimes.Length - 1)]);
            var next = Pick(last);
            while (next == null && !Dead)
            {
                yield return new WaitForSeconds(0.2f);
                next = Pick(last);
            }
            if (Dead) yield break;
            Resting = false;
            last = next;
            yield return next.Run(this);
            next.ReadyAt = Time.time + next.cooldown;
        }
    }

    bool Allowed(BossAttack a)
    {
        return a.minPhase <= Phase && Phase <= a.maxPhase;
    }

    BossAttack Pick(BossAttack last)
    {
        var pool = new List<BossAttack>();
        foreach (var a in attacks)
        {
            if (Allowed(a) && a.Ready && a != last) pool.Add(a);
        }
        if (pool.Count == 0)
        {
            foreach (var a in attacks)
            {
                if (Allowed(a) && a.Ready) pool.Add(a);
            }
        }
        return pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : null;
    }

    void Update()
    {
        if (!Active || Dead) return;
        var hit = Physics2D.OverlapBox(col.bounds.center, col.bounds.size, 0f, playerMask);
        if (hit == null) return;
        var target = hit.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeHit(new HitInfo { damage = contactDamage, origin = transform.position, source = HitSource.Enemy });
    }

    public void TakeHit(HitInfo hit)
    {
        if (!Active || Dead) return;
        if (hit.dot && vulnerableOnlyWhileResting && !Resting) return;
        if (vulnerableOnlyWhileResting && !Resting)
        {
            StartCoroutine(Flash(new Color(0.6f, 0.6f, 0.75f)));
            return;
        }

        int dmg = hit.damage;
        if (hit.explosive)
        {
            if (Time.time < nextBombHit) return;
            nextBombHit = Time.time + BombHitInterval;
            dmg = hit.damage >= 3 ? 2 : 1;
        }
        hp -= dmg;
        HpChanged?.Invoke(Mathf.Max(0, hp) / (float)maxHp);
        if (hp <= 0)
        {
            Die();
            return;
        }

        int phase = hp * 3 <= maxHp ? 2 : hp * 3 <= maxHp * 2 ? 1 : 0;
        if (phase > Phase) Phase = phase;
        StartCoroutine(Flash(new Color(1f, 0.5f, 0.5f)));
    }

    IEnumerator Flash(Color tint)
    {
        sr.color = tint;
        yield return new WaitForSeconds(0.08f);
        if (!Dead) sr.color = Color.white;
    }

    void Die()
    {
        Dead = true;
        StopAllCoroutines();
        col.enabled = false;
        foreach (var p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
        {
            if (!p.fromPlayer) Destroy(p.gameObject);
        }

        var data = GameManager.Instance.Data;
        if (isFinalBoss) data.finalBossDefeated = true;
        else data.bosses[bossIndex] = true;
        data.kills++;
        GameManager.Instance.SaveWithIcon();

        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        HitStop.Do(0.2f);
        Sound.Play(bossDieSound, 0.85f);
        CameraFollow.Shake(0.2f, 0.6f);
        sr.color = Color.white;
        anim.Play("death", true);
        float t = 0f;
        while (t < 1.4f)
        {
            t += Time.deltaTime;
            transform.position = (Vector3)rb.position + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.06f);
            var c = sr.color;
            c.a = 1f - Mathf.Clamp01((t - 0.4f) / 1f);
            sr.color = c;
            yield return null;
        }
        HpChanged?.Invoke(0f);
        Ended?.Invoke();
        onDefeated.Invoke();
        Destroy(gameObject);
    }

    public void Face(float dx)
    {
        if (Mathf.Abs(dx) < 0.05f) return;
        Facing = dx > 0f ? 1 : -1;
        var s = anim.transform.localScale;
        s.x = Mathf.Abs(s.x) * Facing * (spriteFacesRight ? 1f : -1f);
        anim.transform.localScale = s;
    }

    public void FacePlayer()
    {
        Face(Player.position.x - transform.position.x);
    }

    public float DirectionToPlayer()
    {
        return Player.position.x >= transform.position.x ? 1f : -1f;
    }

    public IEnumerator Telegraph(float duration)
    {
        FacePlayer();
        anim.Play("tell", true);
        Sound.Play(bossTellSound, 0.45f);
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            sr.color = (int)(t * 16f) % 2 == 0 ? Color.white : new Color(1f, 0.8f, 0.5f);
            yield return null;
        }
        sr.color = Color.white;
    }

    public IEnumerator MoveTo(Vector2 target, float speed)
    {
        while (Vector2.Distance(rb.position, target) > 0.05f)
        {
            rb.MovePosition(Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime));
            yield return new WaitForFixedUpdate();
        }
    }

    public Projectile Fire(Projectile prefab, Vector2 from, Vector2 velocity)
    {
        var shot = Instantiate(prefab, from, Quaternion.identity);
        shot.Launch(velocity);
        return shot;
    }
}

public abstract class BossAttack : MonoBehaviour
{
    [Tooltip("Giai đoạn sớm nhất dùng đòn này (0: >66% máu, 1: 33–66%, 2: <33%)")]
    public int minPhase;
    [Tooltip("Giai đoạn muộn nhất còn dùng đòn này; để 2 nếu dùng tới cuối trận")]
    public int maxPhase = 2;
    [Tooltip("Thời gian hồi chiêu (giây) tính từ lúc đòn kết thúc; trong lúc hồi boss không dùng lại đòn này")]
    public float cooldown = 4f;

    public float ReadyAt { get; set; }
    public bool Ready => Time.time >= ReadyAt;

    public abstract IEnumerator Run(BossController boss);
}
