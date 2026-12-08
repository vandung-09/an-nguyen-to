using UnityEngine;

public class FallCushion : MonoBehaviour
{
    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var pc = other.GetComponentInParent<PlayerController>();
        if (pc != null) pc.ResetFall();
    }
}
