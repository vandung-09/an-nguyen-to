using UnityEngine;

public class CrystalGate : MonoBehaviour
{
    public AudioClip gateSound;
    public AudioClip shopBuySound;

    public SwitchGroup group;
    public SpriteRenderer gateSprite;
    public Sprite closedSprite;
    public Sprite openSprite;
    public Collider2D blocker;
    public SpriteRenderer[] lamps;
    public Color lampOff = new Color(0.22f, 0.2f, 0.26f);
    public Color lampOn = new Color(0.55f, 0.95f, 1f);
    public string openMessage = "Cổng Pha Lê đã mở!";

    bool open;
    public bool Opened => open;
    string id;
    int shown = -1;

    void Start()
    {
        id = GameManager.IdFor(transform);
        if (GameManager.Instance.IsCollected(id)) SetOpen(false);
        Refresh();
    }

    void Update()
    {
        int n = open ? lamps.Length : group != null ? group.Count : 0;
        if (n != shown) Refresh();
        if (!open && group != null && group.Count >= group.required) Open();
    }

    void Refresh()
    {
        int n = open ? lamps.Length : group != null ? group.Count : 0;
        shown = n;
        for (int i = 0; i < lamps.Length; i++) lamps[i].color = i < n ? lampOn : lampOff;
    }

    public void Open()
    {
        if (open) return;
        GameManager.Instance.Collect(id);
        SetOpen(true);
        Sound.Play(gateSound, 0.75f);
        Sound.Play(shopBuySound, 0.55f);
        CameraFollow.Shake(0.08f, 0.4f);
        if (!string.IsNullOrEmpty(openMessage)) GameManager.Announce(openMessage);
    }

    void SetOpen(bool _)
    {
        open = true;
        gateSprite.sprite = openSprite;
        if (blocker != null) blocker.enabled = false;
        Refresh();
    }
}
