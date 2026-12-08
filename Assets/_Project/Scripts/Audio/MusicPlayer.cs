using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    public AudioClip levelMusic;
    public AudioClip caveMusic;
    public AudioClip restMusic;
    public AudioClip shopMusic;
    public AudioClip bossMusic;
    public AudioClip victoryJingle;

    bool inBoss;
    float resumeAt;

    void OnEnable()
    {
        BossController.Engaged += OnBoss;
        BossController.Ended += OnBossEnd;
    }

    void OnDisable()
    {
        BossController.Engaged -= OnBoss;
        BossController.Ended -= OnBossEnd;
    }

    void OnBoss(BossController boss)
    {
        inBoss = true;
        Sound.PlayMusic(bossMusic);
    }

    void OnBossEnd()
    {
        inBoss = false;
        Sound.StopMusic();
        Sound.PlayJingle(victoryJingle);
        resumeAt = Time.unscaledTime + 4f;
    }

    void Update()
    {
        if (inBoss || Time.unscaledTime < resumeAt) return;

        var zone = CameraFollow.CurrentZone;
        string room = zone != null ? zone.music : "";

        if (ShopUI.IsOpen) Sound.PlayMusic(shopMusic, 0.5f);
        else if (room == "-") Sound.StopMusic();
        else if (room == "bgm_cave") Sound.PlayMusic(caveMusic, 0.5f);
        else if (room == "bgm_rest") Sound.PlayMusic(restMusic, 0.5f);
        else Sound.PlayMusic(levelMusic);
    }
}
