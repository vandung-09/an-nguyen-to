using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PushBlock : MonoBehaviour
{
    public AudioClip wallBreakSound;
    public AudioClip stoneRiseSound;

    public float pushSpeed = 1.7f;
    public GameObject breakFx;

    Rigidbody2D rb;
    Collider2D col;
    Vector2 home;
    float pushTimer;
    float dir;
    bool broken;

    public bool Broken => broken;
    public Vector2 Home => home;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        home = rb.position;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (broken || !collision.collider.CompareTag("Player")) return;
        var p = collision.transform;
        float dx = transform.position.x - p.position.x;
        float input = GameInput.Horizontal;
        bool beside = p.position.y < col.bounds.max.y - 0.3f;
        if (!beside || Mathf.Abs(input) < 0.1f || Mathf.Sign(dx) != Mathf.Sign(input)) return;
        PlayerController.Instance.Pushing = true;
        pushTimer = 0.08f;
        dir = Mathf.Sign(input);
        var prb = collision.rigidbody;
        if (prb != null)
        {
            var pv = prb.linearVelocity;
            pv.x = Mathf.Clamp(pv.x, -pushSpeed, pushSpeed);
            prb.linearVelocity = pv;
        }
    }

    void FixedUpdate()
    {
        if (broken) return;
        var v = rb.linearVelocity;
        if (pushTimer > 0f)
        {
            pushTimer -= Time.fixedDeltaTime;
            v.x = dir * pushSpeed;
        }
        else v.x = 0f;
        rb.linearVelocity = v;
    }

    public void Shatter()
    {
        if (broken) return;
        StartCoroutine(ShatterRoutine());
    }

    IEnumerator ShatterRoutine()
    {
        broken = true;
        if (breakFx != null) Instantiate(breakFx, transform.position, Quaternion.identity);
        Sound.PlayAt(wallBreakSound, transform.position, 0.7f);
        CameraFollow.Shake(0.12f, 0.25f);
        GameManager.Announce("Khối đá vỡ! Nó sẽ mọc lại ở chỗ cũ, đẩy lại từ đầu");
        SetVisible(false);
        yield return new WaitForSeconds(1.2f);
        rb.linearVelocity = Vector2.zero;
        rb.position = home;
        transform.position = home;
        SetVisible(true);
        if (breakFx != null) Instantiate(breakFx, home, Quaternion.identity);
        Sound.PlayAt(stoneRiseSound, home, 0.65f);
        broken = false;
    }

    void SetVisible(bool on)
    {
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>()) sr.enabled = on;
        col.enabled = on;
        rb.simulated = on;
    }
}
