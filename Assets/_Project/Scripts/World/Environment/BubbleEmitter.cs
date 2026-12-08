using System.Collections.Generic;
using UnityEngine;

public class BubbleEmitter : MonoBehaviour
{
    public Sprite[] frames;
    public Color color = new Color(0.8f, 0.95f, 1f, 0.9f);
    public float rate = 2f;
    public float width = 1f;
    public float riseSpeed = 1.4f;
    public float lifetime = 1.6f;
    public float surfaceY = float.PositiveInfinity;
    public float scale = 1f;
    public string sortingLayer = "Effects";
    public int sortingOrder = 4;

    class Bubble
    {
        public SpriteRenderer sr;
        public float age, life, speed, phase, sway;
        public bool popping;
        public float popTime;
    }

    readonly List<Bubble> live = new List<Bubble>();
    readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
    float timer;

    void Update()
    {
        if (rate > 0f)
        {
            timer += Time.deltaTime * rate;
            while (timer >= 1f)
            {
                timer -= 1f;
                Spawn(transform.position + Vector3.right * Random.Range(-width * 0.5f, width * 0.5f), 1f);
            }
        }

        float dt = Time.deltaTime;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var b = live[i];
            var t = b.sr.transform;
            if (b.popping)
            {
                b.popTime += dt;
                if (b.popTime > 0.12f) { Recycle(b); live.RemoveAt(i); }
                continue;
            }
            b.age += dt;
            var p = t.position;
            p.y += b.speed * dt;
            p.x += Mathf.Sin(b.age * 6f + b.phase) * b.sway * dt;
            t.position = p;
            float k = b.age / b.life;
            b.sr.sprite = frames[Mathf.Min(2, (int)(k * 3f))];
            if (k >= 1f || p.y >= surfaceY)
            {
                if (p.y >= surfaceY) t.position = new Vector3(p.x, surfaceY, p.z);
                b.popping = true;
                b.sr.sprite = frames[3];
            }
        }
    }

    public void Burst(Vector3 pos, int count, float spread = 0.3f, float surface = float.PositiveInfinity)
    {
        if (!float.IsPositiveInfinity(surface)) surfaceY = surface;
        for (int i = 0; i < count; i++)
            Spawn(pos + (Vector3)(Random.insideUnitCircle * spread), Random.Range(0.6f, 1f));
    }

    void Spawn(Vector3 pos, float lifeScale)
    {
        if (frames == null || frames.Length < 4 || pos.y >= surfaceY) return;
        var sr = pool.Count > 0 ? pool.Pop() : Create();
        sr.gameObject.SetActive(true);
        sr.transform.position = pos;
        sr.transform.localScale = Vector3.one * scale * Random.Range(0.7f, 1.15f);
        sr.sprite = frames[0];
        sr.color = color;
        live.Add(new Bubble
        {
            sr = sr,
            life = lifetime * lifeScale * Random.Range(0.75f, 1.25f),
            speed = riseSpeed * Random.Range(0.8f, 1.25f),
            phase = Random.value * 6.28f,
            sway = Random.Range(0.3f, 0.7f),
        });
    }

    SpriteRenderer Create()
    {
        var g = new GameObject("Bubble");
        g.transform.SetParent(transform, true);
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    void Recycle(Bubble b)
    {
        b.sr.gameObject.SetActive(false);
        pool.Push(b.sr);
    }
}
