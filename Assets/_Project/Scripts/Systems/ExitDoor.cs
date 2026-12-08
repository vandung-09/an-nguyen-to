using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExitDoor : MonoBehaviour
{
    public AudioClip uiErrorSound;
    public AudioClip doorSound;

    public int level;
    public string nextScene;
    public SpriteRenderer sr;
    public Sprite closedSprite;
    public Sprite openSprite;
    public SpriteAnimator anim;
    [Tooltip("Hai ô nhỏ trên cửa: sáng lên khi đã có Ấn / Chìa của màn")]
    public SpriteRenderer sigilLamp;
    public SpriteRenderer keyLamp;

    bool inRange;
    bool used;

    static readonly Color Dim = new Color(0.25f, 0.25f, 0.3f, 0.9f);

    void Start()
    {
        bool opened = GameManager.Instance.Data.doorsOpened[level];
        if (anim != null)
        {
            if (opened) { anim.enabled = false; sr.sprite = openSprite; }
            else anim.Play("closed");
        }
        else
        {
            sr.sprite = opened ? openSprite : closedSprite;
        }
    }

    void Update()
    {
        var data = GameManager.Instance.Data;
        bool opened = data.doorsOpened[level];
        if (sigilLamp != null) sigilLamp.color = data.sigils[level] || opened ? Elements.Colors[level] : Dim;
        if (keyLamp != null) keyLamp.color = data.keys[level] || opened ? new Color(1f, 0.9f, 0.4f) : Dim;

        if (!inRange || used || Time.timeScale == 0f || !GameInput.Interact) return;

        if (!opened)
        {
            var missing = new List<string>();
            if (!data.sigils[level]) missing.Add("Ấn " + Elements.Names[level]);
            if (!data.keys[level]) missing.Add("Chìa khóa");
            if (missing.Count > 0)
            {
                GameManager.Announce("Cần " + string.Join(", ", missing));
                Sound.Play(uiErrorSound, 0.3f);
                return;
            }
            data.doorsOpened[level] = true;
            data.keys[level] = false;
        }

        StartCoroutine(OpenAndLeave());
    }

    IEnumerator OpenAndLeave()
    {
        used = true;
        Sound.Play(doorSound, 0.7f);
        GameManager.Instance.Save();
        PlayerController.Instance.Locked = true;
        if (anim != null && anim.Has("open"))
        {
            anim.enabled = true;
            anim.Play("open", true);
            float t = 0f;
            while (!anim.Finished && t < 2f)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            sr.sprite = openSprite;
            yield return new WaitForSeconds(0.5f);
        }
        PlayerController.Instance.Locked = false;
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            InteractPrompt.Hide(transform);
            if (LevelComplete.Instance != null) LevelComplete.Instance.Show(LevelInfo.NextNote);
            used = false;
            yield break;
        }
        GameManager.Instance.Go(nextScene, false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = true;
        if (!used) InteractPrompt.Show(transform, "Mở cửa", 5.6f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
