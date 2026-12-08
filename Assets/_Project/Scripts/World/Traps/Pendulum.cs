using UnityEngine;

public class Pendulum : MonoBehaviour
{
    public AudioClip maceSound;

    public float angle = 60f;
    public float period = 2.4f;
    public float phase;

    float last;

    void Update()
    {
        float swing = Mathf.Sin((Time.time + phase) * Mathf.PI * 2f / period) * angle;
        transform.localRotation = Quaternion.Euler(0f, 0f, swing);
        if (Mathf.Sign(swing) != Mathf.Sign(last) && last != 0f) Sound.PlayAt(maceSound, transform.position + Vector3.down * 2.4f, 0.28f);
        last = swing;
    }
}
