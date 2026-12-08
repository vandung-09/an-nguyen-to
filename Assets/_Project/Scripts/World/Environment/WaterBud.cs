using UnityEngine;

public class WaterBud : MonoBehaviour, IDamageable
{
    public AudioClip waterBurstSound;
    public AudioClip keySound;
    public AudioClip crumbleSound;

    public SpriteRenderer sr;
    public GameObject dropHint;
    public Sprite closedSprite;
    public Sprite openSprite;
    public Collider2D platform;
    public float bloomTime = 10f;
    public float spread = 4.6f;
    static readonly System.Collections.Generic.List<WaterBud> all = new System.Collections.Generic.List<WaterBud>();
    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    float left;

    public bool Open => left > 0f;

    void Start() { Set(false); }

    public void TakeHit(HitInfo hit)
    {
        bool water = hit.source == HitSource.Water || (hit.explosive && hit.source != HitSource.Enemy && GameManager.Instance.Data.sigils[0]);
        if (!water) { if (hit.source != HitSource.Enemy) GameManager.Announce("Đài mầm chỉ nở khi gặp NƯỚC — nhận Ấn Nước rồi ném bom (K)"); return; }
        Sound.PlayAt(waterBurstSound, transform.position, 0.85f);
        Sound.Play(keySound, 0.36f);
        Bloom();
    }

    void Bloom()
    {
        if (left >= bloomTime - 0.01f) return;
        left = bloomTime;
        Set(true);
        foreach (var o in all.ToArray())
            if (o != this && Mathf.Abs(o.transform.position.y - transform.position.y) < 1f && Mathf.Abs(o.transform.position.x - transform.position.x) <= spread)
                o.Bloom();
    }

    void Update()
    {
        if (left <= 0f) return;
        left -= Time.deltaTime;
        if (left <= 0f) { Set(false); Sound.PlayAt(crumbleSound, transform.position, 0.25f); return; }
        if (sr != null) sr.color = left < 2f && (int)(left * 10f) % 2 == 0 ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
    }

    void Set(bool open)
    {
        if (sr == null) return;
        sr.sprite = open ? openSprite : closedSprite;
        sr.color = open ? Color.white : new Color(0.42f, 0.36f, 0.5f, 0.7f);
        sr.transform.localScale = Vector3.one * (open ? 1.25f : 0.9f);
        if (dropHint != null) dropHint.SetActive(!open);
        platform.enabled = open;
    }
}
