using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class LiftPlatform : MonoBehaviour
{
    public AudioClip stoneRiseSound;

    public Vector2 bottom;
    public Vector2 top;
    public float speed = 2.6f;
    public float boardDelay = 0.6f;

    Rigidbody2D rb;
    Collider2D col;
    Vector2 target;
    float onTimer;
    bool waitLeave;
    float offTimer;

    public bool AtTop => Vector2.Distance(rb.position, top) < 0.05f;
    public bool Moving => Vector2.Distance(rb.position, target) > 0.02f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.position = bottom;
        target = bottom;
    }

    void FixedUpdate()
    {
        if (Moving)
        {
            rb.MovePosition(Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime));
            return;
        }
        if (waitLeave)
        {
            offTimer = Near() ? 0f : offTimer + Time.fixedDeltaTime;
            if (offTimer > 0.25f) { waitLeave = false; onTimer = 0f; }
            return;
        }
        if (PlayerOn())
        {
            onTimer += Time.fixedDeltaTime;
            if (onTimer >= boardDelay) Go(AtTop ? bottom : top);
        }
        else onTimer = 0f;
    }

    bool PlayerOn()
    {
        var p = PlayerController.Instance;
        if (p == null || !p.Grounded) return false;
        var b = col.bounds;
        var pos = p.transform.position;
        return pos.x > b.min.x - 0.1f && pos.x < b.max.x + 0.1f && Mathf.Abs(pos.y - b.max.y) < 0.2f;
    }

    bool Near()
    {
        var p = PlayerController.Instance;
        if (p == null) return false;
        var b = col.bounds;
        var pos = p.transform.position;
        return pos.x > b.min.x - 0.2f && pos.x < b.max.x + 0.2f && pos.y > b.max.y - 0.3f && pos.y < b.max.y + 1.2f;
    }

    void Go(Vector2 end)
    {
        if (Vector2.Distance(target, end) < 0.01f && !Moving) return;
        target = end;
        waitLeave = true;
        offTimer = 0f;
        onTimer = 0f;
        Sound.PlayAt(stoneRiseSound, rb.position, 0.45f);
    }

    public void Call(bool toTop)
    {
        var end = toTop ? top : bottom;
        if (Vector2.Distance(rb.position, end) < 0.05f) return;
        target = end;
        waitLeave = Near();
        offTimer = 0f;
        onTimer = 0f;
        Sound.PlayAt(stoneRiseSound, rb.position, 0.45f);
    }
}
