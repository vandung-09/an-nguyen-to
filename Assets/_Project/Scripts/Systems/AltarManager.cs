using UnityEngine;
using UnityEngine.Events;

public class AltarManager : MonoBehaviour
{
    public UnityEvent onAllPlaced;

    bool done;

    void Update()
    {
        if (done) return;
        foreach (var placed in GameManager.Instance.Data.altarsPlaced)
        {
            if (!placed) return;
        }
        done = true;
        onAllPlaced.Invoke();
    }
}
