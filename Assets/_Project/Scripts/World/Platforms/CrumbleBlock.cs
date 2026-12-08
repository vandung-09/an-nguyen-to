using System.Collections;
using UnityEngine;

public class CrumbleBlock : MonoBehaviour
{
    public AudioClip crumbleShakeSound;
    public AudioClip crumbleSound;

    public float delay = 0.4f;
    public float respawnTime = 2.5f;

    Collider2D col;
    SpriteRenderer sr;
    Vector3 origin;
    bool busy;

    void Awake()
    {
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        origin = transform.position;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (busy || !collision.collider.CompareTag("Player")) return;
        if (collision.transform.position.y >= col.bounds.max.y - 0.1f) StartCoroutine(Crumble());
    }

    IEnumerator Crumble()
    {
        busy = true;
        Sound.PlayAt(crumbleShakeSound, transform.position, 0.2f);
        float t = 0f;
        while (t < delay)
        {
            t += Time.deltaTime;
            transform.position = origin + (Vector3)(Random.insideUnitCircle * 0.04f);
            yield return null;
        }
        transform.position = origin;
        Sound.PlayAt(crumbleSound, transform.position, 0.5f);
        col.enabled = false;
        sr.enabled = false;
        yield return new WaitForSeconds(respawnTime);
        col.enabled = true;
        sr.enabled = true;
        busy = false;
    }
}
