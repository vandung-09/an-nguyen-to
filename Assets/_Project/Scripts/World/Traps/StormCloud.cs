using UnityEngine;

public class StormCloud : MonoBehaviour
{
    public AudioClip bossTellSound;
    public AudioClip cannonSound;

    public SpriteRenderer cloud;
    public SpriteRenderer warnBeam;
    public SpriteRenderer bolt;
    public Collider2D zone;
    public Sprite[] boltFrames;
    public float x0, x1;
    public float speed = 1.6f;
    public float rest = 2.2f;
    public float warn = 0.9f;
    public float strike = 0.45f;
    public float offset;
    public int damage = 1;

    Color cloudBase;
    float dir = 1f;
    float t;

    public bool Striking { get; private set; }
    public bool Warning { get; private set; }

    void Awake()
    {
        cloudBase = cloud.color;
        t = -offset;
        Set(false, false);
    }

    void Set(bool warning, bool striking)
    {
        Warning = warning;
        Striking = striking;
        warnBeam.enabled = warning;
        bolt.enabled = striking;
        zone.enabled = striking;
    }

    void Update()
    {
        t += Time.deltaTime;
        float cycle = rest + warn + strike;
        float p = Mathf.Repeat(t, cycle);
        bool warning = p >= rest && p < rest + warn;
        bool striking = p >= rest + warn;
        if (warning && !Warning) Sound.PlayAt(bossTellSound, transform.position, 0.22f);
        if (striking && !Striking)
        {
            Sound.PlayAt(cannonSound, transform.position, 0.4f);
            CameraFollow.ShakeAt(bolt.transform.position, 0.08f, 0.15f);
        }
        if (warning != Warning || striking != Striking) Set(warning, striking);

        if (!warning && !striking && x1 > x0)
        {
            var pos = transform.position;
            pos.x += dir * speed * Time.deltaTime;
            if (pos.x > x1) { pos.x = x1; dir = -1f; }
            if (pos.x < x0) { pos.x = x0; dir = 1f; }
            transform.position = pos;
        }

        Color c = cloudBase;
        if (warning)
        {
            float k = (p - rest) / warn;
            c = Color.Lerp(cloudBase, new Color(0.25f, 0.22f, 0.35f, cloudBase.a), k);
            if ((int)(p * 16f) % 2 == 0 && k > 0.5f) c = Color.Lerp(c, Color.white, 0.5f);
        }
        else if (striking) c = Color.Lerp(cloudBase, Color.white, 0.6f);
        cloud.color = c;
        if (warning)
        {
            var w = warnBeam.color;
            w.a = 0.12f + 0.2f * Mathf.PingPong(p * 6f, 1f);
            warnBeam.color = w;
        }
        if (striking && boltFrames != null && boltFrames.Length > 0)
            bolt.sprite = boltFrames[(int)(p * 20f) % boltFrames.Length];
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!Striking || !other.CompareTag("Player")) return;
        Hazard.Apply(other, new Vector2(transform.position.x, other.transform.position.y + 1f), damage);
    }
}
