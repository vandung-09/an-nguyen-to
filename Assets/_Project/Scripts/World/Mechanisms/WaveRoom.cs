using UnityEngine;
using UnityEngine.Events;

public class WaveRoom : MonoBehaviour
{
    public LeverTarget[] gates;
    public GameObject[] waves;
    public GameObject reward;
    public int keyIndex = -1;
    public UnityEvent onCleared;

    int index = -1;
    bool started;

    public void Begin()
    {
        if (started) return;
        if (keyIndex >= 0 && GameManager.Instance.Data.keys[keyIndex]) return;
        started = true;
        foreach (var g in gates) g.Set(true);
        Next();
    }

    void Next()
    {
        index++;
        if (index >= waves.Length)
        {
            Finish();
            return;
        }
        waves[index].SetActive(true);
    }

    void Update()
    {
        if (!started || index < 0 || index >= waves.Length) return;
        if (waves[index].GetComponentInChildren<EnemyBase>() != null) return;
        Next();
    }

    void Finish()
    {
        foreach (var g in gates) g.Set(false);
        if (reward != null) reward.SetActive(true);
        onCleared.Invoke();
    }
}
