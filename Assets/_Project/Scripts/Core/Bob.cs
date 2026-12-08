using UnityEngine;

public class Bob : MonoBehaviour
{
    public float amplitude = 0.15f;
    public float speed = 2.5f;

    Vector3 start;
    float phase;

    void Start()
    {
        start = transform.localPosition;
        phase = Random.value * 6f;
    }

    void Update()
    {
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * speed + phase) * amplitude;
    }
}
