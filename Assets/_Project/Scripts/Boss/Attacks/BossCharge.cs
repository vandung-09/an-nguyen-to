using System.Collections;
using UnityEngine;

public class BossCharge : BossAttack
{
    public AudioClip bossLandSound;

    public float telegraph = 0.6f;
    public float speed = 10f;
    public float maxTime = 1.4f;
    [Tooltip("Sau cú lao, boss khựng lại (tay nặng nằm xuống) bấy nhiêu giây: khoảng hở để đánh, nhất là Đòn nặng (I)")]
    public float recover = 0.6f;

    public override IEnumerator Run(BossController boss)
    {
        yield return boss.Telegraph(telegraph);
        float dir = boss.DirectionToPlayer();
        boss.Face(dir);
        boss.anim.Play("run", true);
        float t = 0f;
        while (t < maxTime)
        {
            float next = boss.Rb.position.x + dir * speed * Time.fixedDeltaTime;
            if (next < boss.MinX || next > boss.MaxX) break;
            boss.Rb.MovePosition(new Vector2(next, boss.Rb.position.y));
            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
        CameraFollow.Shake(0.1f, 0.2f);
        Sound.Play(bossLandSound, 1f);
        boss.anim.Play("idle");
        yield return new WaitForSeconds(recover);
    }
}
