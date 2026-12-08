using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemyBase : MonoBehaviour, IDamageable
{
    public AudioClip hitSound;
    public AudioClip enemyDieSound;

    protected enum State { Patrol, Chase, Hurt, Dead }

    public SpriteAnimator anim;
    public int maxHp = 3;
    public float patrolSpeed = 1.5f;
    public float chaseSpeed = 3f;
    public float sightRange = 6f;
    public float loseRange = 9f;
    public float patrolRange = 3f;
    public int contactDamage = 1;
    public float knockback = 4f;
    public int gold = 1;
    public bool spriteFacesRight = true;
    public LayerMask groundMask;
    public LayerMask playerMask;
    public Projectile projectilePrefab;
    public Transform muzzle;
    public float shootRange = 7f;
    public float shootCooldown = 2f;
    public float flightTime = 0.8f;
    public GameObject dropPrefab;
    [Range(0f, 1f)] public float dropChance = 0.5f;
    [Tooltip("Giáp cứng (Goblin Giáp): trúng đòn không bị đẩy lùi, không bị ngắt đòn")]
    public bool superArmor;
    [Tooltip("Sinh ra tại chỗ khi chết (vệt lửa của Slime lửa)")]
    public GameObject deathSpawn;
    public UnityEvent onDeath;

    protected Rigidbody2D rb;
    protected Collider2D col;
    protected Transform player;
    protected Vector2 origin;
    protected State state;
    protected SpriteRenderer sr;
    protected Color baseColor = Color.white;
    protected int dir = 1;
    protected int facing = 1;

    int hp;
    float hurtTimer;
    float nextShot;

    protected virtual float SightHeight => 3f;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = anim.GetComponent<SpriteRenderer>();
        baseColor = sr.color;
        hp = maxHp;
        origin = transform.position;
        dir = Random.value < 0.5f ? -1 : 1;
    }

    void Start()
    {
        if (PlayerController.Instance != null) player = PlayerController.Instance.transform;
        int tier = LevelInfo.Current != null ? LevelInfo.Current.levelIndex : 0;
        if (tier > 0)
        {
            maxHp = Mathf.RoundToInt(maxHp * (1f + 0.15f * tier));
            hp = maxHp;
            patrolSpeed *= 1f + 0.04f * tier;
            chaseSpeed *= 1f + 0.04f * tier;
        }
    }

    void Update()
    {
        if (state == State.Dead) return;
        ContactDamage();

        if (state == State.Hurt)
        {
            hurtTimer -= Time.deltaTime;
            if (hurtTimer <= 0f) state = State.Patrol;
            return;
        }

        if (player == null) return;
        var toPlayer = (Vector2)player.position - rb.position;
        float range = state == State.Chase ? loseRange : sightRange;
        bool sees = sightRange > 0f && toPlayer.magnitude <= range && Mathf.Abs(toPlayer.y) < SightHeight;
        state = sees ? State.Chase : State.Patrol;
        Tick(toPlayer, sees);
    }

    protected virtual void Tick(Vector2 toPlayer, bool sees)
    {
        if (sees && projectilePrefab != null && toPlayer.magnitude <= shootRange)
        {
            Move(0f);
            Face(toPlayer.x);
            TryThrow();
            return;
        }

        if (sees)
        {
            dir = toPlayer.x >= 0f ? 1 : -1;
            Walk(chaseSpeed, false);
            return;
        }

        float away = transform.position.x - origin.x;
        if (Mathf.Abs(away) > patrolRange && Mathf.Sign(away) == dir) dir = -dir;
        Walk(patrolSpeed, true);
    }

    protected void Walk(float speed, bool turnAtEdges)
    {
        if (Blocked())
        {
            if (turnAtEdges) dir = -dir;
            else speed = 0f;
        }
        Move(dir * speed);
    }

    protected void Move(float vx)
    {
        var v = rb.linearVelocity;
        v.x = vx;
        rb.linearVelocity = v;
        if (Mathf.Abs(vx) > 0.05f)
        {
            Face(vx);
            anim.Play("walk");
        }
        else
        {
            anim.Play("idle");
        }
    }

    protected void StopX()
    {
        var v = rb.linearVelocity;
        v.x = 0f;
        rb.linearVelocity = v;
    }

    protected void Face(float x)
    {
        if (Mathf.Abs(x) < 0.05f) return;
        facing = x > 0f ? 1 : -1;
        var s = anim.transform.localScale;
        s.x = Mathf.Abs(s.x) * facing * (spriteFacesRight ? 1f : -1f);
        anim.transform.localScale = s;
    }

    bool Blocked()
    {
        var b = col.bounds;
        float frontX = b.center.x + dir * (b.extents.x + 0.1f);
        bool wall = Physics2D.OverlapCircle(new Vector2(frontX, b.center.y), 0.1f, groundMask);
        bool ground = Physics2D.Raycast(new Vector2(frontX, b.min.y + 0.1f), Vector2.down, 0.5f, groundMask);
        return wall || !ground;
    }

    void TryThrow()
    {
        if (Time.time < nextShot) return;
        nextShot = Time.time + shootCooldown;
        Vector2 offset = muzzle != null ? new Vector2(muzzle.localPosition.x * facing, muzzle.localPosition.y) : new Vector2(0f, 0.5f);
        var shot = Instantiate(projectilePrefab, rb.position + offset, Quaternion.identity);
        shot.LaunchTo((Vector2)player.position + Vector2.up * 0.4f, flightTime);
    }

    void ContactDamage()
    {
        if (contactDamage <= 0) return;
        var hit = Physics2D.OverlapBox(col.bounds.center, col.bounds.size, 0f, playerMask);
        if (hit == null) return;
        var target = hit.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeHit(new HitInfo { damage = contactDamage, origin = transform.position, source = HitSource.Enemy });
    }

    protected virtual void OnHurt() { }

    public void TakeHit(HitInfo hit)
    {
        if (state == State.Dead) return;
        hp -= hit.damage;
        if (hp <= 0)
        {
            Die();
            return;
        }
        if (hit.dot)
        {
            StartCoroutine(Flash());
            return;
        }
        if (superArmor)
        {
            Sound.PlayAt(hitSound, transform.position, 0.36f);
            StartCoroutine(Flash());
            return;
        }
        state = State.Hurt;
        hurtTimer = 0.3f;
        OnHurt();
        float side = transform.position.x >= hit.origin.x ? 1f : -1f;
        rb.linearVelocity = new Vector2(side * knockback * (1f + hit.knockBonus), 3f + hit.knockBonus);
        if (anim.Has("hurt")) anim.Play("hurt", true);
        StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        sr.color = new Color(1f, 0.4f, 0.4f);
        yield return new WaitForSeconds(0.1f);
        if (state != State.Dead) sr.color = baseColor;
    }

    void Die()
    {
        state = State.Dead;
        StopAllCoroutines();
        Sound.PlayAt(enemyDieSound, transform.position, 0.55f);
        col.enabled = false;
        rb.simulated = false;
        if (gold > 0 && GameManager.Instance != null) GameManager.Instance.Data.coins += gold;
        if (GameManager.Instance != null) GameManager.Instance.Data.kills++;
        if (dropPrefab != null && Random.value <= dropChance) Instantiate(dropPrefab, transform.position + Vector3.up * 0.4f, Quaternion.identity);
        if (deathSpawn != null) Instantiate(deathSpawn, transform.position, Quaternion.identity);
        onDeath.Invoke();
        StartCoroutine(Vanish());
    }

    IEnumerator Vanish()
    {
        sr.color = baseColor;
        if (anim.Has("death"))
        {
            anim.Play("death", true);
            float wait = 0f;
            while (!anim.Finished && wait < 1.2f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
        }
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            var c = sr.color;
            c.a = 1f - t / 0.35f;
            sr.color = c;
            yield return null;
        }
        Destroy(gameObject);
    }
}
