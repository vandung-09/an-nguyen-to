using UnityEngine;

public class LavaBall : MonoBehaviour
{
    public AudioClip geyserSound;

    public Transform ball;
    public SpriteRenderer ballSr;
    public SpriteRenderer warnSr;
    public Sprite[] warnFrames;
    public float height = 5f;
    public float interval = 3.2f;
    public float warn = 0.7f;
    public float offset;
    public LavaTide lava;

    float g;
    float up;

    void Start()
    {
        g = 30f;
        up = Mathf.Sqrt(2f * g * height);
    }

    float SurfaceY => lava != null ? lava.Level : transform.position.y;

    void Update()
    {
        float flight = 2f * up / g;
        float t = Mathf.Repeat(Time.time + offset, interval);
        float y0 = SurfaceY;
        if (t < warn)
        {
            ball.gameObject.SetActive(false);
            warnSr.enabled = true;
            warnSr.transform.position = new Vector3(transform.position.x, y0 + 0.3f, 0f);
            warnSr.sprite = warnFrames[(int)(t * 10f) % warnFrames.Length];
            if (t + Time.deltaTime >= warn) Sound.PlayAt(geyserSound, transform.position, 0.25f);
            return;
        }
        warnSr.enabled = false;
        float ft = t - warn;
        if (ft > flight) { ball.gameObject.SetActive(false); return; }
        ball.gameObject.SetActive(true);
        float vy = up - g * ft;
        ball.position = new Vector3(transform.position.x, y0 + up * ft - 0.5f * g * ft * ft, 0f);
        ball.rotation = Quaternion.Euler(0f, 0f, vy >= 0f ? 90f : -90f);
    }
}
