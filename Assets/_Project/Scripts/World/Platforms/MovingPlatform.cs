using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class MovingPlatform : MonoBehaviour
{
    public Vector2 axis = Vector2.right;
    public float amplitude = 4f;
    public float speed = 2f;

    Rigidbody2D rb;
    Collider2D col;
    Rigidbody2D rider;
    Vector2 start;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        start = rb.position;
        axis = axis.normalized;
    }

    void FixedUpdate()
    {
        float offset = Mathf.PingPong(Time.time * speed, amplitude * 2f) - amplitude;
        Vector2 target = start + axis * offset;
        Vector2 delta = target - rb.position;
        rb.MovePosition(target);
        if (rider != null) rider.position += delta;
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;
        bool above = collision.transform.position.y >= col.bounds.max.y - 0.1f;
        rider = above ? collision.rigidbody : null;
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody == rider) rider = null;
    }
}
