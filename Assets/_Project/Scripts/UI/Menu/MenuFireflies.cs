using UnityEngine;
using UnityEngine.UI;

public class MenuFireflies : MonoBehaviour
{
    public Sprite sprite;
    public int count = 26;
    public Vector2 area = new Vector2(1920f, 1080f);

    RectTransform[] flies;
    Vector2[] seeds;
    Image[] images;

    void Start()
    {
        flies = new RectTransform[count];
        seeds = new Vector2[count];
        images = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Firefly", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            float s = Random.Range(5f, 11f);
            img.rectTransform.sizeDelta = new Vector2(s, s);
            img.color = new Color(1f, 0.92f, 0.55f, 0f);
            flies[i] = img.rectTransform;
            images[i] = img;
            seeds[i] = new Vector2(Random.value * 100f, Random.Range(0.15f, 0.45f));
        }
    }

    void Update()
    {
        float t = Time.unscaledTime;
        for (int i = 0; i < count; i++)
        {
            var sd = seeds[i];
            float x = Mathf.Repeat(sd.x * 37f + t * 18f * sd.y, area.x) - area.x * 0.5f + Mathf.Sin(t * 0.7f + sd.x) * 40f;
            float y = Mathf.Repeat(sd.x * 53f + t * 22f * sd.y, area.y * 0.8f) - area.y * 0.45f + Mathf.Sin(t * 1.3f + sd.x * 2f) * 25f;
            flies[i].anchoredPosition = new Vector2(x, y);
            float glow = (Mathf.Sin(t * (1.5f + sd.y * 4f) + sd.x) + 1f) * 0.5f;
            images[i].color = new Color(1f, 0.92f, 0.55f, glow * 0.8f);
        }
    }
}
