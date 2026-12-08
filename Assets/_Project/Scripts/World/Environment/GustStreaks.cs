using System.Collections.Generic;
using UnityEngine;

public class GustStreaks : MonoBehaviour
{
    public Sprite[] frames;
    public Vector2 size = new Vector2(8f, 3f);
    public float direction = 1f;
    public float speed = 9f;
    public float rate = 7f;
    public float scale = 0.5f;
    public Color color = new Color(1f, 1f, 1f, 0.75f);
    public string sortingLayer = "Effects";
    public int sortingOrder = 4;

    class Streak { public Transform t; public SpriteRenderer sr; public float age; public float life; }
    readonly List<Streak> live = new List<Streak>();
    readonly Stack<Streak> pool = new Stack<Streak>();
    float acc;

    void OnDisable()
    {
        foreach (var s in live) { s.t.gameObject.SetActive(false); pool.Push(s); }
        live.Clear();
    }

    void OnDestroy()
    {
        foreach (var s in live) if (s.t != null) Destroy(s.t.gameObject);
        foreach (var s in pool) if (s.t != null) Destroy(s.t.gameObject);
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        acc += rate * Time.deltaTime;
        while (acc >= 1f) { acc -= 1f; Spawn(); }
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var s = live[i];
            s.age += Time.deltaTime;
            if (s.age >= s.life) { s.t.gameObject.SetActive(false); pool.Push(s); live.RemoveAt(i); continue; }
            s.t.position += Vector3.right * direction * speed * Time.deltaTime;
            float k = s.age / s.life;
            s.sr.sprite = frames[Mathf.Min(frames.Length - 1, (int)(k * frames.Length))];
            var c = color;
            c.a *= Mathf.Clamp01(Mathf.Min(k * 5f, (1f - k) * 4f));
            s.sr.color = c;
        }
    }

    void Spawn()
    {
        var s = pool.Count > 0 ? pool.Pop() : Make();
        s.t.gameObject.SetActive(true);
        float x = transform.position.x - direction * size.x * 0.5f + Random.Range(0f, size.x * 0.35f) * direction;
        float y = transform.position.y + Random.Range(-size.y * 0.5f, size.y * 0.5f);
        s.t.position = new Vector3(x, y, 0f);
        s.t.localScale = new Vector3(direction * scale, scale, 1f);
        s.age = 0f;
        s.life = Mathf.Max(0.2f, (size.x * 0.75f) / speed);
        live.Add(s);
    }

    Streak Make()
    {
        var g = new GameObject("GustStreak");
        g.transform.SetParent(transform, true);
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;
        return new Streak { t = g.transform, sr = sr };
    }
}
