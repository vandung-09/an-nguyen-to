using UnityEngine;
using UnityEngine.Events;

public class WeightPlate : MonoBehaviour
{
    public AudioClip leverSound;

    public LeverTarget[] targets;
    public Transform pad;
    public float sink = 0.08f;
    [Tooltip("Gọi khi tấm được đè lần đầu (vd PuzzleLatch.Complete để mở cổng vĩnh viễn)")]
    public UnityEvent onPressed;

    int count;
    Vector3 padRest;

    void Awake()
    {
        padRest = pad.localPosition;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PushBlock>() == null) return;
        count++;
        Apply();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<PushBlock>() == null) return;
        count--;
        Apply();
    }

    void Apply()
    {
        bool pressed = count > 0;
        pad.localPosition = padRest + (pressed ? Vector3.down * sink : Vector3.zero);
        foreach (var t in targets) t.Set(pressed);
        if (pressed)
        {
            Sound.PlayAt(leverSound, transform.position, 0.6f);
            onPressed?.Invoke();
        }
    }
}
