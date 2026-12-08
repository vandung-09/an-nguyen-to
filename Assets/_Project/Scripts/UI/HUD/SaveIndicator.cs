using System.Collections;
using UnityEngine;

public class SaveIndicator : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform icon;

    Coroutine running;

    void OnEnable() { GameManager.SavedVisible += Show; }
    void OnDisable() { GameManager.SavedVisible -= Show; }
    void Start() { group.alpha = 0f; }

    void Show()
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        float t = 0f;
        while (t < 1.8f)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = t < 0.2f ? t / 0.2f : t > 1.4f ? 1f - (t - 1.4f) / 0.4f : 1f;
            icon.localRotation = Quaternion.Euler(0f, 0f, -t * 240f);
            yield return null;
        }
        group.alpha = 0f;
        running = null;
    }
}
