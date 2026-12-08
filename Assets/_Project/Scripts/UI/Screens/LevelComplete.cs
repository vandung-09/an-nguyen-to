using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LevelComplete : MonoBehaviour
{
    public AudioClip shopBuySound;
    public AudioClip noticeSound;
    public AudioClip uiSelectSound;
    public AudioClip uiMoveSound;
    public AudioClip victoryJingle;

    public static LevelComplete Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.root.activeSelf;

    public GameObject root;
    public CanvasGroup group;
    public TMP_Text title;
    public TMP_Text subtitle;
    public TMP_Text statsLeft;
    public TMP_Text statsRight;
    public TMP_Text rank;
    public Button toMenu;
    public Button stay;

    void Awake()
    {
        Instance = this;
        root.SetActive(false);
    }

    void Start()
    {
        toMenu.onClick.AddListener(() =>
        {
            Sound.Play(uiSelectSound, 0.45f);
            Time.timeScale = 1f;
            GameManager.Instance.Go(GameManager.MenuScene, false);
        });
        stay.onClick.AddListener(() =>
        {
            Sound.Play(uiMoveSound, 0.2f);
            root.SetActive(false);
            Time.timeScale = 1f;
            if (PlayerController.Instance != null) PlayerController.Instance.Locked = false;
        });
    }

    public void Show(string nextLevelNote)
    {
        if (IsOpen) return;
        GameManager.Instance.SaveWithIcon();
        root.SetActive(true);
        subtitle.text = nextLevelNote;
        title.text = LevelInfo.CompleteTitle;
        foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true))
            if (t.name == "Top") t.text = "HOÀN THÀNH " + LevelInfo.Label;
        Time.timeScale = 0f;
        if (PlayerController.Instance != null) PlayerController.Instance.Locked = true;
        Sound.StopMusic();
        Sound.PlayJingle(victoryJingle);
        StartCoroutine(Reveal());
    }

    IEnumerator Reveal()
    {
        var d = GameManager.Instance.Data;
        var s = LevelStats.Collect();
        int secs = Mathf.FloorToInt(d.playSeconds);
        string time = (secs / 3600) + ":" + (secs / 60 % 60).ToString("00") + ":" + (secs % 60).ToString("00");
        string[] labels = { "Thời gian", "Xu", "Quái đã hạ", "Số lần gục ngã", "Khám phá", "Rương", "Bí mật" };
        string[] values = { time, d.coins.ToString(), d.kills.ToString(), d.deaths.ToString(), s.roomsVisited + " / " + s.roomsTotal, s.chestsOpened + " / " + s.chestsTotal, s.secretsFound + " / " + s.secretsTotal };
        float pct = (s.roomsVisited + s.chestsOpened + s.secretsFound) / (float)Mathf.Max(1, s.roomsTotal + s.chestsTotal + s.secretsTotal);
        rank.text = "";
        statsLeft.text = statsRight.text = "";

        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.SmoothStep(0f, 1f, t / 0.6f);
            yield return null;
        }
        for (int i = 0; i < labels.Length; i++)
        {
            statsLeft.text += labels[i] + "\n";
            statsRight.text += "<color=#FFCC52>" + values[i] + "</color>\n";
            Sound.Play(uiMoveSound, 0.2f);
            yield return new WaitForSecondsRealtime(0.22f);
        }
        yield return new WaitForSecondsRealtime(0.3f);
        rank.text = "Khám phá " + Mathf.RoundToInt(pct * 100f) + "%  —  " + (pct >= 0.99f ? "<color=#FFCC52>Người Giữ Mầm hoàn hảo</color>" : pct >= 0.75f ? "Nhà thám hiểm" : pct >= 0.45f ? "Lữ khách" : "Người mới đặt chân");
        Sound.Play(pct >= 0.99f ? shopBuySound : noticeSound, 0.4f);
        MenuSelectable.Mute = true;
        EventSystem.current?.SetSelectedGameObject(toMenu.gameObject);
        MenuSelectable.Mute = false;
    }
}
