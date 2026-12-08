using UnityEngine;

public class WindZone : MonoBehaviour
{
    public float lift = 40f;
    public float maxRise = 6f;
    [Tooltip("Gió đỡ người: đang ở trong cột gió thì đặt lại mốc đo quãng rơi (Màn 3)")]
    public bool breaksFall;

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || other.attachedRigidbody == null) return;
        var body = other.attachedRigidbody;
        var v = body.linearVelocity;
        v.y = Mathf.Min(v.y + lift * Time.fixedDeltaTime, maxRise);
        body.linearVelocity = v;
        if (breaksFall)
        {
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc != null) pc.ResetFall();
        }
    }
}
