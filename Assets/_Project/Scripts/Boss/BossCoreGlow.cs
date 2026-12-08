using UnityEngine;
using UnityEngine.Rendering.Universal;

public class BossCoreGlow : MonoBehaviour
{
    public AudioClip noticeSound;

    public BossController boss;
    public SpriteRenderer heart;
    public Sprite sealedSprite;
    public Sprite openSprite;
    public Light2D glow;

    bool wasOpen;
    Vector3 baseScale;

    void Start() { if (heart != null) baseScale = heart.transform.localScale; }

    void Update()
    {
        if (boss == null) { if (heart != null) heart.enabled = false; if (glow != null) glow.enabled = false; return; }
        bool open = boss.Active && boss.Resting && !boss.Dead;
        if (open != wasOpen)
        {
            wasOpen = open;
            if (open) Sound.PlayAt(noticeSound, transform.position, 0.12f);
        }
        heart.sprite = open ? openSprite : sealedSprite;
        float pulse = 1f + (open ? 0.08f : 0.02f) * Mathf.Sin(Time.time * (open ? 9f : 3f));
        heart.transform.localScale = baseScale * pulse;
        heart.color = open ? Color.white : new Color(0.6f, 0.55f, 0.65f);
        if (glow != null)
        {
            glow.enabled = open;
            glow.intensity = 1.2f + 0.4f * Mathf.Sin(Time.time * 9f);
        }
    }
}
