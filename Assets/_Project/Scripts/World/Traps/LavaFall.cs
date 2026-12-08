using UnityEngine;

public class LavaFall : MonoBehaviour
{
    public AudioClip geyserSound;
    public AudioClip geyserWarnSound;

    public GameObject column;
    public SpriteRenderer drip;
    public SpriteRenderer floorMark;
    public float topY;
    public float bottomY;
    public float warn = 0.9f;
    public float onTime = 1.6f;
    public float offTime = 2.2f;
    public float offset;

    public bool Pouring { get; private set; }

    void Update()
    {
        float period = warn + onTime + offTime;
        float t = Mathf.Repeat(Time.time + offset, period);
        bool pour = t >= warn && t < warn + onTime;
        if (pour != Pouring)
        {
            Pouring = pour;
            column.SetActive(pour);
            if (pour) Sound.PlayAt(geyserSound, transform.position, 0.33f);
        }
        bool warning = t < warn;
        drip.enabled = warning;
        if (floorMark != null)
        {
            var c = floorMark.color;
            c.a = pour ? 0.95f : warning ? 0.45f + 0.5f * Mathf.PingPong(t * 8f, 1f) : 0.3f;
            floorMark.color = c;
        }
        if (warning)
        {
            float k = (t * 2.2f) % 1f;
            drip.transform.position = new Vector3(transform.position.x, Mathf.Lerp(topY, bottomY, k * k), 0f);
            if (t + Time.deltaTime >= warn * 0.5f && t < warn * 0.5f) Sound.PlayAt(geyserWarnSound, transform.position, 0.2f);
        }
    }
}
