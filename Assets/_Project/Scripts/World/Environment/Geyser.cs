using System.Collections;
using UnityEngine;

public class Geyser : MonoBehaviour
{
    public AudioClip geyserWarnSound;
    public AudioClip geyserSound;

    public SpriteAnimator baseAnim;
    public BubbleEmitter bubbles;
    public GameObject column;
    public BoxCollider2D zone;
    public float liftSpeed = 12f;
    public float startDelay;
    public float offTime = 2f;
    public float warnTime = 0.6f;
    public float onTime = 1.8f;

    bool active;

    IEnumerator Start()
    {
        column.SetActive(false);
        Idle();
        yield return new WaitForSeconds(startDelay);
        while (true)
        {
            yield return new WaitForSeconds(offTime);
            baseAnim.GetComponent<SpriteRenderer>().enabled = true;
            baseAnim.Play("warn");
            if (bubbles != null) bubbles.rate = 9f;
            Sound.PlayAt(geyserWarnSound, transform.position, 0.4f);
            yield return new WaitForSeconds(warnTime);
            baseAnim.Play("on");
            column.SetActive(true);
            active = true;
            Sound.PlayAt(geyserSound, transform.position, 0.55f);
            yield return new WaitForSeconds(onTime);
            active = false;
            column.SetActive(false);
            Idle();
        }
    }

    void Idle()
    {
        baseAnim.Play("idle");
        baseAnim.GetComponent<SpriteRenderer>().enabled = false;
        if (bubbles != null) bubbles.rate = 1.5f;
    }

    void FixedUpdate()
    {
        if (!active || PlayerController.Instance == null) return;
        var p = PlayerController.Instance;
        if (!zone.bounds.Contains(new Vector3(p.transform.position.x, p.transform.position.y + 0.4f, zone.bounds.center.z))) return;
        var rb = p.GetComponent<Rigidbody2D>();
        var v = rb.linearVelocity;
        if (v.y < liftSpeed) v.y = liftSpeed;
        rb.linearVelocity = v;
    }
}
