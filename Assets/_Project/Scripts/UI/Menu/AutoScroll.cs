using UnityEngine;
using UnityEngine.UI;

public class AutoScroll : MonoBehaviour
{
    public RectTransform content;
    public RectTransform viewport;
    public float speed = 45f;

    float y;

    void OnEnable()
    {
        y = -viewport.rect.height * 0.5f;
        Apply();
    }

    void Update()
    {
        float manual = Input.GetAxisRaw("Vertical");
        y += (Mathf.Abs(manual) > 0.1f ? -manual * speed * 6f : speed) * Time.unscaledDeltaTime;
        float max = content.rect.height + 40f;
        if (y > max) y = -viewport.rect.height;
        if (y < -viewport.rect.height) y = -viewport.rect.height;
        Apply();
    }

    void Apply()
    {
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);
    }
}
