using UnityEngine;

public class HintZone : MonoBehaviour
{
    [TextArea] public string text;
    public bool once = true;

    bool shown;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || (once && shown)) return;
        shown = true;
        GameManager.Announce(text);
    }
}
