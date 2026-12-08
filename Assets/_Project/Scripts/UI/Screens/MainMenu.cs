using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public AudioClip uiSelectSound;
    public AudioClip uiMoveSound;

    enum State { Intro, PressStart, Main, Sub, Leaving }

    public CanvasGroup blackout;
    public CanvasGroup title;
    public CanvasGroup pressStart;
    public CanvasGroup mainGroup;
    public RectTransform mainPanel;

    public Button continueButton;
    public Button newGameButton;
    public Button settingsButton;
    public Button controlsButton;
    public Button creditsButton;
    public Button quitButton;
    public TMP_Text continueInfo;

    public GameObject settingsPanel;
    public GameObject controlsPanel;
    public GameObject creditsPanel;
    public Selectable settingsFirst;
    public Button settingsBack;
    public Button controlsBack;
    public Button creditsBack;
    public SettingsPanel settings;
    public ConfirmDialog confirm;

    public AudioClip menuMusic;

    State state = State.Intro;
    GameObject subPanel;
    Button subOpener;

    void Start()
    {
        Time.timeScale = 1f;
        Sound.PlayMusic(menuMusic);
        mainGroup.alpha = 0f;
        mainGroup.interactable = false;
        mainGroup.blocksRaycasts = false;
        pressStart.gameObject.SetActive(false);
        settingsPanel.SetActive(false);
        controlsPanel.SetActive(false);
        creditsPanel.SetActive(false);

        continueButton.onClick.AddListener(OnContinue);
        newGameButton.onClick.AddListener(OnNewGame);
        settingsButton.onClick.AddListener(() => OpenSub(settingsPanel, settingsButton, settingsFirst));
        controlsButton.onClick.AddListener(() => OpenSub(controlsPanel, controlsButton, controlsBack));
        creditsButton.onClick.AddListener(() => OpenSub(creditsPanel, creditsButton, creditsBack));
        quitButton.onClick.AddListener(OnQuit);
        settingsBack.onClick.AddListener(CloseSub);
        controlsBack.onClick.AddListener(CloseSub);
        creditsBack.onClick.AddListener(CloseSub);
        settings.onSaveDeleted += RefreshContinue;

        RefreshContinue();
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        title.alpha = 0f;
        blackout.alpha = 1f;
        yield return Fade(blackout, 1f, 0f, 1.2f);
        yield return Fade(title, 0f, 1f, 0.8f);
        pressStart.gameObject.SetActive(true);
        state = State.PressStart;
    }

    static IEnumerator Fade(CanvasGroup g, float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            yield return null;
        }
        g.alpha = to;
    }

    void Update()
    {
        switch (state)
        {
            case State.Intro:
                if (Input.anyKeyDown) { StopAllCoroutines(); blackout.alpha = 0f; title.alpha = 1f; pressStart.gameObject.SetActive(true); state = State.PressStart; }
                break;
            case State.PressStart:
                if (Input.anyKeyDown) ShowMain();
                break;
            case State.Main:
                if (confirm.IsOpen || confirm.ClosedFrame == Time.frameCount) break;
                KeepSelection(DefaultButton());
                if (Input.GetButtonDown("Cancel")) OnQuit();
                break;
            case State.Sub:
                if (confirm.IsOpen || confirm.ClosedFrame == Time.frameCount) break;
                if (Input.GetButtonDown("Cancel")) CloseSub();
                break;
        }
    }

    void KeepSelection(Selectable fallback)
    {
        var es = EventSystem.current;
        if (es == null || (es.currentSelectedGameObject != null && es.currentSelectedGameObject.activeInHierarchy)) return;
        if (Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f || Mathf.Abs(GameInput.Horizontal) > 0.1f || Input.GetButtonDown("Submit"))
            Select(fallback);
    }

    static void Select(Selectable s)
    {
        if (s == null || EventSystem.current == null) return;
        MenuSelectable.Mute = true;
        EventSystem.current.SetSelectedGameObject(s.gameObject);
        MenuSelectable.Mute = false;
    }

    Button DefaultButton() => continueButton.interactable ? continueButton : newGameButton;

    void ShowMain()
    {
        state = State.Main;
        Sound.Play(uiSelectSound, 0.45f);
        pressStart.gameObject.SetActive(false);
        StartCoroutine(SlideIn());
    }

    IEnumerator SlideIn()
    {
        yield return null;
        mainGroup.interactable = true;
        mainGroup.blocksRaycasts = true;
        Select(DefaultButton());
        var home = mainPanel.anchoredPosition;
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
            mainGroup.alpha = k;
            mainPanel.anchoredPosition = home + Vector2.left * (1f - k) * 60f;
            yield return null;
        }
        mainGroup.alpha = 1f;
        mainPanel.anchoredPosition = home;
    }

    void RefreshContinue()
    {
        bool has = GameManager.HasSave;
        continueButton.interactable = has;
        if (!has)
        {
            continueInfo.text = "Chưa có dữ liệu lưu";
            return;
        }
        var d = GameManager.Instance.Data;
        int sigils = 0;
        foreach (var s in d.sigils) if (s) sigils++;
        int secs = Mathf.FloorToInt(d.playSeconds);
        continueInfo.text = SceneTitle(d.hasCheckpoint ? d.checkpointScene : GameManager.FirstScene)
            + "   ·   Ấn " + sigils + "/4   ·   " + d.coins + " xu   ·   "
            + (secs / 3600) + ":" + (secs / 60 % 60).ToString("00") + ":" + (secs % 60).ToString("00");
    }

    static string SceneTitle(string scene)
    {
        switch (scene)
        {
            case "Level1": return "Màn 1 · Suối Rêu";
            case "Level2": return "Màn 2 · Hang Rễ";
            case "Level3": return "Màn 3 · Vách Gió";
            case "Level4": return "Màn 4 · Hầm Nham";
            case "Level5": return "Màn 5 · Cội Nguồn";
            default: return scene;
        }
    }

    void OnContinue()
    {
        if (state != State.Main || !GameManager.HasSave) return;
        Sound.Play(uiSelectSound, 0.45f);
        Leave(() => GameManager.Instance.Continue());
    }

    void OnNewGame()
    {
        if (state != State.Main) return;
        Sound.Play(uiSelectSound, 0.45f);
        if (GameManager.HasSave)
            confirm.Show("Bắt đầu hành trình mới?\nTiến trình đã lưu sẽ bị xóa.", () => Leave(() => GameManager.Instance.NewGame()));
        else
            Leave(() => GameManager.Instance.NewGame());
    }

    void OnQuit()
    {
        if (state != State.Main) return;
        Sound.Play(uiSelectSound, 0.45f);
        confirm.Show("Thoát game?", () =>
        {
            Sound.StopMusic();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }

    void Leave(System.Action go)
    {
        state = State.Leaving;
        mainGroup.interactable = false;
        Sound.StopMusic();
        go();
    }

    void OpenSub(GameObject panel, Button opener, Selectable first)
    {
        if (state != State.Main) return;
        Sound.Play(uiSelectSound, 0.45f);
        state = State.Sub;
        subPanel = panel;
        subOpener = opener;
        mainGroup.interactable = false;
        mainGroup.alpha = 0.25f;
        panel.SetActive(true);
        Select(first);
    }

    void CloseSub()
    {
        if (state != State.Sub || subPanel == null) return;
        Sound.Play(uiMoveSound, 0.2f);
        PlayerPrefs.Save();
        subPanel.SetActive(false);
        subPanel = null;
        state = State.Main;
        mainGroup.interactable = true;
        mainGroup.alpha = 1f;
        RefreshContinue();
        Select(subOpener != null && subOpener.interactable ? subOpener : DefaultButton());
    }

    public bool OnMainScreen => state == State.Main;
    public void SkipIntro() { if (state != State.Main) { StopAllCoroutines(); blackout.alpha = 0f; title.alpha = 1f; ShowMain(); } }
}
