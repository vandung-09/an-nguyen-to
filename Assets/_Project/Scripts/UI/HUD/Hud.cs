using System.Collections;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine;

public class Hud : MonoBehaviour
{
    public Image[] hearts;
    public Sprite heartFull;
    public Sprite heartEmpty;
    public Sprite[] heartBreakFrames;
    public TMP_Text coinText;
    public RectTransform coinIcon;
    public TMP_Text potionText;
    public RectTransform potionIcon;
    public Image[] sigilIcons;
    public Image[] keyIcons;
    public Image damageVignette;

    PlayerHealth health;
    int lastHp = -1;
    int lastMax = -1;
    float shownCoins;
    int lastCoins = -1;
    int lastPotions = -1;
    readonly bool[] hadSigil = new bool[4];
    readonly bool[] hadKey = new bool[4];
    float vignette;

    static readonly Color Dim = new Color(0.22f, 0.22f, 0.26f, 0.55f);

    void OnEnable()
    {
        PlayerHealth.Changed += RefreshHearts;
        PlayerHealth.Hurt += OnHurt;
    }

    void OnDisable()
    {
        PlayerHealth.Changed -= RefreshHearts;
        PlayerHealth.Hurt -= OnHurt;
    }

    void Start()
    {
        var d = GameManager.Instance.Data;
        shownCoins = d.coins;
        lastCoins = d.coins;
        lastPotions = d.potions;
        for (int i = 0; i < 4; i++) { hadSigil[i] = d.sigils[i]; hadKey[i] = d.keys[i] && !d.doorsOpened[i]; }
    }

    void OnHurt()
    {
        vignette = 0.45f;
    }

    void RefreshHearts()
    {
        if (health == null && PlayerController.Instance != null) health = PlayerController.Instance.GetComponent<PlayerHealth>();
        if (health == null) return;
        int max = health.Max, cur = health.Current;
        for (int i = 0; i < hearts.Length; i++)
        {
            bool visible = i < max;
            hearts[i].gameObject.SetActive(visible);
            if (!visible) continue;
            bool full = i < cur;
            if (lastHp >= 0 && !full && i < lastHp && heartBreakFrames != null && heartBreakFrames.Length > 0)
                StartCoroutine(Break(hearts[i]));
            else if (lastHp >= 0 && full && i >= lastHp)
            {
                hearts[i].sprite = heartFull;
                StartCoroutine(Pop(hearts[i].rectTransform, 1.4f));
            }
            else hearts[i].sprite = full ? heartFull : heartEmpty;
        }
        if (lastMax >= 0 && max > lastMax) StartCoroutine(Pop(hearts[max - 1].rectTransform, 1.6f));
        lastHp = cur;
        lastMax = max;
    }

    IEnumerator Break(Image img)
    {
        foreach (var f in heartBreakFrames)
        {
            img.sprite = f;
            yield return new WaitForSecondsRealtime(0.06f);
        }
        if (health == null || System.Array.IndexOf(hearts, img) >= health.Current) img.sprite = heartEmpty;
    }

    static IEnumerator Pop(RectTransform rt, float peak)
    {
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            float k = t / 0.25f;
            rt.localScale = Vector3.one * Mathf.Lerp(peak, 1f, k * k);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    void Update()
    {
        var data = GameManager.Instance.Data;

        if (data.coins != lastCoins)
        {
            if (data.coins > lastCoins) StartCoroutine(Pop(coinIcon, 1.35f));
            lastCoins = data.coins;
        }
        shownCoins = Mathf.MoveTowards(shownCoins, data.coins, Mathf.Max(20f, Mathf.Abs(data.coins - shownCoins) * 6f) * Time.unscaledDeltaTime);
        coinText.text = Mathf.RoundToInt(shownCoins).ToString();

        if (data.potions != lastPotions)
        {
            StartCoroutine(Pop(potionIcon, 1.35f));
            lastPotions = data.potions;
        }
        potionText.text = "x" + data.potions;

        for (int i = 0; i < 4; i++)
        {
            sigilIcons[i].color = data.sigils[i] ? Color.white : Dim;
            if (data.sigils[i] && !hadSigil[i]) StartCoroutine(Pop(sigilIcons[i].rectTransform, 1.8f));
            hadSigil[i] = data.sigils[i];
            bool key = data.keys[i] && !data.doorsOpened[i];
            keyIcons[i].gameObject.SetActive(key);
            if (key && !hadKey[i]) StartCoroutine(Pop(keyIcons[i].rectTransform, 1.8f));
            hadKey[i] = key;
        }

        bool critical = health != null && !health.Dead && health.Current == 1 && health.Max > 1;
        if (critical && hearts.Length > 0)
            hearts[0].rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 7f)));
        float baseline = critical ? 0.1f + 0.06f * Mathf.Sin(Time.unscaledTime * 3.5f) : 0f;
        vignette = Mathf.MoveTowards(vignette, 0f, Time.unscaledDeltaTime * 1.1f);
        var c = damageVignette.color;
        c.a = Mathf.Max(vignette, baseline);
        damageVignette.color = c;
    }
}

public class TutorialTips : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Spawn(SceneManager.GetActiveScene());
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Spawn(s);

    static void Spawn(Scene s)
    {
        if (!s.name.StartsWith("Level")) return;
        if (FindFirstObjectByType<TutorialTips>() != null) return;
        new GameObject("TutorialTips").AddComponent<TutorialTips>();
    }

    public static bool First(string key)
    {
        key = "tip_" + key;
        if (PlayerPrefs.GetInt(key, 0) == 1) return false;
        PlayerPrefs.SetInt(key, 1);
        return true;
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(5f);
        while (GameManager.Instance == null || (GameManager.Instance.Paused)) yield return null;
        if (First("bow_roll")) GameManager.Announce("Mẹo: L bắn cung · Shift lăn né · K ném bom · J chém · H chỉ đường");
    }
}
