using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CreditsRoll : MonoBehaviour
{
    public AudioClip menuMusic;

    public RectTransform content;
    public TMP_Text body;
    public TMP_Text footer;
    public Image tree;
    public float speed = 55f;

    bool done;

    IEnumerator Start()
    {
        Sound.PlayMusic(menuMusic);
        var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
        if (d != null)
        {
            d.finalBossDefeated = true;
            GameManager.Instance.Save();
            int secs = Mathf.FloorToInt(d.playSeconds);
            body.text = body.text.Replace("{time}", (secs / 3600) + ":" + (secs / 60 % 60).ToString("00") + ":" + (secs % 60).ToString("00"))
                .Replace("{coins}", d.coins.ToString()).Replace("{kills}", d.kills.ToString()).Replace("{deaths}", d.deaths.ToString());
        }
        footer.alpha = 0f;
        float t = 0f;
        while (t < 1.5f) { t += Time.deltaTime; tree.color = new Color(1f, 1f, 1f, t / 1.5f); yield return null; }
        body.ForceMeshUpdate();
        float end = body.preferredHeight + 1080f * 0.55f;
        float y = content.anchoredPosition.y;
        while (y < end)
        {
            y += speed * (Input.anyKey ? 4f : 1f) * Time.deltaTime;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);
            yield return null;
        }
        done = true;
        t = 0f;
        while (t < 1f) { t += Time.deltaTime; footer.alpha = t; yield return null; }
    }

    void Update()
    {
        if (done && Input.anyKeyDown && GameManager.Instance != null) GameManager.Instance.Go(GameManager.MenuScene, false);
        if (footer != null && done) footer.alpha = 0.6f + 0.4f * Mathf.Sin(Time.time * 3f);
    }
}
