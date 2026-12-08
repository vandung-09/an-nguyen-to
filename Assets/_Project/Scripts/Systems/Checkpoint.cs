using UnityEngine;
using UnityEngine.SceneManagement;

public class Checkpoint : MonoBehaviour
{
    public AudioClip checkpointSound;

    public SpriteRenderer sr;
    public Sprite idleSprite;
    public Sprite activeSprite;
    public SpriteAnimator anim;

    bool inRange;

    void Start()
    {
        Refresh();
    }

    void Update()
    {
        if (!inRange || Time.timeScale == 0f || !GameInput.Interact) return;
        var data = GameManager.Instance.Data;
        data.hasCheckpoint = true;
        data.checkpointScene = SceneManager.GetActiveScene().name;
        data.cpX = transform.position.x;
        data.cpY = transform.position.y;
        data.potions = Mathf.Max(data.potions, 2);
        GameManager.Instance.SaveWithIcon();
        PlayerController.Instance.GetComponent<PlayerHealth>().RefreshMax();
        Sound.Play(checkpointSound, 0.85f);
        GameManager.Announce("Đã nghỉ và lưu tại điểm nghỉ");
        if (anim != null) anim.Play("saving", true);
        Invoke(nameof(Refresh), 0.6f);
    }

    bool IsActive()
    {
        var data = GameManager.Instance.Data;
        return data.hasCheckpoint && data.checkpointScene == SceneManager.GetActiveScene().name
            && Mathf.Abs(data.cpX - transform.position.x) < 0.01f && Mathf.Abs(data.cpY - transform.position.y) < 0.01f;
    }

    void Refresh()
    {
        bool active = IsActive();
        if (anim != null)
        {
            anim.Play(active ? "active" : "idle");
            return;
        }
        sr.sprite = active ? activeSprite : idleSprite;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = true;
        InteractPrompt.Show(transform, "Nghỉ · hồi đầy tim · lưu", 2.2f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
