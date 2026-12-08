using System.Collections;
using UnityEngine;

public class MeleeEnemy : EnemyBase
{
    public AudioClip goblinTellSound;

    public float attackRange = 1.4f;
    public float telegraph = 0.6f;
    public float recover = 1.5f;
    public int strikeDamage = 1;
    public Vector2 strikeSize = new Vector2(1.3f, 0.9f);
    public float strikeOffset = 0.75f;
    public Color tellColor = new Color(1f, 0.85f, 0.4f);

    bool attacking;
    float nextAttack;

    protected override void Tick(Vector2 toPlayer, bool sees)
    {
        if (attacking)
        {
            StopX();
            return;
        }

        bool inReach = sees && Mathf.Abs(toPlayer.x) <= attackRange && Mathf.Abs(toPlayer.y) < 1.2f;
        if (inReach && Time.time >= nextAttack)
        {
            StartCoroutine(Attack(toPlayer.x));
            return;
        }
        if (inReach)
        {
            Move(0f);
            Face(toPlayer.x);
            return;
        }
        base.Tick(toPlayer, sees);
    }

    IEnumerator Attack(float dx)
    {
        attacking = true;
        Face(dx);
        StopX();
        anim.Play("tell", true);
        Sound.PlayAt(goblinTellSound, transform.position, 0.4f);
        float t = 0f;
        while (t < telegraph)
        {
            t += Time.deltaTime;
            sr.color = (int)(t * 14f) % 2 == 0 ? baseColor : tellColor;
            yield return null;
        }
        sr.color = baseColor;
        anim.Play("attack", true);
        Strike();
        yield return new WaitForSeconds(0.25f);
        anim.Play("idle");
        yield return new WaitForSeconds(recover);
        attacking = false;
        nextAttack = Time.time + 0.3f;
    }

    void Strike()
    {
        var center = rb.position + new Vector2(facing * strikeOffset, 0.45f);
        var hit = Physics2D.OverlapBox(center, strikeSize, 0f, playerMask);
        if (hit == null) return;
        var target = hit.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeHit(new HitInfo { damage = strikeDamage, origin = transform.position, source = HitSource.Enemy });
    }

    protected override void OnHurt()
    {
        if (!attacking) return;
        StopAllCoroutines();
        sr.color = baseColor;
        attacking = false;
        nextAttack = Time.time + 0.8f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position + new Vector3(facing * strikeOffset, 0.45f), strikeSize);
    }
}
