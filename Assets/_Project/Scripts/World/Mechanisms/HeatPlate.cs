using UnityEngine;

public class HeatPlate : MonoBehaviour
{
    public AudioClip splashSound;

    public SpriteRenderer[] tiles;
    public float heatTime = 1.1f;
    public float coolRate = 1.2f;
    public Vector2 size = new Vector2(3f, 0.3f);

    float heat;
    float hissTimer;

    static readonly Color Cold = new Color(0.62f, 0.58f, 0.56f);
    static readonly Color Warm = new Color(1f, 0.4f, 0.18f);
    static readonly Color Hot = new Color(1f, 0.95f, 0.75f);

    public float Heat => heat;

    void Update()
    {
        var p = PlayerController.Instance;
        bool on = false;
        if (p != null && p.Grounded)
        {
            var pos = (Vector2)p.transform.position;
            var c = (Vector2)transform.position;
            on = Mathf.Abs(pos.x - c.x) < size.x * 0.5f + 0.2f && pos.y > c.y - 0.1f && pos.y < c.y + 0.35f;
        }
        if (on)
        {
            heat += Time.deltaTime / heatTime;
            hissTimer -= Time.deltaTime;
            if (hissTimer <= 0f) { Sound.PlayAt(splashSound, transform.position, 0.14f); hissTimer = 0.35f; }
            if (heat >= 1f)
            {
                heat = 0.55f;
                var h = p.GetComponent<PlayerHealth>();
                if (h != null && !h.Invulnerable && !h.Dead)
                {
                    h.TakeHit(new HitInfo { damage = 1, origin = (Vector2)p.transform.position + Vector2.down, source = HitSource.Enemy });
                    var rb = p.GetComponent<Rigidbody2D>();
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, 10f);
                }
            }
        }
        else heat = Mathf.Max(0f, heat - coolRate * Time.deltaTime);

        var col = heat < 0.5f ? Color.Lerp(Cold, Warm, heat * 2f) : Color.Lerp(Warm, Hot, (heat - 0.5f) * 2f);
        if (heat > 0.7f && (int)(Time.time * 18f) % 2 == 0) col = Color.Lerp(col, Color.white, 0.4f);
        foreach (var t in tiles) t.color = col;
    }
}
