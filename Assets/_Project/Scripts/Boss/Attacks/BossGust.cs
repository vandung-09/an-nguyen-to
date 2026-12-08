using System.Collections;
using UnityEngine;

public class BossGust : BossAttack
{
    public AudioClip geyserSound;
    public AudioClip bossShotSound;

    public float telegraph = 0.7f;
    public float duration = 2.6f;
    public float push = 4f;
    public Projectile blade;
    public int blades = 3;
    public float bladeGap = 0.75f;
    public float bladeSpeed = 6.5f;
    public float floorY;
    public Sprite[] streakFrames;
    [Tooltip("Boss đứng yên (Cây Nguồn): không bay sang mép sân, thổi người chơi ra xa khỏi boss")]
    public bool stationary;

    public override IEnumerator Run(BossController boss)
    {
        float mid = (boss.MinX + boss.MaxX) * 0.5f;
        float side = boss.Player.position.x < mid ? 1f : -1f;
        if (stationary) side = boss.Player.position.x < boss.Rb.position.x ? 1f : -1f;
        else
        {
            var spot = new Vector2(side > 0f ? boss.MaxX - 1f : boss.MinX + 1f, boss.Home.y + 1f);
            boss.anim.Play("run", true);
            yield return boss.MoveTo(spot, 7f);
        }
        yield return boss.Telegraph(telegraph);

        float dir = -side;
        boss.Face(dir);
        boss.anim.Play("tell", true);
        CameraFollow.Shake(0.08f, duration);
        Sound.Play(geyserSound, 0.55f);

        var fx = new GameObject("BossGustFx");
        fx.transform.position = new Vector3(mid, floorY + 3f, 0f);
        var gs = fx.AddComponent<GustStreaks>();
        gs.frames = streakFrames;
        gs.size = new Vector2(boss.MaxX - boss.MinX + 3f, 6f);
        gs.direction = dir;
        gs.speed = 14f;
        gs.rate = 22f;
        gs.scale = 0.6f;

        float t = 0f, nextBlade = 0.35f;
        int fired = 0;
        var pc = boss.Player != null ? boss.Player.GetComponent<PlayerController>() : null;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (pc != null) pc.AddWind(dir * push);
            if (blade != null && fired < blades && t >= nextBlade)
            {
                float startX = dir > 0f ? boss.MaxX + 1f : boss.MinX - 1f;
                boss.Fire(blade, new Vector2(startX, floorY + 0.45f), Vector2.right * -dir * bladeSpeed);
                Sound.Play(bossShotSound, 0.5f);
                fired++;
                nextBlade += bladeGap;
            }
            yield return null;
        }
        Destroy(fx);
        if (stationary) { boss.anim.Play("idle"); yield break; }
        boss.anim.Play("run", true);
        yield return boss.MoveTo(boss.Home, 6f);
    }
}
