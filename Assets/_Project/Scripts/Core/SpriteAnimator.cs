using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [Serializable]
    public class Clip
    {
        public string name;
        public Sprite[] frames;
        public float fps = 8f;
        public bool loop = true;
    }

    public List<Clip> clips = new List<Clip>();
    public string startClip;
    public bool randomStartFrame;

    SpriteRenderer sr;
    Clip current;
    float timer;
    int index;

    public bool Finished { get; private set; }
    public string Current => current != null ? current.name : null;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (current == null && !string.IsNullOrEmpty(startClip)) Play(startClip);
        if (randomStartFrame && current != null && current.frames.Length > 0)
        {
            index = UnityEngine.Random.Range(0, current.frames.Length);
            sr.sprite = current.frames[index];
        }
    }

    public bool Has(string clipName)
    {
        return clips.Exists(c => c.name == clipName && c.frames != null && c.frames.Length > 0);
    }

    public void Play(string clipName, bool restart = false)
    {
        if (current != null && current.name == clipName && !restart) return;
        var clip = clips.Find(c => c.name == clipName);
        if (clip == null || clip.frames == null || clip.frames.Length == 0) return;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        current = clip;
        index = 0;
        timer = 0f;
        Finished = false;
        sr.sprite = clip.frames[0];
    }

    void Update()
    {
        if (current == null || Finished) return;
        timer += Time.deltaTime;
        float step = 1f / current.fps;
        while (timer >= step)
        {
            timer -= step;
            index++;
            if (index >= current.frames.Length)
            {
                if (current.loop)
                {
                    index = 0;
                }
                else
                {
                    index = current.frames.Length - 1;
                    Finished = true;
                    break;
                }
            }
            sr.sprite = current.frames[index];
        }
    }
}
