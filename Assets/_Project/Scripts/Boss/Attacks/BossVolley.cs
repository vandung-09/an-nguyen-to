using System.Collections;
using UnityEngine;

public class BossVolley : BossAttack
{
    public AudioClip bossShotSound;

    public Projectile prefab;
    public Vector2 muzzleOffset = new Vector2(1.2f, 1.2f);
    public float telegraph = 0.5f;
    public int count = 3;
    public int waves = 2;
    public float spread = 14f;
    public float speed = 8f;
    [Tooltip("Góc nâng nòng (độ) để đạn bay theo vòng cung khi đạn có trọng lực")]
    public float lift;
    public float waveGap = 0.5f;

    public override IEnumerator Run(BossController boss)
    {
        yield return boss.Telegraph(telegraph);
        for (int w = 0; w < waves; w++)
        {
            boss.FacePlayer();
            boss.anim.Play("tell", true);
            Vector2 from = boss.Rb.position + new Vector2(muzzleOffset.x * boss.Facing, muzzleOffset.y);
            Vector2 aim = ((Vector2)boss.Player.position + Vector2.up * 0.5f - from).normalized;
            aim = Quaternion.Euler(0f, 0f, lift * boss.Facing) * aim;
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * 0.5f) * spread;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
                boss.Fire(prefab, from, dir * speed);
            }
            Sound.Play(bossShotSound, 0.5f);
            yield return new WaitForSeconds(waveGap);
        }
    }
}
