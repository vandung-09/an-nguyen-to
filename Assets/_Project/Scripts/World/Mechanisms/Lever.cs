using UnityEngine;
using UnityEngine.Events;

public class Lever : MonoBehaviour
{
    public AudioClip leverSound;
    public AudioClip stoneRiseSound;

    public SpriteRenderer sr;
    public Sprite offSprite;
    public Sprite onSprite;
    public LeverTarget[] targets;
    [Tooltip("Chỉ bật một lần, không gạt ngược lại được (cần gạt hồ cống Màn 1)")]
    public bool oneShot;
    [Tooltip("Ghi vào file lưu: tải lại màn thì cơ quan vẫn ở trạng thái đã bật")]
    public bool persistent;
    public string prompt = "Bấm E để kéo cần gạt";
    public string onMessage;
    public UnityEvent onActivated;

    bool on;
    public bool On => on;
    bool inRange;
    string id;

    void Start()
    {
        if (!persistent) return;
        id = GameManager.IdFor(transform);
        if (!GameManager.Instance.IsCollected(id)) return;
        on = true;
        sr.sprite = onSprite;
        foreach (var t in targets) t.Snap(true);
    }

    void Update()
    {
        if (!inRange || Time.timeScale == 0f || !GameInput.Interact) return;
        if (oneShot && on) return;
        on = !on;
        sr.sprite = on ? onSprite : offSprite;
        foreach (var t in targets) t.Set(on);
        Sound.Play(leverSound, 0.6f);
        if (on && targets.Length > 0) Sound.Play(stoneRiseSound, 0.65f);
        CameraFollow.Shake(0.08f, 0.4f);
        if (on)
        {
            if (persistent) GameManager.Instance.Collect(id);
            if (oneShot) InteractPrompt.Hide(transform);
            if (!string.IsNullOrEmpty(onMessage)) GameManager.Announce(onMessage);
            onActivated.Invoke();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = true;
        if (!(oneShot && on)) InteractPrompt.Show(transform, "Kéo cần gạt", 2f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
