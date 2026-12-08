using System.Collections;
using UnityEngine;

public class BossSwoop : BossAttack
{
    public float telegraph = 0.6f;
    public float diveSpeed = 12f;
    public float sweepSpeed = 8f;
    public float riseSpeed = 6f;
    public float diveDepth = 4f;
    public float sweepLength = 6f;
    public int repeats = 1;
    public float gapBetween = 0.35f;

    public override IEnumerator Run(BossController boss)
    {
        Vector2 home = boss.Home;
        for (int n = 0; n < Mathf.Max(1, repeats); n++)
        {
            float x = Mathf.Clamp(boss.Player.position.x, boss.MinX, boss.MaxX);
            if (boss.anim.Has("run")) boss.anim.Play("run");
            yield return boss.MoveTo(new Vector2(x, home.y), 7f);
            yield return boss.Telegraph(telegraph);

            float low = home.y - diveDepth;
            if (boss.anim.Has("run")) boss.anim.Play("run");
            yield return boss.MoveTo(new Vector2(x, low), diveSpeed);

            float side = x < (boss.MinX + boss.MaxX) * 0.5f ? 1f : -1f;
            boss.Face(side);
            float exitX = Mathf.Clamp(x + side * sweepLength, boss.MinX, boss.MaxX);
            yield return boss.MoveTo(new Vector2(exitX, low), sweepSpeed);
            yield return boss.MoveTo(new Vector2(exitX, home.y), riseSpeed);
            if (n + 1 < repeats) yield return new WaitForSeconds(gapBetween);
        }
        yield return boss.MoveTo(home, riseSpeed);
    }
}
