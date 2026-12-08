using UnityEngine;

public class BouncePad : MonoBehaviour
{
    public AudioClip doubleJumpSound;
    public AudioClip landSound;

    public float launch = 30f;
    public SpriteRenderer sr;
    public Sprite closed;
    public Sprite open;

    float pop;
    Vector3 baseScale;

    void Awake() { if (sr != null) baseScale = sr.transform.localScale; }

    void OnTriggerEnter2D(Collider2D other) => Try(other);
    void OnTriggerStay2D(Collider2D other) => Try(other);

    void Try(Collider2D other)
    {
        if (pop > 0.15f || !other.CompareTag("Player")) return;
        var rb = other.attachedRigidbody;
        if (rb == null || rb.linearVelocity.y > -0.5f) return;
        var pc = other.GetComponentInParent<PlayerController>();
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, launch);
        if (pc != null) { pc.ResetFall(); pc.RefreshAirJumps(); }
        pop = 0.35f;
        Sound.PlayAt(doubleJumpSound, transform.position, 0.45f);
        Sound.PlayAt(landSound, transform.position, 0.18f);
    }

    void Update()
    {
        if (sr == null) return;
        if (pop > 0f)
        {
            pop -= Time.deltaTime;
            float k = pop / 0.35f;
            sr.sprite = open;
            sr.transform.localScale = new Vector3(baseScale.x * (1f + 0.25f * k), baseScale.y * (1f + 0.5f * k), 1f);
        }
        else
        {
            sr.sprite = closed;
            sr.transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + 0.04f * Mathf.Sin(Time.time * 3f)), 1f);
        }
    }
}
