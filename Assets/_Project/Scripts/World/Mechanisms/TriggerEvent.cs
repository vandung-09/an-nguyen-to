using UnityEngine;
using UnityEngine.Events;

public class TriggerEvent : MonoBehaviour
{
    public UnityEvent onEnter;
    public bool once = true;

    bool fired;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || (once && fired)) return;
        fired = true;
        onEnter.Invoke();
    }
}
