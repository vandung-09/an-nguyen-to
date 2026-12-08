using UnityEngine;

public class Hazard : MonoBehaviour
{
    public int damage = 1;

    public static void Apply(Collider2D other, Vector2 origin, int amount)
    {
        var target = other.GetComponentInParent<PlayerHealth>();
        if (target != null) target.TakeHit(new HitInfo { damage = amount, origin = origin, source = HitSource.Enemy });
    }

    void OnTriggerStay2D(Collider2D other)
    {
        Apply(other, transform.position, damage);
    }
}
