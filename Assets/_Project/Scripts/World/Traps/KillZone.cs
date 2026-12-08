using UnityEngine;

public class KillZone : MonoBehaviour
{
    public bool lethal;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var player = other.GetComponentInParent<PlayerController>();
        var health = player.GetComponent<PlayerHealth>();
        if (lethal) health.Kill(transform.position);
        else health.Fall(player.LastSafe);
    }
}
