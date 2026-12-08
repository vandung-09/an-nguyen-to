using System.Collections;
using UnityEngine;

public class BomberEnemy : EnemyBase
{
    public AudioClip goblinTellSound;

    public EnemyBomb bombPrefab;
    public float throwRange = 9f;
    public float tooClose = 2.2f;
    public float telegraph = 0.8f;
    public float cooldown = 2.4f;
    public float sightUpDown = 6f;
    public Vector2 hand = new Vector2(0.35f, 0.9f);
    public Color tellColor = new Color(1f, 0.7f, 0.35f);

    bool busy;
    float nextThrow;

    protected override float SightHeight => sightUpDown;

    protected override void Tick(Vector2 toPlayer, bool sees)
    {
        if (busy) { StopX(); return; }
        if (sees && Mathf.Abs(toPlayer.x) <= throwRange)
        {
            if (Mathf.Abs(toPlayer.x) < tooClose && Mathf.Abs(toPlayer.y) < 1.5f)
            {
                dir = toPlayer.x > 0f ? -1 : 1;
                Walk(patrolSpeed * 1.5f, false);
            }
            else Move(0f);
            Face(toPlayer.x);
            if (Time.time >= nextThrow) StartCoroutine(Throw());
            return;
        }
        base.Tick(toPlayer, false);
    }

    IEnumerator Throw()
    {
        busy = true;
        StopX();
        anim.Play("tell", true);
        Sound.PlayAt(goblinTellSound, transform.position, 0.4f);
        float t = 0f;
        while (t < telegraph)
        {
            t += Time.deltaTime;
            sr.color = (int)(t * 12f) % 2 == 0 ? baseColor : tellColor;
            if (player != null) Face(player.position.x - transform.position.x);
            yield return null;
        }
        sr.color = baseColor;
        anim.Play("attack", true);
        if (player != null && bombPrefab != null)
        {
            var from = rb.position + new Vector2(hand.x * facing, hand.y);
            var target = (Vector2)player.position + Vector2.up * 0.2f;
            float flight = Mathf.Clamp(Vector2.Distance(from, target) / 7f, 0.6f, 1.1f);
            var bomb = Instantiate(bombPrefab, from, Quaternion.identity);
            bomb.LaunchTo(target, flight);
        }
        yield return new WaitForSeconds(0.4f);
        anim.Play("idle");
        nextThrow = Time.time + cooldown;
        busy = false;
    }

    protected override void OnHurt()
    {
        if (!busy) return;
        StopAllCoroutines();
        sr.color = baseColor;
        busy = false;
        nextThrow = Time.time + 1f;
    }
}
