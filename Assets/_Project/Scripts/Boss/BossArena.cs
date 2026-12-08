using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class BossArena : MonoBehaviour
{
    public AudioClip gateSound;

    public BossController boss;
    public LeverTarget[] gates;
    public GameObject reward;
    [Tooltip("Bật khi boss đã bị hạ (đường tắt, cổng dịch chuyển...)")]
    public GameObject[] enableOnDefeat;
    [Tooltip("Tắt khi boss đã bị hạ (nắp hố đường tắt...)")]
    public GameObject[] disableOnDefeat;
    public int rewardCoins = 10;
    public string introText;

    bool started;

    bool IsDefeated()
    {
        var data = GameManager.Instance.Data;
        return boss.isFinalBoss ? data.finalBossDefeated : data.bosses[boss.bossIndex];
    }

    void Start()
    {
        bool defeated = IsDefeated();
        if (reward != null) reward.SetActive(defeated);
        ApplyDefeatedObjects(defeated);
        if (defeated)
        {
            Destroy(boss.gameObject);
            boss = null;
            return;
        }
        boss.Setup(GetComponent<BoxCollider2D>().bounds);
        boss.onDefeated.AddListener(OnBossDefeated);
    }

    void ApplyDefeatedObjects(bool defeated)
    {
        foreach (var go in enableOnDefeat) if (go != null) go.SetActive(defeated);
        foreach (var go in disableOnDefeat) if (go != null) go.SetActive(!defeated);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (started || boss == null || !other.CompareTag("Player")) return;
        started = true;
        foreach (var g in gates) g.Set(true);
        if (gates.Length > 0) Sound.Play(gateSound, 0.75f);
        if (!string.IsNullOrEmpty(introText)) GameManager.Announce(introText);
        boss.Begin();
    }

    void OnBossDefeated()
    {
        foreach (var g in gates) g.Set(false);
        if (gates.Length > 0) Sound.Play(gateSound, 0.52f);
        if (reward != null) reward.SetActive(true);
        ApplyDefeatedObjects(true);
        GameManager.Instance.Data.coins += rewardCoins;
        GameManager.Instance.Save();
        var health = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<PlayerHealth>() : null;
        if (health != null) health.RefreshMax();
    }
}
