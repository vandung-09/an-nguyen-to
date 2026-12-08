using System.Collections;
using UnityEngine;

public class BossLeapSlam : BossAttack
{
    public AudioClip bossLandSound;

    public float telegraph = 0.5f;
    public float height = 4f;
    public float airTime = 0.9f;
    [Tooltip("Số cú nhảy liên tiếp trong một lượt (Thủ Hộ Nước giai đoạn 3: 2)")]
    public int repeats = 1;
    public float gapBetween = 0.35f;
    public Projectile shockPrefab;
    public float shockSpeed = 8f;
    [Tooltip("Sau cú nhảy cuối, boss đứng thở (nằm nghỉ) bấy nhiêu giây: khoảng hở để người chơi đánh")]
    public float recover = 1f;

    public override IEnumerator Run(BossController boss)
    {
        for (int i = 0; i < Mathf.Max(1, repeats); i++)
        {
            yield return boss.Telegraph(i == 0 ? telegraph : telegraph * 0.7f);
            yield return Leap(boss);
            if (i < repeats - 1) yield return new WaitForSeconds(gapBetween);
        }
        boss.anim.Play("idle");
        yield return new WaitForSeconds(recover);
    }

    IEnumerator Leap(BossController boss)
    {
        Vector2 start = boss.Rb.position;
        float targetX = Mathf.Clamp(boss.Player.position.x, boss.MinX, boss.MaxX);
        boss.Face(targetX - start.x);
        boss.anim.Play("jump", true);

        float t = 0f;
        while (t < airTime)
        {
            t += Time.fixedDeltaTime;
            float k = Mathf.Clamp01(t / airTime);
            float x = Mathf.Lerp(start.x, targetX, k);
            float y = start.y + 4f * height * k * (1f - k);
            boss.Rb.MovePosition(new Vector2(x, y));
            yield return new WaitForFixedUpdate();
        }

        boss.Rb.MovePosition(new Vector2(targetX, start.y));
        CameraFollow.Shake(0.15f, 0.25f);
        Sound.Play(bossLandSound, 1f);
        if (shockPrefab == null) yield break;
        Vector2 ground = new Vector2(targetX, start.y + 0.3f);
        boss.Fire(shockPrefab, ground + Vector2.left * 0.8f, Vector2.left * shockSpeed);
        boss.Fire(shockPrefab, ground + Vector2.right * 0.8f, Vector2.right * shockSpeed);
    }
}
