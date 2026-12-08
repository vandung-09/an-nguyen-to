using UnityEngine;

public enum PickupKind { Coin, Potion, Key, Sigil }

public class Pickup : MonoBehaviour
{
    public AudioClip coinSound;
    public AudioClip potionPickSound;
    public AudioClip keyJingle;
    public AudioClip sigilJingle;

    static readonly string[] SigilNotes =
    {
        "Ấn Nước: khiên nước tự đỡ 1 đòn gây mất máu, hồi chiêu 8 giây",
        "Ấn Đất: bom nổ mạnh hơn (+1 sát thương), bắn đá vụn",
        "Ấn Gió: nhảy ba, cung bắn loạt 2 mũi tên (hồi chiêu 3 giây)",
        "Ấn Lửa: đòn chém cuối mạnh hơn, thiêu đốt kẻ địch 3 giây"
    };

    public PickupKind kind;
    public int index;
    public int amount = 1;
    public bool persistent;
    [Tooltip("Sprite để nhuộm màu nguyên tố (Chìa). Để trống thì dùng SpriteRenderer trên chính object hoặc con")]
    public SpriteRenderer tintTarget;

    string id;

    void Start()
    {
        var data = GameManager.Instance.Data;
        bool taken = false;
        switch (kind)
        {
            case PickupKind.Sigil:
                taken = data.sigils[index];
                break;
            case PickupKind.Key:
                taken = data.keys[index] || data.doorsOpened[index];
                var target = tintTarget != null ? tintTarget : GetComponentInChildren<SpriteRenderer>();
                if (target != null) target.color = Elements.Colors[index];
                break;
            default:
                if (persistent)
                {
                    id = GameManager.IdFor(transform);
                    taken = GameManager.Instance.IsCollected(id);
                }
                break;
        }
        if (taken) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var data = GameManager.Instance.Data;
        switch (kind)
        {
            case PickupKind.Coin:
                data.coins += amount;
                Sound.Play(coinSound, 0.35f);
                if (persistent) GameManager.Instance.Collect(id);
                break;
            case PickupKind.Potion:
                if (data.potions >= ShopUI.MaxPotions)
                {
                    GameManager.Announce("Túi thuốc đã đầy (" + ShopUI.MaxPotions + ")");
                    return;
                }
                data.potions = Mathf.Min(ShopUI.MaxPotions, data.potions + amount);
                Sound.Play(potionPickSound, 0.5f);
                GameManager.Announce("+1 Thuốc (Q để uống)");
                if (persistent) GameManager.Instance.Collect(id);
                break;
            case PickupKind.Key:
                data.keys[index] = true;
                Sound.PlayJingle(keyJingle);
                GameManager.Announce("Nhặt được Chìa khóa " + Elements.Names[index]);
                GameManager.Instance.SaveWithIcon();
                break;
            case PickupKind.Sigil:
                data.sigils[index] = true;
                Sound.PlayJingle(sigilJingle);
                GameManager.Announce(SigilNotes[index]);
                GameManager.Instance.SaveWithIcon();
                if (index == 1) other.GetComponentInParent<PlayerHealth>().RefreshMax();
                break;
        }
        Destroy(gameObject);
    }
}
