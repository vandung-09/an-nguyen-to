using System.Collections;
using UnityEngine;

public class BossRain : BossAttack
{
    public Projectile prefab;
    public float telegraph = 0.6f;
    public int count = 8;
    public float interval = 0.25f;
    public float height = 7f;
    public float fallSpeed = 6f;

    public override IEnumerator Run(BossController boss)
    {
        yield return boss.Telegraph(telegraph);
        for (int i = 0; i < count; i++)
        {
            float x = i % 2 == 0 ? boss.Player.position.x : UnityEngine.Random.Range(boss.MinX, boss.MaxX);
            boss.Fire(prefab, new Vector2(x, boss.Home.y + height), Vector2.down * fallSpeed);
            yield return new WaitForSeconds(interval);
        }
    }
}
