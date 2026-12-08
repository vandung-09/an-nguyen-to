using UnityEngine;

public class CoolingValve : MonoBehaviour
{
    public AudioClip uiMoveSound;
    public AudioClip gateSound;
    public AudioClip leverSound;
    public AudioClip splashSound;

    public Collider2D gateBlocker;
    public SpriteRenderer gateSr;
    public Transform wheel;
    public BubbleEmitter steam;
    public float openTime = 6f;
    public string prompt = "Vặn van làm mát";
    [Tooltip("Van phụ (phía bên kia cổng): vặn thì gọi van chính")]
    public CoolingValve linked;

    bool inRange;
    float openLeft;
    float tick;

    public bool Open => openLeft > 0f;

    void Update()
    {
        if (inRange && Time.timeScale > 0f && GameInput.Interact) { if (linked != null) linked.Turn(); else Turn(); }
        if (linked != null) { if (wheel != null && linked.Open) wheel.Rotate(0f, 0f, -200f * Time.deltaTime); return; }
        if (openLeft > 0f)
        {
            openLeft -= Time.deltaTime;
            tick -= Time.deltaTime;
            if (tick <= 0f) { Sound.PlayAt(uiMoveSound, gateSr.transform.position, 0.2f * (openLeft < 2f ? 0.9f : 0.5f)); tick = openLeft < 2f ? 0.25f : 0.5f; }
            if (wheel != null) wheel.Rotate(0f, 0f, -200f * Time.deltaTime);
            if (openLeft <= 0f) { SetGate(true); Sound.PlayAt(gateSound, gateSr.transform.position, 0.75f); }
        }
        if (gateSr != null)
        {
            float hot = openLeft > 0f ? Mathf.Clamp01(1f - openLeft / 2f) : 1f;
            var c = Color.Lerp(new Color(0.55f, 0.6f, 0.7f, 0.35f), Color.white, hot);
            if (openLeft <= 0f) c *= 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
            c.a = openLeft > 0f ? Mathf.Lerp(0.35f, 1f, hot) : 1f;
            gateSr.color = c;
        }
        if (steam != null) steam.enabled = openLeft > 0f;
    }

    public void Turn()
    {
        if (openLeft > 0f) { openLeft = openTime; return; }
        openLeft = openTime;
        tick = 0f;
        SetGate(false);
        Sound.Play(leverSound, 0.6f);
        Sound.PlayAt(splashSound, transform.position, 0.55f);
        GameManager.Announce("Cổng nhiệt nguội đi trong " + openTime.ToString("0") + " giây — chạy nhanh!");
    }

    void SetGate(bool closed)
    {
        if (gateBlocker != null) gateBlocker.enabled = closed;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = true;
        InteractPrompt.Show(transform, prompt, 2f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
