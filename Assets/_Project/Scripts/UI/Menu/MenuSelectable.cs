using UnityEngine;
using UnityEngine.EventSystems;

public class MenuSelectable : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    public AudioClip uiMoveSound;

    public static bool Mute;

    public void OnPointerEnter(PointerEventData eventData)
    {
        var sel = GetComponent<UnityEngine.UI.Selectable>();
        if (sel != null && sel.IsInteractable() && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!Mute) Sound.Play(uiMoveSound, 0.2f);
    }
}
