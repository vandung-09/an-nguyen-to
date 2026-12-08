using System.Collections;
using UnityEngine;

public class BossGroundWaves : BossAttack
{
    public AudioClip bossLandSound;

    public float telegraph = 0.6f;
    public Projectile wavePrefab;
    public int waves = 2;
    public float gap = 0.7f;
    public float speed = 7f;
    public float floorY;
    public float startOffset = 2.5f;

    public override IEnumerator Run(BossController boss)
    {
        yield return boss.Telegraph(telegraph);
        for (int i = 0; i < waves; i++)
        {
            float dir = boss.DirectionToPlayer();
            boss.anim.Play("tell", true);
            CameraFollow.Shake(0.1f, 0.2f);
            Sound.Play(bossLandSound, 1f);
            var shot = boss.Fire(wavePrefab, new Vector2(boss.Rb.position.x + dir * startOffset, floorY + 0.3f), Vector2.right * dir * speed);
            var sr = shot.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.75f, 0.5f, 1f);
            yield return new WaitForSeconds(gap);
        }
        boss.anim.Play("idle");
    }
}
