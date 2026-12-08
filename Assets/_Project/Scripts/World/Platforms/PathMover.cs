using UnityEngine;

public class PathMover : MonoBehaviour
{
    public Vector2 a;
    public Vector2 b;
    public float speed = 2.5f;
    [Range(0f, 1f)] public float phase;
    public Transform spinTarget;
    public float spin;

    float dist;

    void Start()
    {
        dist = Mathf.Max(0.01f, Vector2.Distance(a, b));
    }

    void Update()
    {
        float t = Mathf.PingPong(Time.time * speed + phase * 2f * dist, dist) / dist;
        transform.position = Vector2.Lerp(a, b, t);
        if (spinTarget != null) spinTarget.Rotate(0f, 0f, spin * Time.deltaTime);
    }
}
