using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossSummon : BossAttack
{
    public EnemyBase prefab;
    public Transform[] spawnPoints;
    public int maxAlive = 3;
    public float telegraph = 0.8f;

    readonly List<EnemyBase> alive = new List<EnemyBase>();

    public override IEnumerator Run(BossController boss)
    {
        alive.RemoveAll(e => e == null);
        yield return boss.Telegraph(telegraph);
        foreach (var point in spawnPoints)
        {
            if (alive.Count >= maxAlive) break;
            alive.Add(Instantiate(prefab, point.position, Quaternion.identity));
            yield return new WaitForSeconds(0.3f);
        }
    }

    void OnDestroy()
    {
        foreach (var e in alive)
        {
            if (e != null) Destroy(e.gameObject);
        }
    }
}
