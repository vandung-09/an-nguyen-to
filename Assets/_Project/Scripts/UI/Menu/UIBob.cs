using UnityEngine;
using UnityEngine.UI;

public class UIBob : MonoBehaviour
{
    public float amplitude = 8f;
    public float speed = 1.4f;
    public float phase;

    RectTransform rt;
    Vector2 home;

    void Awake()
    {
        rt = (RectTransform)transform;
        home = rt.anchoredPosition;
    }

    void Update()
    {
        rt.anchoredPosition = home + Vector2.up * Mathf.Sin(Time.unscaledTime * speed + phase) * amplitude;
    }
}
