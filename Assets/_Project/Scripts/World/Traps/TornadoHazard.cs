using UnityEngine;

public class TornadoHazard : MonoBehaviour
{
    public AudioClip geyserSound;

    public int damage = 1;
    public float launchUp = 11f;
    public float launchSide = 6f;
    public SpriteRenderer[] wisps;

    void OnTriggerEnter2D(Collider2D other) => Hit(other);
    void OnTriggerStay2D(Collider2D other) => Hit(other);

    void Hit(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var health = other.GetComponentInParent<PlayerHealth>();
        if (health == null || health.Dead) return;
        int before = health.Current;
        Hazard.Apply(other, transform.position, damage);
        if (health.Current >= before) return;
        var rb = other.attachedRigidbody;
        if (rb != null)
            rb.linearVelocity = new Vector2(Mathf.Sign(other.transform.position.x - transform.position.x + 0.01f) * launchSide, launchUp);
        Sound.PlayAt(geyserSound, transform.position, 0.33f);
    }

    void Update()
    {
        for (int i = 0; i < wisps.Length; i++)
            if (wisps[i] != null) wisps[i].flipX = (int)(Time.time * (9f + i * 2f)) % 2 == 0;
    }
}
