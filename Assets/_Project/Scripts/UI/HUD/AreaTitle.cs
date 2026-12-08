using System.Collections;
using TMPro;
using UnityEngine;

public class AreaTitle : MonoBehaviour
{
    public AudioClip noticeSound;

    public CanvasGroup card;
    public TMP_Text cardTop;
    public TMP_Text cardTitle;
    public CanvasGroup room;
    public TMP_Text roomText;
    public TMP_Text roomSub;
    public string levelLabel = "MÀN 1";
    public string levelName = "SUỐI RÊU";

    string lastRoom;
    bool cardShowing;
    Coroutine roomRoutine;

    void OnEnable() { CameraFollow.ZoneChanged += OnZone; }
    void OnDisable() { CameraFollow.ZoneChanged -= OnZone; }

    void Start()
    {
        card.alpha = 0f;
        room.alpha = 0f;
        if (LevelInfo.Current != null) { levelLabel = LevelInfo.Label; levelName = LevelInfo.Name; }
        cardTop.text = levelLabel;
        cardTitle.text = levelName;
        StartCoroutine(Card());
    }

    IEnumerator Card()
    {
        cardShowing = true;
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Fade(card, 0f, 1f, 0.7f);
        yield return new WaitForSecondsRealtime(2.2f);
        yield return Fade(card, 1f, 0f, 0.9f);
        cardShowing = false;
    }

    void OnZone(CameraZone z)
    {
        if (string.IsNullOrEmpty(z.roomName)) return;
        bool firstVisit = z.roomName != lastRoom;
        lastRoom = z.roomName;
        if (cardShowing || !firstVisit) return;
        roomText.text = z.roomName;
        roomSub.text = z.secret ? "— Khu bí mật —" : "";
        if (z.secret) Sound.Play(noticeSound, 0.25f);
        if (roomRoutine != null) StopCoroutine(roomRoutine);
        roomRoutine = StartCoroutine(RoomPopup());
    }

    IEnumerator RoomPopup()
    {
        yield return Fade(room, room.alpha, 1f, 0.35f);
        yield return new WaitForSecondsRealtime(1.8f);
        yield return Fade(room, 1f, 0f, 0.6f);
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
}
