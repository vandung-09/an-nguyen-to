using UnityEngine;

public class FlyingEnemy : EnemyBase
{
    public float bobAmplitude = 0.4f;
    public float bobSpeed = 2f;

    float baseY;

    protected override void Awake()
    {
        base.Awake();
        rb.gravityScale = 0f;
        baseY = transform.position.y;
    }

    protected override void Tick(Vector2 toPlayer, bool sees)
    {
        Vector2 target;
        if (sees)
        {
            target = (Vector2)player.position + Vector2.up * 0.6f;
        }
        else
        {
            float x = origin.x + Mathf.Sin(Time.time * 0.8f) * patrolRange;
            target = new Vector2(x, baseY + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude);
        }

        var delta = target - rb.position;
        float speed = sees ? chaseSpeed : patrolSpeed;
        rb.linearVelocity = delta.magnitude > 0.1f ? delta.normalized * speed : Vector2.zero;
        Face(delta.x);
        anim.Play("walk");
    }
}
