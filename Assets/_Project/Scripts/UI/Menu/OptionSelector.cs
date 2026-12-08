using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class OptionSelector : Selectable, ISubmitHandler, IPointerClickHandler
{
    public AudioClip uiSelectSound;

    public TMP_Text valueText;
    public string[] options = { "Tắt", "Bật" };
    public int index;
    public event Action<int> Changed;

    public void SetOptions(string[] values, int current)
    {
        options = values;
        index = Mathf.Clamp(current, 0, values.Length - 1);
        Refresh();
    }

    public void Step(int dir)
    {
        if (options == null || options.Length == 0) return;
        index = (index + dir + options.Length) % options.Length;
        Refresh();
        Sound.Play(uiSelectSound, 0.45f);
        Changed?.Invoke(index);
    }

    void Refresh()
    {
        if (valueText != null && options != null && options.Length > 0) valueText.text = "‹  " + options[index] + "  ›";
    }

    public override void OnMove(AxisEventData e)
    {
        if (e.moveDir == MoveDirection.Left) { Step(-1); return; }
        if (e.moveDir == MoveDirection.Right) { Step(1); return; }
        base.OnMove(e);
    }

    public void OnSubmit(BaseEventData e) => Step(1);

    public void OnPointerClick(PointerEventData e)
    {
        var rt = (RectTransform)transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var p);
        Step(p.x < rt.rect.center.x - rt.rect.width * 0.15f ? -1 : 1);
    }
}
