using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class WaterVolume : MonoBehaviour
{
    public AudioClip splashSound;

    public bool deep = true;
    public GameObject splashPrefab;

    BoxCollider2D box;

    public float Surface => box.bounds.max.y;

    void Awake()
    {
        box = GetComponent<BoxCollider2D>();
    }

    void Splash(Collider2D other)
    {
        if (splashPrefab == null) return;
        Instantiate(splashPrefab, new Vector3(other.transform.position.x, Surface + 0.4f, 0f), Quaternion.identity);
        Sound.Play(splashSound, 0.55f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var p = other.GetComponentInParent<PlayerController>();
        if (p == null) return;
        p.EnterWater(this);
        Splash(other);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var p = other.GetComponentInParent<PlayerController>();
        if (p == null) return;
        p.ExitWater(this);
        if (other.transform.position.y > Surface - 0.5f) Splash(other);
    }
}
