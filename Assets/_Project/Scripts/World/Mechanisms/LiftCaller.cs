using UnityEngine;

public class LiftCaller : MonoBehaviour
{
    public AudioClip leverSound;

    public LiftPlatform lift;
    public bool callToTop;
    public SpriteRenderer sr;
    public Sprite offSprite;
    public Sprite onSprite;

    bool inRange;

    void Update()
    {
        if (!inRange || Time.timeScale == 0f || !GameInput.Interact) return;
        lift.Call(callToTop);
        Sound.Play(leverSound, 0.6f);
        if (sr != null) sr.sprite = sr.sprite == onSprite ? offSprite : onSprite;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = true;
        InteractPrompt.Show(transform, "Gọi thang", 2f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
