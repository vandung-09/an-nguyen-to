using UnityEngine;

public class ThornTendril : MonoBehaviour
{
    public AudioClip bossTellSound;
    public AudioClip slash2Sound;

    public SpriteRenderer knot;
    public SpriteRenderer vine;
    public BoxCollider2D hitBox;
    public float direction = 1f;
    public float length = 5f;
    public Vector2 watch = new Vector2(6f, 2.5f);
    public float warn = 0.55f;
    public float hold = 0.45f;
    public float rest = 1.2f;

    enum S { Idle, Warn, Out, Hold, Back, Rest }
    S state;
    float t;
    float len;

    void Start() { Apply(0f); }

    void Update()
    {
        t += Time.deltaTime;
        switch (state)
        {
            case S.Idle:
                if (Sees()) { state = S.Warn; t = 0f; Sound.PlayAt(bossTellSound, transform.position, 0.2f); }
                knot.color = Color.white;
                break;
            case S.Warn:
                knot.color = (int)(t * 16f) % 2 == 0 ? Color.white : new Color(1f, 0.5f, 1f);
                if (t >= warn) { state = S.Out; t = 0f; Sound.PlayAt(slash2Sound, transform.position, 0.48f); }
                break;
            case S.Out:
                Apply(Mathf.Lerp(0f, length, t / 0.14f));
                if (t >= 0.14f) { state = S.Hold; t = 0f; }
                break;
            case S.Hold:
                if (t >= hold) { state = S.Back; t = 0f; }
                break;
            case S.Back:
                Apply(Mathf.Lerp(length, 0f, t / 0.35f));
                if (t >= 0.35f) { state = S.Rest; t = 0f; }
                break;
            case S.Rest:
                knot.color = Color.white;
                if (t >= rest) { state = S.Idle; t = 0f; }
                break;
        }
        if (len > 0.2f)
        {
            var hit = Physics2D.OverlapBox(hitBox.bounds.center, hitBox.bounds.size, 0f, LayerMask.GetMask("Player"));
            if (hit != null) Hazard.Apply(hit, transform.position, 1);
        }
    }

    bool Sees()
    {
        var p = PlayerController.Instance;
        if (p == null) return false;
        Vector2 d = (Vector2)p.transform.position + Vector2.up * 0.45f - (Vector2)transform.position;
        return d.x * direction > 0f && Mathf.Abs(d.x) < watch.x && Mathf.Abs(d.y) < watch.y;
    }

    void Apply(float l)
    {
        len = l;
        vine.enabled = l > 0.05f;
        vine.size = new Vector2(Mathf.Max(0.05f, l), vine.size.y);
        vine.transform.localPosition = new Vector3(direction * l * 0.5f, 0f, 0f);
        hitBox.size = new Vector2(Mathf.Max(0.05f, l), 0.5f);
        hitBox.offset = new Vector2(direction * l * 0.5f, 0f);
    }
}
