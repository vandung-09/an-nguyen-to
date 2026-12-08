using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    public AudioClip waterBurstSound;
    public AudioClip bombSound;
    public AudioClip splashSound;

    public static int PlayerShots { get; private set; }

    public bool fromPlayer;
    public int damage = 1;
    public HitSource source = HitSource.Water;
    public float gravityScale;
    public float lifetime = 3f;
    public float explodeRadius;
    public LayerMask targetMask;
    public LayerMask groundMask;
    public GameObject burstPrefab;
    [Tooltip("Dời hiệu ứng nổ lên trên (hình nổ vẽ sát đáy khung, đặt tâm ở điểm chạm sẽ bị chìm xuống đất)")]
    public Vector2 burstOffset;
    public bool faceVelocity;
    [Tooltip("Bom có Ấn Đất: nổ bắn đá vụn")]
    public bool earthBurst;
    [Tooltip("Đạn đuổi: bẻ hướng bay về phía người chơi (độ / giây), 0 = bay thẳng")]
    public float homing;

    Vector2 velocity;

    void OnEnable()
    {
        if (fromPlayer) PlayerShots++;
    }

    void OnDestroy()
    {
        if (fromPlayer) PlayerShots--;
    }

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    public void Launch(Vector2 launchVelocity)
    {
        velocity = launchVelocity;
        Orient();
    }

    public void LaunchTo(Vector2 target, float flightTime)
    {
        var g = Physics2D.gravity * gravityScale;
        var d = target - (Vector2)transform.position;
        velocity = (d - 0.5f * g * flightTime * flightTime) / flightTime;
        Orient();
    }

    void Orient()
    {
        if (!faceVelocity)
        {
            if (Mathf.Abs(velocity.x) > 0.01f)
            {
                var s = transform.localScale;
                s.x = Mathf.Abs(s.x) * Mathf.Sign(velocity.x);
                transform.localScale = s;
            }
            return;
        }
        float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void Update()
    {
        if (homing > 0f && PlayerController.Instance != null && velocity.sqrMagnitude > 0.01f)
        {
            Vector2 to = (Vector2)PlayerController.Instance.transform.position + Vector2.up * 0.45f - (Vector2)transform.position;
            float ang = Vector2.SignedAngle(velocity, to);
            velocity = Quaternion.Euler(0f, 0f, Mathf.Clamp(ang, -homing * Time.deltaTime, homing * Time.deltaTime)) * velocity;
            Orient();
        }
        velocity += Physics2D.gravity * gravityScale * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
    }

    HitInfo MakeHit()
    {
        return new HitInfo { damage = damage, origin = transform.position, source = source, explosive = explodeRadius > 0f };
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        int bit = 1 << other.gameObject.layer;
        bool hitGround = (groundMask.value & bit) != 0;
        bool hitTarget = (targetMask.value & bit) != 0;
        if (!hitGround && !hitTarget) return;

        if (hitTarget && !hitGround)
        {
            var target = other.GetComponentInParent<IDamageable>();
            if (target == null) return;
            if (explodeRadius <= 0f) target.TakeHit(MakeHit());
        }

        Burst(hitGround);
    }

    bool FindSurface(out Vector2 point, out Vector2 normal)
    {
        Vector2 dir = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : Vector2.down;
        var hit = Physics2D.Raycast((Vector2)transform.position - dir * 0.6f, dir, 1.4f, groundMask);
        point = hit.collider != null ? hit.point : (Vector2)transform.position;
        normal = hit.collider != null ? hit.normal : -dir;
        return hit.collider != null;
    }

    void Burst(bool hitGround = false)
    {
        if (explodeRadius > 0f)
        {
            CameraFollow.Shake(earthBurst ? 0.16f : 0.12f, 0.2f);
            if (earthBurst)
            {
                var like = GetComponentInChildren<SpriteRenderer>();
                SigilFx.EarthDebris(transform.position, like);
                FrameFx.Play(SkillArt.I.earthBurst, 16f, transform.position, like, 5, false, Mathf.Clamp(explodeRadius * 0.75f, 0.8f, 1.8f));
            }
            Sound.PlayAt(source == HitSource.Water ? waterBurstSound : bombSound, transform.position, 0.9f);
            var seen = new HashSet<IDamageable>();
            foreach (var c in Physics2D.OverlapCircleAll(transform.position, explodeRadius, targetMask))
            {
                var t = c.GetComponentInParent<IDamageable>();
                if (t != null && seen.Add(t)) t.TakeHit(MakeHit());
            }
        }
        if (burstPrefab != null)
        {
            if (explodeRadius > 0f)
            {
                var fx = Instantiate(burstPrefab, transform.position + (Vector3)burstOffset, Quaternion.identity);
                var down = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.4f, Vector2.down, 1.6f, groundMask);
                if (down.collider != null && down.normal.y > 0.5f)
                {
                    float lift = burstOffset.y;
                    var a = fx.GetComponentInChildren<SpriteAnimator>();
                    var sr0 = a != null && a.clips.Count > 0 && a.clips[0].frames != null && a.clips[0].frames.Length > 0 ? a.clips[0].frames[0] : null;
                    if (sr0 != null) lift = -sr0.bounds.min.y * a.transform.lossyScale.y - 0.05f;
                    fx.transform.position = new Vector3(transform.position.x, down.point.y + lift, 0f);
                }
            }
            else
            {
                Vector2 point, normal;
                if (!(hitGround && FindSurface(out point, out normal)))
                {
                    point = transform.position;
                    normal = velocity.sqrMagnitude > 0.0001f ? -velocity.normalized : Vector2.up;
                }
                var fx = Instantiate(burstPrefab, (Vector3)point, Quaternion.FromToRotation(Vector3.up, normal));
                float lift = burstOffset.y;
                var a = fx.GetComponentInChildren<SpriteAnimator>();
                if (a != null && a.clips.Count > 0 && a.clips[0].frames != null && a.clips[0].frames.Length > 0 && a.clips[0].frames[0] != null)
                    lift = -a.clips[0].frames[0].bounds.min.y * a.transform.lossyScale.y - 0.05f;
                fx.transform.position = (Vector3)(point + normal * lift);
            }
        }
        if (explodeRadius <= 0f) Sound.PlayAt(splashSound, transform.position, 0.28f);
        Destroy(gameObject);
    }
}
