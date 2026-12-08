using UnityEngine;

public class SideWind : MonoBehaviour
{
    public float push = 4.5f;

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var pc = other.GetComponentInParent<PlayerController>();
        if (pc != null) pc.AddWind(push);
    }
}
