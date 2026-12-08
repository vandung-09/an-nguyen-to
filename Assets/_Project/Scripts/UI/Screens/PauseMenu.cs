using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    public AudioClip pauseSound;
    public AudioClip uiSelectSound;
    public AudioClip uiMoveSound;

    public static PauseMenu Instance { get; private set; }

    public GameObject panel;
    public Button resume;
    public Button map;
    public Button settings;
    public Button controls;
    public Button toMenu;
    public TMP_Text areaText;
    public TMP_Text statsText;
    public GameObject settingsPanel;
    public GameObject controlsPanel;
    public Selectable settingsFirst;
    public Button settingsBack;
    public Button controlsBack;
    public ConfirmDialog confirm;

    GameObject sub;
    Button opener;

    void Awake() { Instance = this; }
    void OnEnable() { GameManager.PausedChanged += OnPaused; }
    void OnDisable() { GameManager.PausedChanged -= OnPaused; }

    void Start()
    {
        panel.SetActive(false);
        settingsPanel.SetActive(false);
        controlsPanel.SetActive(false);
        resume.onClick.AddListener(Resume);
        map.onClick.AddListener(OpenMap);
        settings.onClick.AddListener(() => OpenSub(settingsPanel, settings, settingsFirst));
        controls.onClick.AddListener(() => OpenSub(controlsPanel, controls, controlsBack));
        toMenu.onClick.AddListener(AskToMenu);
        settingsBack.onClick.AddListener(CloseSub);
        controlsBack.onClick.AddListener(CloseSub);
    }

    void OnPaused(bool paused)
    {
        if (paused != panel.activeSelf) Sound.Play(pauseSound, 0.45f);
        if (!paused)
        {
            if (sub != null) { sub.SetActive(false); sub = null; }
            panel.SetActive(false);
            return;
        }
        panel.SetActive(true);
        RefreshStats();
        StartCoroutine(SelectNextFrame(resume));
    }

    IEnumerator SelectNextFrame(Selectable s)
    {
        yield return null;
        Select(s);
    }

    static void Select(Selectable s)
    {
        if (s == null || EventSystem.current == null) return;
        MenuSelectable.Mute = true;
        EventSystem.current.SetSelectedGameObject(s.gameObject);
        MenuSelectable.Mute = false;
    }

    void RefreshStats()
    {
        var d = GameManager.Instance.Data;
        var zone = CameraFollow.CurrentZone;
        areaText.text = LevelInfo.Display + (zone != null && !string.IsNullOrEmpty(zone.roomName) ? "\n<size=80%><color=#FFCC52>" + zone.roomName + "</color></size>" : "");
        var s = LevelStats.Collect();
        int secs = Mathf.FloorToInt(d.playSeconds);
        statsText.text =
            "Thời gian chơi<pos=52%><color=#FFCC52>" + (secs / 3600) + ":" + (secs / 60 % 60).ToString("00") + ":" + (secs % 60).ToString("00") + "</color>\n" +
            "Xu<pos=52%><color=#FFCC52>" + d.coins + "</color>\n" +
            "Thuốc<pos=52%><color=#FFCC52>" + d.potions + " / " + ShopUI.MaxPotions + "</color>\n" +
            "Khám phá<pos=52%><color=#FFCC52>" + s.roomsVisited + " / " + s.roomsTotal + " phòng</color>\n" +
            "Rương<pos=52%><color=#FFCC52>" + s.chestsOpened + " / " + s.chestsTotal + "</color>\n" +
            "Bí mật<pos=52%><color=#FFCC52>" + s.secretsFound + " / " + s.secretsTotal + "</color>";
    }

    public void OnEscape()
    {
        if (confirm.IsOpen || confirm.ClosedFrame == Time.frameCount) return;
        if (sub != null) CloseSub();
        else Resume();
    }

    void Update()
    {
        if (!panel.activeSelf || confirm.IsOpen) return;
        var es = EventSystem.current;
        if (es != null && (es.currentSelectedGameObject == null || !es.currentSelectedGameObject.activeInHierarchy)
            && (Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f || Input.GetButtonDown("Submit")))
            Select(sub == settingsPanel ? settingsFirst : sub == controlsPanel ? (Selectable)controlsBack : resume);
    }

    public void Resume()
    {
        Sound.Play(uiSelectSound, 0.45f);
        GameManager.Instance.SetPaused(false);
    }

    void OpenMap()
    {
        Sound.Play(uiSelectSound, 0.45f);
        if (MapScreen.Instance == null) return;
        panel.SetActive(false);
        MapScreen.Instance.Open(true);
    }

    public void OnMapClosed()
    {
        if (!GameManager.Instance.Paused) return;
        panel.SetActive(true);
        Select(map);
    }

    void AskToMenu()
    {
        Sound.Play(uiSelectSound, 0.45f);
        confirm.Show("Về menu chính?\nXu và vật phẩm đã nhặt được lưu lại;\nlần sau chơi tiếp từ chuông nghỉ gần nhất.", ToMenu);
    }

    public void ToMenu()
    {
        GameManager.Instance.Go(GameManager.MenuScene, false);
    }

    void OpenSub(GameObject p, Button from, Selectable first)
    {
        Sound.Play(uiSelectSound, 0.45f);
        sub = p;
        opener = from;
        p.SetActive(true);
        Select(first);
    }

    void CloseSub()
    {
        if (sub == null) return;
        Sound.Play(uiMoveSound, 0.2f);
        PlayerPrefs.Save();
        sub.SetActive(false);
        sub = null;
        Select(opener != null ? opener : resume);
    }
}
