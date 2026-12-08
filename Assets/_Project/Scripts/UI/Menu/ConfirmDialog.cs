using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ConfirmDialog : MonoBehaviour
{
    public AudioClip uiSelectSound;
    public AudioClip uiMoveSound;
    public AudioClip noticeSound;

    public GameObject root;
    public TMP_Text message;
    public Button yes;
    public Button no;

    Action onYes;
    Action onNo;
    GameObject returnFocus;

    public bool IsOpen => root.activeSelf;
    public int ClosedFrame { get; private set; } = -1;

    void Awake()
    {
        root.SetActive(false);
        yes.onClick.AddListener(() => Close(true));
        no.onClick.AddListener(() => Close(false));
    }

    public void Show(string text, Action confirmed, Action cancelled = null)
    {
        message.text = text;
        onYes = confirmed;
        onNo = cancelled;
        returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        root.SetActive(true);
        Sound.Play(noticeSound, 0.25f);
        MenuSelectable.Mute = true;
        EventSystem.current?.SetSelectedGameObject(no.gameObject);
        MenuSelectable.Mute = false;
    }

    void Update()
    {
        if (IsOpen && Input.GetButtonDown("Cancel")) Close(false);
    }

    void Close(bool confirmed)
    {
        if (!IsOpen) return;
        root.SetActive(false);
        ClosedFrame = Time.frameCount;
        Sound.Play(confirmed ? uiSelectSound : uiMoveSound, 0.35f);
        if (!confirmed && returnFocus != null)
        {
            MenuSelectable.Mute = true;
            EventSystem.current?.SetSelectedGameObject(returnFocus);
            MenuSelectable.Mute = false;
        }
        var cb = confirmed ? onYes : onNo;
        onYes = onNo = null;
        cb?.Invoke();
    }
}
