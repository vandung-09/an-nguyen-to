using System.Collections;
using UnityEngine;

public class FallingStalactite : MonoBehaviour
{
    public AudioClip stalactiteCrackSound;
    public AudioClip stalactiteBreakSound;

    public SpriteRenderer sr;
    public BoxCollider2D hitBox;
    public LayerMask playerMask;
    public LayerMask groundMask;
    public GameObject breakFx;
    public float triggerHalfWidth = 1.1f;
    public float triggerDepth = 9f;
    public float shake = 0.4f;
    public float gravity = 35f;
    public float respawn = 3f;
    public int damage = 1;

    Vector3 home;
    bool busy;

    void Start()
    {
        home = transform.position;
    }

    void Update()
    {
        if (busy || PlayerController.Instance == null) return;
        var p = PlayerController.Instance.transform.position;
        if (Mathf.Abs(p.x - home.x) < triggerHalfWidth && p.y < home.y && home.y - p.y < triggerDepth)
            StartCoroutine(Fall());
    }

    IEnumerator Fall()
    {
        busy = true;
        Sound.PlayAt(stalactiteCrackSound, transform.position, 0.5f);
        float t = 0f;
        while (t < shake)
        {
            t += Time.deltaTime;
            transform.position = home + (Vector3)(Random.insideUnitCircle * 0.05f);
            yield return null;
        }
        transform.position = home;
        float v = 0f;
        while (true)
        {
            v += gravity * Time.deltaTime;
            float step = v * Time.deltaTime;
            var b = hitBox.bounds;
            var hit = Physics2D.OverlapBox(b.center, b.size, 0f, playerMask);
            if (hit != null)
            {
                Hazard.Apply(hit, b.center + Vector3.up, damage);
                break;
            }
            if (Physics2D.Raycast(new Vector2(b.center.x, b.min.y), Vector2.down, step + 0.05f, groundMask)) break;
            transform.position += Vector3.down * step;
            if (home.y - transform.position.y > 40f) break;
            yield return null;
        }
        if (breakFx != null) Instantiate(breakFx, new Vector3(transform.position.x, hitBox.bounds.min.y + 0.3f, 0f), Quaternion.identity);
        Sound.PlayAt(stalactiteBreakSound, transform.position, 0.6f);
        sr.enabled = false;
        yield return new WaitForSeconds(respawn);
        transform.position = home;
        sr.enabled = true;
        var c = sr.color;
        for (float a = 0f; a < 1f; a += Time.deltaTime * 2f)
        {
            sr.color = new Color(c.r, c.g, c.b, a);
            yield return null;
        }
        sr.color = new Color(c.r, c.g, c.b, 1f);
        busy = false;
    }
}
