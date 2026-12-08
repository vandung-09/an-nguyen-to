using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ShopEffect { Potion, BombBag, HeartCrystal }

public class ShopUI : MonoBehaviour
{
    public AudioClip shopOpenSound;
    public AudioClip uiMoveSound;
    public AudioClip uiErrorSound;
    public AudioClip shopBuySound;

    [Serializable]
    public class Row
    {
        public ShopEffect effect;
        public int price;
        public Button button;
        public TMP_Text buttonLabel;
        public TMP_Text priceLabel;
    }

    public static ShopUI Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.panel.activeSelf;
    public static int ClosedFrame { get; private set; } = -1;
    int openedFrame = -1;

    public GameObject panel;
    public TMP_Text coinText;
    public Row[] rows;

    public const int MaxPotions = 3;
    public const int PotionPrice = 20;
    public const int MaxHearts = 5;
    static readonly int[] HeartPrices = { 80, 130, 190, 260, 340 };
    static readonly int[] BombPrices = { 50, 120, 220 };
    static readonly string[] BombNames = { "Túi bom lớn", "Thuốc nổ mạnh", "Bom liên hoàn" };
    static readonly string[] BombDescs = { "Mỗi lần ném (K) ra 2 quả bom.", "Bom nổ rộng hơn 40%.", "Ném 3 quả mỗi lần, mỗi quả +1 sát thương." };

    static int LevelNumber => LevelInfo.Current != null ? LevelInfo.Current.levelIndex + 1 : 1;

    void Awake()
    {
        Instance = this;
        panel.SetActive(false);
        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            rows[i].button.onClick.AddListener(() => Buy(index));
        }
    }

    public void Open()
    {
        panel.SetActive(true);
        openedFrame = Time.frameCount;
        if (PlayerController.Instance != null) PlayerController.Instance.Locked = true;
        Sound.Play(shopOpenSound, 0.5f);
        Refresh();
    }

    public void Close()
    {
        panel.SetActive(false);
        ClosedFrame = Time.frameCount;
        Sound.Play(uiMoveSound, 0.2f);
        if (PlayerController.Instance != null) PlayerController.Instance.Locked = false;
    }

    void Update()
    {
        if (!panel.activeSelf || Time.frameCount == openedFrame) return;
        if (GameInput.Cancel || GameInput.Interact) { Close(); return; }
        for (int i = 0; i < rows.Length && i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) Buy(i);
    }

    struct Offer { public string name, desc, blocked; public int price; }

    static Offer OfferFor(ShopEffect e, SaveData d)
    {
        var o = new Offer();
        switch (e)
        {
            case ShopEffect.Potion:
                o.name = "Thuốc hồi máu";
                o.desc = "Hồi 2 tim (Q). Đang mang " + d.potions + " / " + MaxPotions + " lọ.";
                o.price = PotionPrice;
                if (d.potions >= MaxPotions) o.blocked = "Túi đầy";
                break;
            case ShopEffect.BombBag:
            {
                int lv = d.BombLevel;
                if (lv >= BombPrices.Length)
                {
                    o.name = "Bom liên hoàn";
                    o.desc = "Đã nâng bom lên bậc cao nhất.";
                    o.price = 0;
                    o.blocked = "Tối đa";
                    break;
                }
                o.name = BombNames[lv];
                o.desc = "Bậc " + (lv + 1) + "/3: " + BombDescs[lv];
                o.price = BombPrices[lv];
                if (lv + 1 > LevelNumber) o.blocked = "Mở ở Màn " + (lv + 1);
                break;
            }
            case ShopEffect.HeartCrystal:
            {
                int n = d.heartCrystals;
                if (n >= MaxHearts)
                {
                    o.name = "Ngọc tim 5/5";
                    o.desc = "Đã có đủ 5 ngọc tim.";
                    o.price = 0;
                    o.blocked = "Tối đa";
                    break;
                }
                o.name = "Ngọc tim " + (n + 1) + "/5";
                o.desc = "+1 tim tối đa (" + d.MaxHp + " → " + (d.MaxHp + 1) + "), hồi đầy máu.";
                o.price = HeartPrices[n];
                if (n + 1 > LevelNumber) o.blocked = "Mở ở Màn " + (n + 1);
                break;
            }
        }
        if (o.blocked == null && d.coins < o.price) o.blocked = "Thiếu xu";
        return o;
    }

    TMP_Text Find(Row row, string child)
    {
        var t = row.button.transform.parent.Find(child);
        return t != null ? t.GetComponent<TMP_Text>() : null;
    }

    void Refresh()
    {
        var d = GameManager.Instance.Data;
        coinText.text = ": " + d.coins;
        for (int i = 0; i < rows.Length; i++)
        {
            var o = OfferFor(rows[i].effect, d);
            rows[i].price = o.price;
            rows[i].button.interactable = o.blocked == null;
            rows[i].buttonLabel.text = o.blocked ?? "Mua (" + (i + 1) + ")";
            rows[i].priceLabel.text = o.price > 0 ? o.price + " xu" : "—";
            var name = Find(rows[i], "Name");
            if (name != null) name.text = (i + 1) + ". " + o.name;
            var desc = Find(rows[i], "Desc");
            if (desc != null) desc.text = o.desc;
        }
    }

    public void Buy(int index)
    {
        if (index < 0 || index >= rows.Length) return;
        var d = GameManager.Instance.Data;
        var o = OfferFor(rows[index].effect, d);
        if (o.blocked != null)
        {
            GameManager.Announce(o.blocked == "Thiếu xu" ? "Thiếu xu: cần " + o.price + " xu" : o.blocked);
            Sound.Play(uiErrorSound, 0.3f);
            return;
        }
        d.coins -= o.price;
        var health = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<PlayerHealth>() : null;
        switch (rows[index].effect)
        {
            case ShopEffect.Potion:
                d.potions = Mathf.Min(MaxPotions, d.potions + 1);
                GameManager.Announce("Đã mua Thuốc hồi máu (Q để uống)");
                break;
            case ShopEffect.BombBag:
                d.bombLevel = d.BombLevel + 1;
                d.bombBag = true;
                GameManager.Announce(BombNames[d.bombLevel - 1] + ": " + BombDescs[d.bombLevel - 1]);
                break;
            case ShopEffect.HeartCrystal:
                d.heartCrystals++;
                if (health != null) { health.RefreshMax(); health.Heal(health.Max); }
                GameManager.Announce("Ngọc tim: +1 tim tối đa (" + d.MaxHp + " tim)");
                break;
        }
        GameManager.Instance.Save();
        Sound.Play(shopBuySound, 0.55f);
        Refresh();
    }
}
