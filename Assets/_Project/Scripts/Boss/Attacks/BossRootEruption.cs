using System.Collections;
using UnityEngine;

public class BossRootEruption : BossAttack
{
    public AudioClip bossLandSound;
    public AudioClip crumbleShakeSound;
    public AudioClip spikesSound;

    public float telegraph = 0.6f;
    public int count = 3;
    public float spacing = 3f;
    public float warnTime = 0.7f;
    public float upTime = 0.8f;
    public Sprite[] rootFrames;
    public GameObject dustFx;
    public LayerMask playerMask;

    public override IEnumerator Run(BossController boss)
    {
        yield return boss.Telegraph(telegraph);
        boss.anim.Play("tell", true);
        CameraFollow.Shake(0.12f, 0.3f);
        Sound.Play(bossLandSound, 1f);
        float px = boss.Player.position.x;
        float y = boss.Home.y;
        for (int i = 0; i < count; i++)
        {
            float off = i == 0 ? 0f : ((i + 1) / 2) * spacing * (i % 2 == 1 ? 1f : -1f);
            float x = Mathf.Clamp(px + off, boss.MinX, boss.MaxX);
            boss.StartCoroutine(Erupt(new Vector2(x, y)));
        }
        yield return new WaitForSeconds(warnTime + upTime);
        boss.anim.Play("idle");
        yield return new WaitForSeconds(0.4f);
    }

    IEnumerator Erupt(Vector2 at)
    {
        var g = new GameObject("RootEruption");
        g.transform.position = at;
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Props";
        sr.sortingOrder = 4;
        g.transform.localScale = Vector3.one * 0.6f;
        var align = g.AddComponent<AlignBottom>();
        align.baseY = 0f;
        var holder = new GameObject("RootEruptionHolder").transform;
        holder.position = at;
        g.transform.SetParent(holder, true);
        g.transform.localPosition = Vector3.zero;
        if (dustFx != null) Instantiate(dustFx, at, Quaternion.identity);
        Sound.PlayAt(crumbleShakeSound, at, 0.14f);
        float t = 0f;
        while (t < warnTime)
        {
            t += Time.deltaTime;
            sr.sprite = rootFrames[(int)(t * 12f) % 2];
            holder.position = at + Vector2.right * Mathf.Sin(t * 60f) * 0.04f;
            yield return null;
        }
        holder.position = at;
        Sound.PlayAt(spikesSound, at, 0.4f);
        for (int f = 1; f < rootFrames.Length; f++) { sr.sprite = rootFrames[f]; yield return new WaitForSeconds(0.04f); }
        t = 0f;
        var size = new Vector2(1.5f, 1.6f);
        while (t < upTime)
        {
            t += Time.deltaTime;
            var hit = Physics2D.OverlapBox(at + Vector2.up * 0.8f, size, 0f, playerMask);
            if (hit != null) Hazard.Apply(hit, at, 1);
            yield return null;
        }
        for (int f = rootFrames.Length - 2; f >= 0; f--) { sr.sprite = rootFrames[f]; yield return new WaitForSeconds(0.05f); }
        Destroy(holder.gameObject);
    }
}
