using UnityEngine;

public class Teleport : MonoBehaviour
{
    public Transform target;
    [Tooltip("Hiệu ứng tia sáng ở chỗ đi và chỗ đến")]
    public GameObject fxPrefab;
    public bool pressE;
    public string prompt = "Bấm E để về Ngã ba";

    bool inRange;
    PlayerController player;

    void Update()
    {
        if (!pressE || !inRange || player == null) return;
        if (Time.timeScale == 0f || !GameInput.Interact) return;
        Go(player);
    }

    void Go(PlayerController p)
    {
        InteractPrompt.Hide(transform);
        p.TeleportTo(target.position, fxPrefab);
        inRange = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var p = other.GetComponentInParent<PlayerController>();
        if (!pressE)
        {
            Go(p);
            return;
        }
        player = p;
        inRange = true;
        InteractPrompt.Show(transform, string.IsNullOrEmpty(prompt) ? "Dịch chuyển" : prompt, 1.8f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
