using System.Collections.Generic;
using System.Collections;
using System;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using UnityEngine.UI;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    static string SaveKey => Application.isBatchMode ? "save_test_v1" : "save_v1";
    public const string MenuScene = "MainMenu";
    public const string FirstScene = "Level1";
    public const string PrologueScene = "Prologue";

    public static GameManager Instance { get; private set; }
    public static event Action<bool> PausedChanged;
    public static event Action<string> Notice;

    public static bool HasSave => PlayerPrefs.HasKey(SaveKey);

    public SaveData Data { get; private set; }
    public bool Paused { get; private set; }

    Image fade;
    bool busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Application.targetFrameRate = 60;
        Data = Read();
        BuildFader();
        Settings.ApplyDisplay();
    }

    public void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        Data = new SaveData();
    }

    static SaveData Read()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return new SaveData();
        var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
        return data ?? new SaveData();
    }

    public void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    void OnApplicationQuit()
    {
        Save();
    }

    public void NewGame()
    {
        Data = new SaveData();
        Save();
        Go(Application.CanStreamedLevelBeLoaded(PrologueScene) ? PrologueScene : FirstScene, false);
    }

    public void Continue()
    {
        Data = Read();
        string scene = Data.hasCheckpoint ? Data.checkpointScene : FirstScene;
        Go(scene, true);
    }

    public void Go(string scene, bool atCheckpoint)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Announce("Chưa có scene \"" + scene + "\" trong Build Profiles");
            Debug.LogWarning("Scene " + scene + " chưa được thêm vào File > Build Profiles > Scene List");
            return;
        }
        if (scene == MenuScene && SceneManager.GetActiveScene().name != MenuScene) Save();
        if (!busy) StartCoroutine(Transition(scene, atCheckpoint));
    }

    public void PlayerDied()
    {
        Data.deaths++;
        StartCoroutine(DeathSequence());
    }

    public static event Action SavedVisible;

    public void SaveWithIcon()
    {
        Save();
        SavedVisible?.Invoke();
    }

    public void MarkVisited(string roomId)
    {
        if (string.IsNullOrEmpty(roomId) || Data.visitedRooms.Contains(roomId)) return;
        Data.visitedRooms.Add(roomId);
    }

    IEnumerator DeathSequence()
    {
        yield return new WaitForSeconds(2.6f);
        string scene = Data.hasCheckpoint && Application.CanStreamedLevelBeLoaded(Data.checkpointScene)
            ? Data.checkpointScene
            : SceneManager.GetActiveScene().name;
        yield return Transition(scene, true);
    }

    IEnumerator Transition(string scene, bool atCheckpoint)
    {
        busy = true;
        yield return Fade(1f);
        SetPaused(false);

        var op = SceneManager.LoadSceneAsync(scene);
        while (!op.isDone) yield return null;
        yield return null;

        var player = PlayerController.Instance;
        if (player != null)
        {
            if (Data.checkpointScene != scene)
            {
                Data.hasCheckpoint = true;
                Data.checkpointScene = scene;
                Data.cpX = player.transform.position.x;
                Data.cpY = player.transform.position.y;
                Save();
            }
            else if (atCheckpoint)
            {
                player.Respawn(new Vector2(Data.cpX, Data.cpY));
            }
        }

        yield return Fade(0f);
        busy = false;
    }

    void Update()
    {
        bool inMenu = SceneManager.GetActiveScene().name == MenuScene;
        if (!Paused && Time.timeScale > 0f && !inMenu) Data.playSeconds += Time.unscaledDeltaTime;
        if (busy || inMenu) return;
        if (ShopUI.IsOpen || ShopUI.ClosedFrame == Time.frameCount || LevelComplete.IsOpen) return;
        var player = PlayerController.Instance;
        bool alive = player != null && !player.GetComponent<PlayerHealth>().Dead;

        if (GameInput.Map && !Paused && alive)
        {
            if (MapScreen.IsOpen) MapScreen.Instance.Close();
            else if (MapScreen.Instance != null) MapScreen.Instance.Open(false);
            return;
        }
        if (!GameInput.Pause) return;
        if (MapScreen.IsOpen || MapScreen.ClosedFrame == Time.frameCount)
        {
            if (MapScreen.IsOpen) MapScreen.Instance.Close();
            return;
        }
        if (Paused)
        {
            if (PauseMenu.Instance != null) PauseMenu.Instance.OnEscape();
            else SetPaused(false);
            return;
        }
        if (alive) SetPaused(true);
    }

    public void SetPaused(bool value)
    {
        Paused = value;
        Time.timeScale = value ? 0f : 1f;
        PausedChanged?.Invoke(value);
    }

    public static string IdFor(Transform t)
    {
        var p = t.position;
        return SceneManager.GetActiveScene().name + "_" + Mathf.RoundToInt(p.x * 10f) + "_" + Mathf.RoundToInt(p.y * 10f);
    }

    public bool IsCollected(string id)
    {
        return Data.collectedIds.Contains(id);
    }

    public void Collect(string id)
    {
        if (!Data.collectedIds.Contains(id)) Data.collectedIds.Add(id);
        Save();
    }

    public static void Announce(string text)
    {
        Notice?.Invoke(text);
    }

    void BuildFader()
    {
        var canvasObject = new GameObject("Fader");
        canvasObject.transform.SetParent(transform);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var imageObject = new GameObject("Black");
        imageObject.transform.SetParent(canvasObject.transform, false);
        fade = imageObject.AddComponent<Image>();
        fade.color = new Color(0f, 0f, 0f, 0f);
        fade.raycastTarget = false;
        var rect = fade.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    IEnumerator Fade(float target)
    {
        float start = fade.color.a;
        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.unscaledDeltaTime;
            SetFade(Mathf.Lerp(start, target, t / 0.4f));
            yield return null;
        }
        SetFade(target);
    }

    void SetFade(float alpha)
    {
        var c = fade.color;
        c.a = alpha;
        fade.color = c;
    }
}

[Serializable]
public class SaveData
{
    public int coins;
    public int potions = 2;
    public bool[] sigils = new bool[4];
    public bool[] bosses = new bool[4];
    public bool[] keys = new bool[4];
    public bool[] doorsOpened = new bool[4];
    public bool[] altarsFound = new bool[4];
    public bool[] altarsPlaced = new bool[4];
    public bool finalBossDefeated;
    public bool hasCheckpoint;
    public string checkpointScene;
    public float cpX;
    public float cpY;
    public List<string> collectedIds = new List<string>();
    public bool bombBag;
    public int bombLevel;
    public int BombLevel => bombLevel > 0 ? bombLevel : (bombBag ? 1 : 0);
    public int heartCrystals;
    public float playSeconds;
    public int deaths;
    public int kills;
    public List<string> visitedRooms = new List<string>();

    public int MaxHp => 5 + heartCrystals;
}

public struct LevelStats
{
    public int roomsVisited, roomsTotal, secretsFound, secretsTotal, chestsOpened, chestsTotal;

    public static LevelStats Collect()
    {
        var s = new LevelStats();
        var d = GameManager.Instance.Data;
        foreach (var z in CameraZone.All)
        {
            if (string.IsNullOrEmpty(z.roomId)) continue;
            s.roomsTotal++;
            bool seen = d.visitedRooms.Contains(z.roomId);
            if (seen) s.roomsVisited++;
            if (z.secret) { s.secretsTotal++; if (seen) s.secretsFound++; }
        }
        foreach (var c in Object.FindObjectsByType<LootContainer>(FindObjectsSortMode.None))
        {
            if (!c.openWithE) continue;
            s.chestsTotal++;
            if (c.IsOpened) s.chestsOpened++;
        }
        return s;
    }
}
