using UnityEngine;

public class LavaTide : MonoBehaviour
{
    public AudioClip crumbleShakeSound;
    public AudioClip bossRoarSound;
    public AudioClip hurtSound;

    public Transform body;
    public Transform surface;
    public BoxCollider2D zone;
    public float bottomY;
    public float lowY;
    public float highY;
    public float width;
    public float lowTime = 3f;
    public float warnTime = 1.2f;
    public float riseTime = 1.4f;
    public float highTime = 2.2f;
    public float fallTime = 1.4f;
    public float offset;
    public Transform safePoint;
    public BubbleEmitter bubbles;

    public bool chase;
    public float chaseSpeed = 1.1f;
    public float triggerY;
    public float exitY;
    public float triggerMinX, triggerMaxX;

    public float Level { get; private set; }
    public bool Warning { get; private set; }
    public bool Chasing { get; private set; }

    float baseRate;
    float hitCooldown;
    bool finished;

    void Start()
    {
        Level = lowY;
        if (bubbles != null) baseRate = bubbles.rate;
        Apply();
    }

    void Update()
    {
        hitCooldown -= Time.deltaTime;
        if (chase) UpdateChase();
        else UpdateTide();
        Apply();
    }

    void UpdateTide()
    {
        float period = lowTime + warnTime + riseTime + highTime + fallTime;
        float t = Mathf.Repeat(Time.time + offset, period);
        bool wasWarning = Warning;
        Warning = false;
        if (t < lowTime) Level = lowY;
        else if ((t -= lowTime) < warnTime) { Level = lowY; Warning = true; }
        else if ((t -= warnTime) < riseTime) Level = Mathf.Lerp(lowY, highY, Mathf.SmoothStep(0f, 1f, t / riseTime));
        else if ((t -= riseTime) < highTime) Level = highY;
        else Level = Mathf.Lerp(highY, lowY, Mathf.SmoothStep(0f, 1f, (t - highTime) / fallTime));
        if (Warning && !wasWarning)
        {
            Sound.PlayAt(crumbleShakeSound, new Vector3(transform.position.x, lowY, 0f), 0.16f);
            if (Near()) CameraFollow.Shake(0.06f, warnTime);
        }
        if (bubbles != null) bubbles.rate = Warning ? baseRate * 4f : baseRate;
    }

    void UpdateChase()
    {
        var p = PlayerController.Instance;
        if (p == null) return;
        var pos = p.transform.position;
        bool inShaft = pos.x > triggerMinX && pos.x < triggerMaxX;
        if (!Chasing && !finished && inShaft && pos.y > triggerY && pos.y < exitY)
        {
            Chasing = true;
            Sound.Play(bossRoarSound, 0.4f);
            GameManager.Announce("Dung nham đang dâng! Leo nhanh lên!");
        }
        if (Chasing)
        {
            Level = Mathf.Min(highY, Level + chaseSpeed * Time.deltaTime);
            CameraFollow.Shake(0.02f, 0.1f);
            if (inShaft && pos.y >= exitY) { Chasing = false; finished = true; }
        }
        else if (Level > lowY) Level = Mathf.Max(lowY, Level - 4f * Time.deltaTime);
        if (finished && (!inShaft || pos.y < triggerY - 1f) && pos.y < exitY - 2f) finished = false;
        if (bubbles != null) bubbles.rate = Chasing ? baseRate * 3f : baseRate;
    }

    public void Snap()
    {
        Level = lowY;
        Apply();
    }

    bool Near()
    {
        var p = PlayerController.Instance;
        if (p == null) return false;
        var c = new Vector2(transform.position.x, Level);
        return Mathf.Abs(p.transform.position.x - c.x) < width * 0.5f + 8f && Mathf.Abs(p.transform.position.y - Level) < 10f;
    }

    void Apply()
    {
        float h = Mathf.Max(0.05f, Level - bottomY);
        if (body != null)
        {
            body.position = new Vector3(transform.position.x, bottomY + h * 0.5f, 0f);
            var s = body.localScale;
            s.y = h / 0.25f;
            body.localScale = s;
        }
        if (surface != null) surface.position = new Vector3(transform.position.x, Level, 0f);
        if (zone != null)
        {
            zone.size = new Vector2(width - 0.2f, Mathf.Max(0.3f, h - 0.25f));
            zone.offset = new Vector2(0f, -0.25f - zone.size.y * 0.5f);
            zone.transform.position = new Vector3(transform.position.x, Level, 0f);
        }
    }

    public void Touch(Collider2D other)
    {
        if (hitCooldown > 0f || !other.CompareTag("Player")) return;
        var pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;
        var health = pc.GetComponent<PlayerHealth>();
        if (health == null || health.Dead) return;
        hitCooldown = 1.2f;
        Sound.PlayAt(hurtSound, pc.transform.position, 0.65f);
        if (chase)
        {
            Chasing = false;
            finished = false;
            Level = lowY;
            health.Fall(safePoint != null ? (Vector2)safePoint.position : pc.LastSafe);
            return;
        }
        Vector2 back = pc.LastSafe;
        if (safePoint != null && back.y < highY + 0.3f && Mathf.Abs(back.x - transform.position.x) < width * 0.5f + 1f)
            back = safePoint.position;
        health.Fall(back);
    }
}
