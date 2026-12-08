using System.Collections.Generic;
using UnityEngine.Audio;
using UnityEngine;

public static class Sound
{
    const float HearDistance = 14f;

    static AudioSource effectSource;
    static AudioSource musicSource;
    static float musicLevel;

    public static AudioClip CurrentMusic => musicSource != null && musicSource.isPlaying ? musicSource.clip : null;

    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null || !Application.isPlaying) return;
        CreateSources();
        effectSource.PlayOneShot(clip, volume * Settings.SfxVolume);
    }

    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        var cam = Camera.main;
        if (cam != null && Vector2.Distance(cam.transform.position, position) > HearDistance) return;
        Play(clip, volume);
    }

    public static void PlayMusic(AudioClip clip, float volume = 0.55f)
    {
        if (clip == null) { StopMusic(); return; }
        CreateSources();
        musicLevel = volume;
        UpdateMusicVolume();
        if (musicSource.clip == clip && musicSource.isPlaying) return;
        musicSource.clip = clip;
        musicSource.Play();
    }

    public static void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    public static void PlayJingle(AudioClip clip, float volume = 0.8f)
    {
        if (clip == null) return;
        CreateSources();
        effectSource.PlayOneShot(clip, volume * Settings.MusicVolume);
    }

    public static void UpdateMusicVolume()
    {
        if (musicSource != null) musicSource.volume = musicLevel * Settings.MusicVolume;
    }

    static void CreateSources()
    {
        if (effectSource != null) return;
        var speaker = new GameObject("Loa");
        Object.DontDestroyOnLoad(speaker);
        var mixer = Resources.Load<AudioMixer>("GameMixer");

        effectSource = speaker.AddComponent<AudioSource>();
        effectSource.playOnAwake = false;
        effectSource.outputAudioMixerGroup = mixer.FindMatchingGroups("SFX")[0];

        musicSource = speaker.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.outputAudioMixerGroup = mixer.FindMatchingGroups("Music")[0];
    }
}

public static class Settings
{
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat("music", 0.7f);
        set { PlayerPrefs.SetFloat("music", value); Sound.UpdateMusicVolume(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat("sfx", 1f);
        set => PlayerPrefs.SetFloat("sfx", value);
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt("fullscreen", 1) == 1;
        set { PlayerPrefs.SetInt("fullscreen", value ? 1 : 0); ApplyDisplay(); }
    }

    public static bool ScreenShake
    {
        get => PlayerPrefs.GetInt("shake", 1) == 1;
        set => PlayerPrefs.SetInt("shake", value ? 1 : 0);
    }

    public static event System.Action KeyHintsChanged;
    public static bool KeyHints
    {
        get => PlayerPrefs.GetInt("keyhints", 1) == 1;
        set { PlayerPrefs.SetInt("keyhints", value ? 1 : 0); KeyHintsChanged?.Invoke(); }
    }

    public static List<Vector2Int> Resolutions
    {
        get
        {
            var list = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (v.x >= 960 && !list.Contains(v)) list.Add(v);
            }
            if (list.Count == 0)
                list.AddRange(new[] { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440) });
            return list;
        }
    }

    public static int ResolutionIndex
    {
        get
        {
            var list = Resolutions;
            int saved = PlayerPrefs.GetInt("resolution", -1);
            if (saved >= 0 && saved < list.Count) return saved;
            int best = list.FindIndex(v => v.x == Screen.currentResolution.width && v.y == Screen.currentResolution.height);
            return best >= 0 ? best : list.Count - 1;
        }
        set { PlayerPrefs.SetInt("resolution", value); ApplyDisplay(); }
    }

    public static void ApplyDisplay()
    {
        if (Application.isEditor) return;
        var list = Resolutions;
        var r = list[Mathf.Clamp(ResolutionIndex, 0, list.Count - 1)];
        Screen.SetResolution(r.x, r.y, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }
}
