using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class StoryPlayer : MonoBehaviour
{
    public AudioClip uiMoveSound;

    [System.Serializable]
    public class Page
    {
        public Sprite image;
        public Color tint = Color.white;
        [TextArea] public string[] lines;
    }

    public Page[] pages;
    public TMP_FontAsset font;
    public string title;
    public bool playOnStart = true;
    public float startDelay = 0.6f;
    [Tooltip("Chỉ chiếu một lần (lưu cờ theo id này)")]
    public string onceId;
    public string nextScene;
    public bool lockPlayer = true;
    public float charsPerSecond = 36f;
    public UnityEvent onFinished;

    public bool Playing { get; private set; }
    public bool Finished { get; private set; }

    CanvasGroup group;
    Image image;
    Image imageBack;
    TMP_Text text;
    TMP_Text hint;
    TMP_Text titleText;

    void Start()
    {
        if (!string.IsNullOrEmpty(onceId) && GameManager.Instance != null && GameManager.Instance.IsCollected(onceId))
        {
            Finished = true;
            return;
        }
        if (playOnStart) StartCoroutine(PlayAfter(startDelay));
    }

    IEnumerator PlayAfter(float t)
    {
        yield return new WaitForSeconds(t);
        Play();
    }

    public void Play()
    {
        if (Playing) return;
        StartCoroutine(Run());
    }

    void Build()
    {
        var cg = new GameObject("StoryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        cg.transform.SetParent(transform, false);
        var canvas = cg.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var scaler = cg.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = cg.GetComponent<CanvasGroup>();
        group.alpha = 0f;

        RectTransform Rect(string name, Transform parent)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            return (RectTransform)g.transform;
        }
        var bg = Rect("Dim", cg.transform);
        bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero;
        bg.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.05f, 0.96f);

        var frame = Rect("Picture", cg.transform);
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.62f);
        frame.sizeDelta = new Vector2(560f, 560f);
        imageBack = Rect("Back", frame).gameObject.AddComponent<Image>();
        Stretch(imageBack.rectTransform);
        imageBack.preserveAspect = true;
        image = Rect("Front", frame).gameObject.AddComponent<Image>();
        Stretch(image.rectTransform);
        image.preserveAspect = true;

        TMP_Text Label(string name, Vector2 anchor, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
        {
            var r = Rect(name, cg.transform);
            r.anchorMin = r.anchorMax = anchor;
            r.sizeDelta = size;
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }
        titleText = Label("Title", new Vector2(0.5f, 0.93f), new Vector2(1400f, 60f), 30f, new Color(1f, 0.82f, 0.45f), TextAlignmentOptions.Center);
        titleText.text = title;
        text = Label("Text", new Vector2(0.5f, 0.2f), new Vector2(1500f, 220f), 40f, new Color(0.96f, 0.93f, 0.88f), TextAlignmentOptions.Top);
        hint = Label("Hint", new Vector2(0.5f, 0.05f), new Vector2(1600f, 50f), 24f, new Color(1f, 1f, 1f, 0.5f), TextAlignmentOptions.Center);
        hint.text = "Bấm phím bất kỳ để tiếp tục   ·   Esc: bỏ qua";
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    bool skipAll;

    bool Advance()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { skipAll = true; return true; }
        return Input.anyKeyDown;
    }

    IEnumerator Run()
    {
        Playing = true;
        Build();
        var pc = PlayerController.Instance;
        if (lockPlayer && pc != null) pc.Locked = true;
        yield return FadeGroup(0f, 1f, 0.6f);
        Sprite last = null;
        for (int p = 0; p < pages.Length && !skipAll; p++)
        {
            var page = pages[p];
            if (page.image != last)
            {
                imageBack.sprite = last;
                imageBack.enabled = last != null;
                imageBack.color = Color.white;
                image.sprite = page.image;
                image.enabled = page.image != null;
                float t = 0f;
                while (t < 0.7f)
                {
                    t += Time.unscaledDeltaTime;
                    float k = t / 0.7f;
                    image.color = new Color(page.tint.r, page.tint.g, page.tint.b, k);
                    imageBack.color = new Color(1f, 1f, 1f, 1f - k);
                    yield return null;
                }
                imageBack.enabled = false;
                last = page.image;
            }
            image.color = page.tint;
            foreach (var line in page.lines)
            {
                if (skipAll) break;
                text.text = line;
                text.maxVisibleCharacters = 0;
                text.ForceMeshUpdate();
                int total = text.textInfo.characterCount;
                float shown = 0f;
                yield return null;
                while (shown < total)
                {
                    shown += charsPerSecond * Time.unscaledDeltaTime;
                    text.maxVisibleCharacters = Mathf.Min(total, (int)shown);
                    Zoom();
                    if (Advance()) { shown = total; text.maxVisibleCharacters = total; }
                    if (skipAll) break;
                    yield return null;
                }
                yield return null;
                float wait = 0f;
                while (!skipAll)
                {
                    wait += Time.unscaledDeltaTime;
                    hint.alpha = 0.35f + 0.25f * Mathf.Sin(wait * 4f);
                    Zoom();
                    if (Advance()) break;
                    yield return null;
                }
                Sound.Play(uiMoveSound, 0.1f);
                yield return null;
            }
        }
        yield return FadeGroup(1f, 0f, 0.6f);
        if (!string.IsNullOrEmpty(onceId) && GameManager.Instance != null) GameManager.Instance.Collect(onceId);
        if (lockPlayer && pc != null) pc.Locked = false;
        Playing = false;
        Finished = true;
        onFinished?.Invoke();
        if (!string.IsNullOrEmpty(nextScene) && GameManager.Instance != null) GameManager.Instance.Go(nextScene, false);
    }

    void Zoom()
    {
        float s = 1f + Mathf.PingPong(Time.unscaledTime * 0.01f, 0.06f);
        image.rectTransform.localScale = Vector3.one * s;
    }

    IEnumerator FadeGroup(float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        group.alpha = to;
    }
}
