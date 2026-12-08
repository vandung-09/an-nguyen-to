using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class LeverTarget : MonoBehaviour
{
    public Vector2 offset = new Vector2(0f, -3f);
    public float speed = 4f;

    Rigidbody2D rb;
    Vector2 closed;
    Vector2 open;
    bool state;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        closed = rb.position;
        open = closed + offset;
    }

    public void Set(bool on)
    {
        state = on;
    }

    public void Snap(bool on)
    {
        if (rb == null) Awake();
        state = on;
        rb.position = on ? open : closed;
        transform.position = rb.position;
    }

    void FixedUpdate()
    {
        rb.MovePosition(Vector2.MoveTowards(rb.position, state ? open : closed, speed * Time.fixedDeltaTime));
    }
}
