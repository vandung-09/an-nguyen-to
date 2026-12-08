using System.Collections;
using UnityEngine;

public class BossFirePillars : BossAttack
{
    public AudioClip bossLandSound;
    public AudioClip geyserWarnSound;
    public AudioClip geyserSound;

    public float telegraph = 0.6f;
    public int count = 6;
    public float spacing = 1.8f;
    public float step = 0.16f;
    public float warn = 0.55f;
    public float burn = 0.5f;
    public float floorY;
    public Sprite[] warnFrames;
    public Sprite[] pillarFrames;
    public float pillarScale = 0.6f;
    public LayerMask playerMask;

    public override IEnumerator Run(BossController boss)
    {
        yield return boss.Telegraph(telegraph);
        boss.anim.Play("tell", true);
        CameraFollow.Shake(0.12f, 0.3f);
        Sound.Play(bossLandSound, 1f);
        float dir = boss.DirectionToPlayer();
        float x = boss.Rb.position.x + dir * 1.8f;
        for (int i = 0; i < count; i++)
        {
            if (x < boss.MinX - 1f || x > boss.MaxX + 1f) break;
            boss.StartCoroutine(Pillar(new Vector2(x, floorY)));
            x += dir * spacing;
            yield return new WaitForSeconds(step);
        }
        yield return new WaitForSeconds(warn + burn);
        boss.anim.Play("idle");
        yield return new WaitForSeconds(0.3f);
    }

    IEnumerator Pillar(Vector2 at)
    {
        var g = new GameObject("FirePillar");
        g.transform.position = at;
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Effects";
        sr.sortingOrder = 4;
        float t = 0f;
        g.transform.localScale = Vector3.one * 0.4f;
        Sound.PlayAt(geyserWarnSound, at, 0.16f);
        while (t < warn)
        {
            t += Time.deltaTime;
            sr.sprite = warnFrames[(int)(t * 12f) % warnFrames.Length];
            AlignBottom(g.transform, sr, at.y);
            yield return null;
        }
        Sound.PlayAt(geyserSound, at, 0.28f);
        g.transform.localScale = Vector3.one * pillarScale;
        t = 0f;
        var size = new Vector2(1f, 2.6f);
        while (t < burn)
        {
            t += Time.deltaTime;
            sr.sprite = pillarFrames[(int)(t * 14f) % pillarFrames.Length];
            AlignBottom(g.transform, sr, at.y);
            var hit = Physics2D.OverlapBox(at + Vector2.up * size.y * 0.5f, size, 0f, playerMask);
            if (hit != null) Hazard.Apply(hit, at, 1);
            yield return null;
        }
        Destroy(g);
    }

    static void AlignBottom(Transform t, SpriteRenderer sr, float y)
    {
        if (sr.sprite == null) return;
        var p = t.position;
        p.y = y - sr.sprite.bounds.min.y * t.localScale.y;
        t.position = p;
    }
}
