using UnityEngine;
using UnityEngine.UI;

public class UIPulse : MonoBehaviour
{
    public CanvasGroup group;
    public float speed = 2.2f;
    public float min = 0.25f;

    void Update()
    {
        group.alpha = Mathf.Lerp(min, 1f, (Mathf.Sin(Time.unscaledTime * speed) + 1f) * 0.5f);
    }
}
