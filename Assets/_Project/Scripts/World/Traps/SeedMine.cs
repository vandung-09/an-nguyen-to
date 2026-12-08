using UnityEngine;

public class SeedMine : MonoBehaviour
{
    public AudioClip crumbleShakeSound;
    public AudioClip bombSound;

    public SpriteRenderer sr;
    public SpriteRenderer ring;
    public float trigger = 1.6f;
    public float fuse = 0.7f;
    public float radius = 1.4f;
    public float regrow = 4f;
    public LayerMask playerMask;
    public GameObject burstFx;

    float fuseLeft = -1f;
    float gone;
    Vector3 baseScale;

    void Awake() { baseScale = sr.transform.localScale; if (ring != null) ring.enabled = false; }

    void Update()
    {
        if (gone > 0f)
        {
            gone -= Time.deltaTime;
            if (gone <= 0f) { sr.enabled = true; sr.transform.localScale = baseScale * 0.3f; }
            return;
        }
        if (sr.transform.localScale.x < baseScale.x) sr.transform.localScale = Vector3.MoveTowards(sr.transform.localScale, baseScale, Time.deltaTime);
        var p = PlayerController.Instance;
        if (fuseLeft < 0f)
        {
            if (p != null && Vector2.Distance(p.transform.position + Vector3.up * 0.4f, transform.position) < trigger)
            {
                fuseLeft = fuse;
                if (ring != null) ring.enabled = true;
                Sound.PlayAt(crumbleShakeSound, transform.position, 0.14f);
            }
            return;
        }
        fuseLeft -= Time.deltaTime;
        float k = 1f - fuseLeft / fuse;
        sr.transform.localScale = baseScale * (1f + 0.45f * k);
        sr.color = (int)(Time.time * Mathf.Lerp(8f, 24f, k)) % 2 == 0 ? Color.white : new Color(1f, 0.4f, 0.9f);
        if (ring != null) ring.color = new Color(0.85f, 0.3f, 1f, Mathf.Lerp(0.15f, 0.45f, k));
        if (fuseLeft <= 0f) Burst();
    }

    void Burst()
    {
        fuseLeft = -1f;
        gone = regrow;
        sr.enabled = false;
        sr.color = Color.white;
        if (ring != null) ring.enabled = false;
        Sound.PlayAt(bombSound, transform.position, 0.8f);
        CameraFollow.Shake(0.1f, 0.2f);
        if (burstFx != null) Instantiate(burstFx, transform.position, Quaternion.identity);
        var hit = Physics2D.OverlapCircle(transform.position, radius, playerMask);
        if (hit != null) Hazard.Apply(hit, transform.position, 1);
    }
}
