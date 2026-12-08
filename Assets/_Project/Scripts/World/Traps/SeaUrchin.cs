using UnityEngine;

public class SeaUrchin : MonoBehaviour
{
    public Vector2 travel = new Vector2(0f, 3f);
    public float period = 3.2f;
    public float phase;

    Vector3 start;

    void Start() { start = transform.position; }

    void Update()
    {
        float k = 0.5f - 0.5f * Mathf.Cos((Time.time / period + phase) * Mathf.PI * 2f);
        transform.position = start + (Vector3)(travel * k);
    }

    void OnDrawGizmosSelected()
    {
        var a = Application.isPlaying ? start : transform.position;
        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(a, a + (Vector3)travel);
    }
}
