using UnityEngine;

public class PuzzleLatch : MonoBehaviour
{
    public AudioClip gateSound;
    public AudioClip stoneRiseSound;

    public LeverTarget[] targets;
    public GameObject[] enableOnComplete;
    public string message;

    bool done;
    string id;

    void Start()
    {
        id = GameManager.IdFor(transform);
        if (!GameManager.Instance.IsCollected(id)) return;
        done = true;
        foreach (var t in targets) if (t != null) t.Snap(true);
        foreach (var g in enableOnComplete) if (g != null) g.SetActive(true);
    }

    public bool Done => done;

    public void Complete()
    {
        if (done) return;
        done = true;
        GameManager.Instance.Collect(id);
        foreach (var t in targets) if (t != null) t.Set(true);
        foreach (var g in enableOnComplete) if (g != null) g.SetActive(true);
        Sound.Play(gateSound, 0.75f);
        Sound.Play(stoneRiseSound, 0.65f);
        CameraFollow.Shake(0.1f, 0.5f);
        if (!string.IsNullOrEmpty(message)) GameManager.Announce(message);
    }
}
