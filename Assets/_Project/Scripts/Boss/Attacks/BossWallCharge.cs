using System.Collections;
using UnityEngine;

public class BossWallCharge : BossAttack
{
    public AudioClip bossRoarSound;
    public AudioClip bossLandSound;
    public AudioClip wallBreakSound;

    public float telegraph = 0.7f;
    public float speed = 12f;
    public float stun = 1.1f;
    public int repeats = 1;
    public float gapBetween = 0.35f;
    public int hitDamage = 2;
    public Vector2 hitSize = new Vector2(2.6f, 1.5f);
    public GameObject trailPrefab;
    public float trailEvery = 1.4f;

    public override IEnumerator Run(BossController boss)
    {
        for (int n = 0; n < Mathf.Max(1, repeats); n++)
        {
            yield return boss.Telegraph(n == 0 ? telegraph : telegraph * 0.75f);
            float dir = boss.DirectionToPlayer();
            boss.Face(dir);
            boss.anim.Play("run", true);
            Sound.Play(bossRoarSound, 0.48f);
            bool hit = false;
            float sinceTrail = 0f;
            while (true)
            {
                float next = boss.Rb.position.x + dir * speed * Time.fixedDeltaTime;
                if (next < boss.MinX || next > boss.MaxX) break;
                boss.Rb.MovePosition(new Vector2(next, boss.Rb.position.y));
                sinceTrail += speed * Time.fixedDeltaTime;
                if (trailPrefab != null && sinceTrail >= trailEvery)
                {
                    sinceTrail = 0f;
                    Instantiate(trailPrefab, new Vector3(boss.Rb.position.x - dir * 1.2f, boss.Rb.position.y, 0f), Quaternion.identity);
                }
                if (!hit)
                {
                    var c = boss.Rb.position + new Vector2(dir * 0.4f, hitSize.y * 0.5f + 0.1f);
                    var p = Physics2D.OverlapBox(c, hitSize, 0f, boss.playerMask);
                    var target = p != null ? p.GetComponentInParent<IDamageable>() : null;
                    if (target != null)
                    {
                        hit = true;
                        target.TakeHit(new HitInfo { damage = hitDamage, origin = boss.Rb.position, source = HitSource.Enemy });
                    }
                }
                yield return new WaitForFixedUpdate();
            }
            CameraFollow.Shake(0.22f, 0.35f);
            Sound.Play(bossLandSound, 1f);
            Sound.Play(wallBreakSound, 0.42f);
            boss.anim.Play("idle");
            var visual = boss.anim.transform;
            var home = visual.localPosition;
            float t = 0f;
            float stunNow = n + 1 < repeats ? stun * 0.45f : stun;
            while (t < stunNow)
            {
                t += Time.deltaTime;
                visual.localPosition = home + new Vector3(Mathf.Sin(t * 40f) * 0.05f, 0f, 0f);
                yield return null;
            }
            visual.localPosition = home;
            if (n + 1 < repeats) yield return new WaitForSeconds(gapBetween);
        }
    }
}
