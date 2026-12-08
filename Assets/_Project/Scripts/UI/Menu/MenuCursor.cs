using UnityEngine;
using UnityEngine.EventSystems;

public class MenuCursor : MonoBehaviour
{
    public RectTransform cursor;
    public float gap = 26f;
    public float bob = 6f;

    GameObject lastTarget;

    void LateUpdate()
    {
        var es = EventSystem.current;
        var target = es != null ? es.currentSelectedGameObject : null;
        bool show = target != null && target.activeInHierarchy;
        if (cursor.gameObject.activeSelf != show) cursor.gameObject.SetActive(show);
        if (!show) { lastTarget = null; return; }

        var rt = target.transform as RectTransform;
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        var leftMid = (corners[0] + corners[1]) * 0.5f;
        var parent = cursor.parent as RectTransform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, RectTransformUtility.WorldToScreenPoint(null, leftMid), null, out var local);
        var goal = local + new Vector2(-gap + Mathf.Sin(Time.unscaledTime * 6f) * bob, 0f);
        cursor.anchoredPosition = lastTarget == target ? Vector2.Lerp(cursor.anchoredPosition, goal, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime)) : goal;
        lastTarget = target;
    }
}
