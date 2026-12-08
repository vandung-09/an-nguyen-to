using UnityEngine;
using UnityEngine.Events;

public class SwitchGroup : MonoBehaviour
{
    public int required = 3;
    public UnityEvent onComplete;

    int count;
    public int Count => count;

    public void Add()
    {
        count++;
        if (count == required) onComplete.Invoke();
    }
}
