using UnityEngine;

public class EnemyBomb : MonoBehaviour
{
    public AudioClip throwSound;
    public AudioClip crumbleShakeSound;
    public AudioClip bombSound;

    public SpriteAnimator anim;
    public SpriteRenderer sr;
    public float gravityScale = 1.6f;
    public float fuse = 0.75f;
    public float radius = 1.2f;
    public int damage = 1;
    public float lifetime = 6f;
    public LayerMask playerMask;
    public LayerMask groundMask;
    public GameObject explosionFx;
    public Vector2 fxOffset = new Vector2(0f, 0.95f);
    public SpriteRenderer ring;

    const float BodyRadius = 0.2f;
    Vector2 velocity;
    bool landed;
    float fuseLeft;
    float age;

    public void LaunchTo(Vector2 target, float flightTime)
    {
        var g = Physics2D.gravity * gravityScale;
        var d = target - (Vector2)transform.position;
        velocity = (d - 0.5f * g * flightTime * flightTime) / flightTime;
    }

    void Start()
    {
        if (ring != null) ring.enabled = false;
        Sound.PlayAt(throwSound, transform.position, 0.28f);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age > lifetime) { Destroy(gameObject); return; }
        if (landed)
        {
            fuseLeft -= Time.deltaTime;
            float k = 1f - fuseLeft / fuse;
            float rate = Mathf.Lerp(6f, 22f, k);
            if (sr != null) sr.color = (int)(Time.time * rate) % 2 == 0 ? Color.white : new Color(1f, 0.35f, 0.3f);
            if (ring != null) ring.color = new Color(1f, 0.3f, 0.25f, Mathf.Lerp(0.15f, 0.45f, k));
            if (fuseLeft <= 0f) Explode();
            return;
        }

        velocity += Physics2D.gravity * gravityScale * Time.deltaTime;
        Vector2 pos = transform.position;
        Vector2 step = velocity * Time.deltaTime;
        var hit = Physics2D.CircleCast(pos, BodyRadius, step.normalized, step.magnitude, groundMask);
        if (hit.collider != null)
        {
            if (hit.normal.y > 0.5f)
            {
                transform.position = hit.centroid;
                Land();
                return;
            }
            transform.position = hit.centroid + hit.normal * 0.02f;
            if (Mathf.Abs(hit.normal.x) > 0.5f) velocity.x = -velocity.x * 0.3f;
            if (hit.normal.y < -0.5f) velocity.y = Mathf.Min(0f, velocity.y);
            return;
        }
        transform.position = pos + step;
    }

    void Land()
    {
        landed = true;
        fuseLeft = fuse;
        velocity = Vector2.zero;
        if (anim != null) anim.Play("fuse", true);
        if (ring != null) ring.enabled = true;
        Sound.PlayAt(crumbleShakeSound, transform.position, 0.12f);
    }

    void Explode()
    {
        CameraFollow.Shake(0.12f, 0.2f);
        Sound.PlayAt(bombSound, transform.position, 1f);
        var hit = Physics2D.OverlapCircle(transform.position, radius, playerMask);
        if (hit != null)
        {
            var t = hit.GetComponentInParent<IDamageable>();
            if (t != null) t.TakeHit(new HitInfo { damage = damage, origin = transform.position, source = HitSource.Enemy, explosive = true });
        }
        if (explosionFx != null) Instantiate(explosionFx, transform.position + (Vector3)fxOffset, Quaternion.identity);
        Destroy(gameObject);
    }
}
