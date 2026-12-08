using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class BoulderTrap : MonoBehaviour
{
    public AudioClip crusherWarnSound;
    public AudioClip crusherSound;
    public AudioClip wallBreakSound;

    public Vector2 start;
    public float direction = -1f;
    public float travel = 30f;
    public float speed = 6.5f;
    public float radius = 0.9f;
    public float warnTime = 0.9f;
    public float cooldown = 3f;
    public Sprite sprite;
    public GameObject breakFx;
    public GameObject warnFx;

    float readyAt;
    bool playerInside;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = true;
        if (Time.time >= readyAt) StartCoroutine(Roll());
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInside = false;
    }

    void Update()
    {
        if (playerInside && Time.time >= readyAt) StartCoroutine(Roll());
    }

    IEnumerator Roll()
    {
        readyAt = Time.time + warnTime + travel / speed + cooldown;
        CameraFollow.Shake(0.04f, warnTime);
        Sound.PlayAt(crusherWarnSound, start, 0.3f);
        if (warnFx != null) Instantiate(warnFx, start + Vector2.up * radius, Quaternion.identity);
        yield return new WaitForSeconds(warnTime);

        var g = new GameObject("Boulder");
        g.layer = gameObject.layer;
        g.transform.position = start;
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Props";
        sr.sortingOrder = 8;
        float s = sprite != null ? radius * 2f / sprite.bounds.size.x : 1f;
        g.transform.localScale = Vector3.one * s;
        var col = g.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = radius / s * 0.9f;
        var rb = g.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        g.AddComponent<Hazard>().damage = 1;
        Sound.PlayAt(crusherSound, start, 1f);

        float moved = 0f, rumble = 0f;
        while (moved < travel && g != null)
        {
            float step = speed * Time.deltaTime;
            moved += step;
            g.transform.position += Vector3.right * direction * step;
            g.transform.Rotate(0f, 0f, -direction * step / radius * Mathf.Rad2Deg);
            rumble -= Time.deltaTime;
            if (rumble <= 0f) { rumble = 0.35f; CameraFollow.Shake(0.03f, 0.2f); }
            yield return null;
        }
        if (g == null) yield break;
        if (breakFx != null) Instantiate(breakFx, g.transform.position + Vector3.down * radius * 0.5f, Quaternion.identity);
        Sound.PlayAt(wallBreakSound, g.transform.position, 0.7f);
        CameraFollow.Shake(0.12f, 0.25f);
        Destroy(g);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.2f);
        Gizmos.DrawWireSphere(start, radius);
        Gizmos.DrawLine(start, start + Vector2.right * direction * travel);
    }
}
