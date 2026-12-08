using UnityEngine;

public class PhasePlatform : MonoBehaviour
{
    public AudioClip crumbleSound;

    public float period = 4f;
    public float solidTime = 2.4f;
    public float offset;
    public float warn = 0.7f;
    public Collider2D col;
    public SpriteRenderer[] renderers;

    public bool Solid { get; private set; } = true;

    void Update()
    {
        float t = Mathf.Repeat(Time.time + offset, period);
        bool solid = t < solidTime;
        if (solid != Solid)
        {
            Solid = solid;
            col.enabled = solid;
            if (!solid) Sound.PlayAt(crumbleSound, transform.position, 0.18f);
        }
        float a;
        if (solid) a = t > solidTime - warn ? ((int)(t * 14f) % 2 == 0 ? 1f : 0.35f) : 1f;
        else
        {
            float untilBack = period - t;
            a = untilBack < 0.45f ? Mathf.Lerp(0.85f, 0.18f, untilBack / 0.45f) : 0.18f;
        }
        foreach (var r in renderers)
        {
            var c = r.color;
            c.a = a;
            r.color = c;
        }
    }
}
