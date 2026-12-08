using UnityEngine;

public class SporePod : MonoBehaviour, IDamageable
{
    public AudioClip bossTellSound;
    public AudioClip bossShotSound;
    public AudioClip hitSound;
    public AudioClip enemyDieSound;

    public SpriteRenderer sr;
    public Sprite closedSprite;
    public Sprite openSprite;
    public Projectile boltPrefab;
    public float range = 9f;
    public float interval = 3.2f;
    public float telegraph = 0.7f;
    public float boltSpeed = 4f;
    public int hp = 3;
    public GameObject breakFx;

    float timer;
    bool warning;
    Vector3 baseScale;

    void Awake() { baseScale = sr.transform.localScale; timer = interval * 0.5f; }

    void Update()
    {
        var p = PlayerController.Instance;
        if (p == null) return;
        Vector2 to = (Vector2)p.transform.position + Vector2.up * 0.45f - (Vector2)transform.position;
        if (to.magnitude > range) { warning = false; sr.sprite = closedSprite; sr.transform.localScale = baseScale; return; }
        timer -= Time.deltaTime;
        if (!warning && timer <= telegraph) { warning = true; Sound.PlayAt(bossTellSound, transform.position, 0.22f); }
        if (warning)
        {
            float k = 1f - Mathf.Clamp01(timer / telegraph);
            sr.sprite = openSprite;
            sr.transform.localScale = baseScale * (1f + 0.25f * k);
            sr.color = (int)(Time.time * 14f) % 2 == 0 ? Color.white : new Color(1f, 0.6f, 1f);
        }
        if (timer <= 0f)
        {
            timer = interval;
            warning = false;
            sr.sprite = closedSprite;
            sr.transform.localScale = baseScale;
            sr.color = Color.white;
            var bolt = Instantiate(boltPrefab, transform.position, Quaternion.identity);
            bolt.Launch(to.normalized * boltSpeed);
            Sound.PlayAt(bossShotSound, transform.position, 0.3f);
        }
    }

    public void TakeHit(HitInfo hit)
    {
        if (hit.source == HitSource.Enemy) return;
        hp -= hit.damage > 0 ? 1 : 0;
        Sound.PlayAt(hitSound, transform.position, 0.42f);
        if (hp > 0) { sr.color = new Color(1f, 0.5f, 0.5f); return; }
        Sound.PlayAt(enemyDieSound, transform.position, 0.55f);
        if (breakFx != null) Instantiate(breakFx, transform.position, Quaternion.identity);
        if (GameManager.Instance != null) GameManager.Instance.Data.coins += 2;
        Destroy(gameObject);
    }
}
