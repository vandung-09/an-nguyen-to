using System.Collections;
using UnityEngine;

public class WaterShield : MonoBehaviour
{
    public AudioClip waterBurstSound;
    public AudioClip potionPickSound;

    const float Size = 0.6f;
    static readonly Vector2 Center = new Vector2(0f, 0.48f);
    PlayerHealth health;
    SpriteRenderer body, bubble;
    bool ready, hadSigil;
    float readyAt;
    float showScale;
    float formedAt;

    public bool Ready => ready;
    public float CooldownLeft => ready ? 0f : Mathf.Max(0f, readyAt - Time.time);

    bool Has => GameManager.Instance != null && GameManager.Instance.Data.sigils[0];

    void Start()
    {
        health = GetComponent<PlayerHealth>();
        body = GetComponentInChildren<SpriteRenderer>();
        hadSigil = Has;
        ready = hadSigil;
        showScale = ready ? 1f : 0f;
    }

    void Update()
    {
        bool has = Has;
        if (has && !hadSigil) { ready = true; showScale = 0f; Regrow(); }
        if (!has) ready = false;
        hadSigil = has;

        if (has && !ready && Time.time >= readyAt)
        {
            ready = true;
            showScale = 0f;
            Regrow();
        }

        if (ready && bubble == null) bubble = MakeBubble();
        if (bubble != null)
        {
            bool forming = Time.time < formedAt;
            showScale = ready && !forming ? 1f : 0f;
            bubble.gameObject.SetActive(showScale > 0f);
            float pulse = 1f + 0.025f * Mathf.Sin(Time.time * 4f);
            bubble.sprite = SkillArt.Frame(SkillArt.I.shieldIdle, Time.time, 8f);
            bubble.transform.position = (Vector2)transform.position + Center + new Vector2(0f, 0.02f * Mathf.Sin(Time.time * 3f));
            bubble.transform.localScale = Vector3.one * Size * pulse;
            bubble.color = new Color(1f, 1f, 1f, 0.6f);
        }
    }

    public bool TryBlock()
    {
        if (!Has || !ready) return false;
        ready = false;
        readyAt = Time.time + SigilBalance.WaterShieldCooldown;
        health.SetInvulnerable(SigilBalance.WaterShieldGrace);
        if (TutorialTips.First("shield")) GameManager.Announce("Khiên nước đã đỡ 1 đòn — nở lại sau " + Mathf.RoundToInt(SigilBalance.WaterShieldCooldown) + " giây");
        Shatter();
        return true;
    }

    void Shatter()
    {
        var c0 = (Vector2)transform.position + Center;
        Sound.Play(waterBurstSound, 0.76f);
        CameraFollow.Shake(0.06f, 0.15f);
        FrameFx.Play(SkillArt.I.shieldBreak, 18f, c0, body, 4, false, Size, transform);
        SigilFx.Dot(c0, Vector2.zero, new Color(0.7f, 0.95f, 1f, 0.9f), new Color(0.3f, 0.7f, 1f, 0f), 0.25f, 2.6f, true, 0f, body, 4);
        for (int i = 0; i < 3; i++)
            SigilFx.Dot(c0, Vector2.zero, new Color(0.6f, 0.9f, 1f, 0.5f), new Color(0.3f, 0.7f, 1f, 0f), 0.35f + i * 0.08f, 1.2f + i * 1.0f, true, 0f, body, 3);
        for (int i = 0; i < 28; i++)
        {
            float a = i / 28f * Mathf.PI * 2f + Random.Range(-0.1f, 0.1f);
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            SigilFx.Dot(c0 + dir * 0.5f, dir * Random.Range(2.5f, 6f), Color.Lerp(new Color(0.55f, 0.85f, 1f), Color.white, Random.value * 0.7f), new Color(0.3f, 0.6f, 1f, 1f),
                Random.Range(0.45f, 0.8f), Random.Range(0.1f, 0.22f), Random.value < 0.5f, 9f, body, 4, 1.5f);
        }
        if (bubble != null) bubble.gameObject.SetActive(false);
        showScale = 0f;
    }

    void Regrow()
    {
        Sound.Play(potionPickSound, 0.25f);
        var c0 = (Vector2)transform.position + Center;
        formedAt = Time.time + FrameFx.Play(SkillArt.I.shieldForm, 16f, c0, body, 2, false, Size, transform).Duration;
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            SigilFx.Dot(c0 + dir * 1.1f, -dir * 2.2f, new Color(0.7f, 0.95f, 1f), new Color(0.3f, 0.7f, 1f, 0f), 0.4f, 0.16f, true, 0f, body, 4);
        }
    }

    SpriteRenderer MakeBubble()
    {
        var go = new GameObject("WaterShieldBubble");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SkillArt.I.shieldIdle[0];
        if (body != null) { sr.sortingLayerID = body.sortingLayerID; sr.sortingOrder = body.sortingOrder + 2; }
        else sr.sortingOrder = 20;
        return sr;
    }

    void OnDestroy()
    {
        if (bubble != null) Destroy(bubble.gameObject);
    }
}
