using System;
using UnityEngine;
using UnityEngine.UI;

public class SettingsPanel : MonoBehaviour
{
    public AudioClip coinSound;
    public AudioClip uiErrorSound;
    public AudioClip wallBreakSound;

    public Slider music;
    public Slider sfx;
    public OptionSelector fullscreen;
    public OptionSelector resolution;
    public OptionSelector shake;
    public OptionSelector keyHints;
    public Button deleteSave;
    public ConfirmDialog confirm;

    public event Action onSaveDeleted;

    float nextPreview;

    void Awake()
    {
        music.value = Settings.MusicVolume;
        sfx.value = Settings.SfxVolume;
        music.onValueChanged.AddListener(v => Settings.MusicVolume = v);
        sfx.onValueChanged.AddListener(v =>
        {
            Settings.SfxVolume = v;
            if (Time.unscaledTime > nextPreview) { Sound.Play(coinSound, 0.35f); nextPreview = Time.unscaledTime + 0.15f; }
        });

        var onOff = new[] { "Tắt", "Bật" };
        fullscreen.SetOptions(onOff, Settings.Fullscreen ? 1 : 0);
        fullscreen.Changed += i => Settings.Fullscreen = i == 1;

        var list = Settings.Resolutions;
        var names = new string[list.Count];
        for (int i = 0; i < list.Count; i++) names[i] = list[i].x + " × " + list[i].y;
        resolution.SetOptions(names, Settings.ResolutionIndex);
        resolution.Changed += i => Settings.ResolutionIndex = i;

        shake.SetOptions(onOff, Settings.ScreenShake ? 1 : 0);
        shake.Changed += i => Settings.ScreenShake = i == 1;

        if (keyHints != null)
        {
            keyHints.SetOptions(onOff, Settings.KeyHints ? 1 : 0);
            keyHints.Changed += i => Settings.KeyHints = i == 1;
        }

        if (deleteSave != null) deleteSave.onClick.AddListener(() =>
        {
            if (!GameManager.HasSave)
            {
                Sound.Play(uiErrorSound, 0.3f);
                return;
            }
            confirm.Show("Xóa toàn bộ dữ liệu lưu?\nKhông thể hoàn tác.", () =>
            {
                GameManager.Instance.DeleteSave();
                Sound.Play(wallBreakSound, 0.7f);
                onSaveDeleted?.Invoke();
            });
        });
    }
}
