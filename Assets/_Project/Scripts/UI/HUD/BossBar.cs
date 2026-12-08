using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossBar : MonoBehaviour
{
    public GameObject root;
    public CanvasGroup group;
    public Image fill;
    public Image trail;
    public TMP_Text title;

    public bool Shown => root != null && root.activeSelf;

    float target = 1f;
    float trailDelay;
    Vector2 home;

    void OnEnable()
    {
        BossController.Engaged += Show;
        BossController.HpChanged += SetRatio;
        BossController.Ended += Hide;
    }

    void OnDisable()
    {
        BossController.Engaged -= Show;
        BossController.HpChanged -= SetRatio;
        BossController.Ended -= Hide;
    }

    void Start()
    {
        PinToTop((RectTransform)transform, Vector2.zero);
        PinToTop((RectTransform)root.transform, new Vector2(0f, -18f));
        root.transform.localScale = Vector3.one * 0.9f;
        home = ((RectTransform)root.transform).anchoredPosition;
        root.SetActive(false);
    }

    static void PinToTop(RectTransform rt, Vector2 position)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = position;
    }

    void Show(BossController boss)
    {
        title.text = boss.displayName;
        fill.fillAmount = trail.fillAmount = target = 1f;
        root.SetActive(true);
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        var rt = (RectTransform)root.transform;
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
            group.alpha = k;
            rt.anchoredPosition = home + Vector2.up * (1f - k) * 80f;
            yield return null;
        }
        rt.anchoredPosition = home;
    }

    void SetRatio(float ratio)
    {
        if (ratio < target) trailDelay = 0.45f;
        target = ratio;
        fill.fillAmount = ratio;
        if (root.activeSelf) StartCoroutine(Jolt());
    }

    IEnumerator Jolt()
    {
        var rt = (RectTransform)root.transform;
        for (int i = 0; i < 4; i++)
        {
            rt.anchoredPosition = home + Random.insideUnitCircle * 4f;
            yield return null;
        }
        rt.anchoredPosition = home;
    }

    void Update()
    {
        if (!root.activeSelf) return;
        if (trailDelay > 0f) trailDelay -= Time.unscaledDeltaTime;
        else trail.fillAmount = Mathf.MoveTowards(trail.fillAmount, target, Time.unscaledDeltaTime * 0.6f);
    }

    void Hide()
    {
        StartCoroutine(Outro());
    }

    IEnumerator Outro()
    {
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = 1f - t / 0.5f;
            yield return null;
        }
        root.SetActive(false);
    }
}
