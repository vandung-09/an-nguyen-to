using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Banner : MonoBehaviour
{
    public AudioClip noticeSound;

    public TMP_Text label;
    public CanvasGroup group;
    public RectTransform panel;

    readonly Queue<string> queue = new Queue<string>();
    string current;
    Coroutine running;

    void OnEnable()
    {
        GameManager.Notice += Show;
        group.alpha = 0f;
    }

    void OnDisable()
    {
        GameManager.Notice -= Show;
    }

    void Show(string text)
    {
        if (text == current || queue.Contains(text)) return;
        if (queue.Count >= 3) queue.Dequeue();
        queue.Enqueue(text);
        if (running == null) running = StartCoroutine(Run());
    }

    static float HoldFor(string s) => Mathf.Clamp(2.2f + s.Length * 0.075f, 4f, 10f);

    static readonly Color Gold = new Color(1f, 0.84f, 0.35f);

    IEnumerator Run()
    {
        var bg = panel.GetComponent<UnityEngine.UI.Image>();
        Color bgBase = bg != null ? bg.color : Color.white;
        Color textBase = label.color;
        while (queue.Count > 0)
        {
            current = queue.Dequeue();
            label.text = current;
            Sound.Play(noticeSound, 0.25f);
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.35f);
                group.alpha = Mathf.Max(group.alpha, Mathf.Clamp01(k * 2f));
                float pop = 1f + 0.14f * Mathf.Sin(k * Mathf.PI);
                panel.localScale = new Vector3(pop, Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(k * 1.6f)) * pop, 1f);
                if (bg != null) bg.color = Color.Lerp(Color.Lerp(bgBase, Gold, 0.55f), bgBase, k);
                yield return null;
            }
            panel.localScale = Vector3.one;
            group.alpha = 1f;
            float hold = HoldFor(current);
            if (queue.Count > 0) hold = Mathf.Max(3f, hold * 0.75f);
            t = 0f;
            while (t < hold)
            {
                t += Time.unscaledDeltaTime;
                label.color = t < 1.5f ? Color.Lerp(textBase, Gold, 0.5f + 0.5f * Mathf.Sin(t * 9f)) : textBase;
                yield return null;
            }
            label.color = textBase;
            if (bg != null) bg.color = bgBase;
            if (queue.Count > 0) continue;
            t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - t / 0.5f;
                if (queue.Count > 0) break;
                yield return null;
            }
        }
        group.alpha = 0f;
        current = null;
        running = null;
    }
}
