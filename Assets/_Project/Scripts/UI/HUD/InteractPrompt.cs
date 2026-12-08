using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractPrompt : MonoBehaviour
{
    static InteractPrompt instance;

    public RectTransform root;
    public CanvasGroup group;
    public TMP_Text keyText;
    public TMP_Text actionText;

    Transform target;
    float height = 2f;
    float alpha;

    public static bool UsingGamepad { get; private set; }

    const float Gap = 10f;
    const float Pad = 16f;

    RectTransform keyBox, actionBox;
    string laidOut;

    void Awake()
    {
        instance = this;
        group.alpha = 0f;
        keyBox = keyText.transform.parent as RectTransform;
        actionBox = actionText.transform.parent as RectTransform;
        foreach (var lg in root.GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>(true)) lg.enabled = false;
        foreach (var f in root.GetComponentsInChildren<ContentSizeFitter>(true)) f.enabled = false;
    }

    void Layout()
    {
        string key = keyText.text;
        laidOut = key + "|" + actionText.text;
        float kw = Mathf.Max(64f, keyText.GetPreferredValues(key).x + 28f);
        float aw = actionText.GetPreferredValues(actionText.text).x + Pad * 2f;
        float total = kw + Gap + aw;
        Place(keyBox, -total * 0.5f + kw * 0.5f, kw, keyBox.sizeDelta.y);
        Place(actionBox, -total * 0.5f + kw + Gap + aw * 0.5f, aw, actionBox.sizeDelta.y);
        keyText.rectTransform.sizeDelta = new Vector2(kw, keyText.rectTransform.sizeDelta.y);
        keyText.rectTransform.anchoredPosition = new Vector2(0f, keyText.rectTransform.anchoredPosition.y);
        actionText.rectTransform.anchorMin = actionText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        actionText.rectTransform.anchoredPosition = Vector2.zero;
        actionText.rectTransform.sizeDelta = new Vector2(aw - Pad, actionBox.sizeDelta.y);
        actionText.alignment = TextAlignmentOptions.Center;
        root.sizeDelta = new Vector2(total, root.sizeDelta.y);
    }

    static void Place(RectTransform rt, float x, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(w, h);
    }

    public static void Show(Transform t, string action, float height = 2f)
    {
        if (instance == null || t == null) return;
        instance.target = t;
        instance.height = height;
        instance.actionText.text = action;
    }

    public static void Hide(Transform t)
    {
        if (instance != null && instance.target == t) instance.target = null;
    }

    void LateUpdate()
    {
        for (int b = 0; b < 10; b++)
            if (Input.GetKeyDown(KeyCode.JoystickButton0 + b)) UsingGamepad = true;
        if (Input.anyKeyDown && !Input.GetKeyDown(KeyCode.JoystickButton0) && Input.inputString.Length > 0) UsingGamepad = false;
        keyText.text = UsingGamepad ? "RB" : GameInput.InteractLabel;
        if (laidOut != keyText.text + "|" + actionText.text) Layout();

        bool show = target != null && target.gameObject.activeInHierarchy && Time.timeScale > 0f
                    && !ShopUI.IsOpen && !MapScreen.IsOpen && PlayerController.Instance != null && !PlayerController.Instance.Locked;
        alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        group.alpha = alpha;
        if (target == null || Camera.main == null) return;
        var screen = Camera.main.WorldToScreenPoint(target.position + Vector3.up * height);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)root.parent, screen, null, out var local);
        root.anchoredPosition = local + Vector2.up * (Mathf.Sin(Time.unscaledTime * 4f) * 4f + (1f - alpha) * -12f);
    }
}
