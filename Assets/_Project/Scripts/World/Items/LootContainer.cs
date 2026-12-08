using System.Collections;
using UnityEngine;

public class LootContainer : MonoBehaviour, IDamageable
{
    public AudioClip openSound;

    public SpriteAnimator anim;
    public Sprite openedSprite;
    public GameObject[] drops;
    public bool openWithE;
    public bool destroyAfterOpen = true;
    public bool persistent = true;
    public string prompt = "Bấm E để mở rương";

    bool opened;
    public bool IsOpened => opened;
    bool inRange;
    string id;

    void Start()
    {
        if (!persistent) return;
        id = GameManager.IdFor(transform);
        if (!GameManager.Instance.IsCollected(id)) return;
        opened = true;
        if (destroyAfterOpen) Destroy(gameObject);
        else ShowOpened();
    }

    void Update()
    {
        if (openWithE && inRange && !opened && Time.timeScale > 0f && GameInput.Interact) Open();
    }

    public void TakeHit(HitInfo hit)
    {
        if (hit.source == HitSource.Enemy) return;
        Open();
    }

    void Open()
    {
        if (opened) return;
        opened = true;
        InteractPrompt.Hide(transform);
        if (persistent) GameManager.Instance.Collect(id);
        Sound.Play(openSound, 0.6f);
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        StartCoroutine(OpenRoutine());
    }

    IEnumerator OpenRoutine()
    {
        if (anim != null && anim.Has("open"))
        {
            anim.Play("open", true);
            float t = 0f;
            while (!anim.Finished && t < 1.5f)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
        float x = -0.3f;
        foreach (var d in drops)
        {
            if (d == null) continue;
            Instantiate(d, DropPoint(x), Quaternion.identity);
            x += 0.6f;
        }
        if (destroyAfterOpen) Destroy(gameObject);
        else ShowOpened();
    }

    Vector3 DropPoint(float x)
    {
        const float half = 0.3f;
        int ground = LayerMask.GetMask("Ground");
        Vector2 from = (Vector2)transform.position + new Vector2(0f, 0.3f);
        Vector2 to = from + new Vector2(x, 0f);
        float dir = Mathf.Sign(x);
        foreach (var hit in Physics2D.LinecastAll(from, to + new Vector2(dir * half, 0f), ground))
        {
            if (hit.collider.isTrigger || hit.collider.GetComponent<PlatformEffector2D>() != null || hit.distance <= 0f) continue;
            to.x = hit.point.x - dir * half;
            break;
        }
        foreach (var c in Physics2D.OverlapPointAll(to, ground))
            if (!c.isTrigger && c.GetComponent<PlatformEffector2D>() == null) { to = from + new Vector2(0f, 0.2f); break; }
        return new Vector3(to.x, to.y, transform.position.z);
    }

    void ShowOpened()
    {
        if (anim != null) anim.enabled = false;
        if (anim != null && openedSprite != null) anim.GetComponent<SpriteRenderer>().sprite = openedSprite;
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!openWithE || opened || !other.CompareTag("Player")) return;
        inRange = true;
        InteractPrompt.Show(transform, "Mở rương", 1.6f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
