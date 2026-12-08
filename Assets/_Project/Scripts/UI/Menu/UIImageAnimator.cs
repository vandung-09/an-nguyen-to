using UnityEngine;
using UnityEngine.UI;

public class UIImageAnimator : MonoBehaviour
{
    public Image image;
    public Sprite[] frames;
    public float fps = 6f;

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        image.sprite = frames[(int)(Time.unscaledTime * fps) % frames.Length];
    }
}
