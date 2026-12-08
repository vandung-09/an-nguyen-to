using UnityEngine;

public class TimedHazard : MonoBehaviour
{
    public float armTime = 0.25f;
    public float life = 1.6f;
    public int damage = 1;
    public SpriteRenderer sr;

    float t;

    void Update()
    {
        t += Time.deltaTime;
        if (sr != null)
        {
            var c = sr.color;
            c.a = t < armTime ? t / armTime * 0.6f : t > life - 0.3f ? Mathf.Clamp01((life - t) / 0.3f) : 1f;
            sr.color = c;
        }
        if (t >= life) Destroy(gameObject);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (t < armTime || !other.CompareTag("Player")) return;
        Hazard.Apply(other, transform.position, damage);
    }
}
