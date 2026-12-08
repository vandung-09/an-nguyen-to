using TMPro;
using UnityEngine;

public class KeyHints : MonoBehaviour
{
    public CanvasGroup group;
    public TMP_Text[] keys;
    public float idleAlpha = 0.85f;
    public float busyAlpha = 0.25f;

    static readonly string[] KeyboardKeys = { "J", "K", "L", "Q", "M", "Esc" };
    static readonly string[] PadKeys = { "X", "Y", "B", "LB", "Back", "Start" };

    float still;
    bool pad;

    void OnEnable()
    {
        Settings.KeyHintsChanged += Apply;
        Apply();
        SetKeys(false);
    }

    void OnDisable() { Settings.KeyHintsChanged -= Apply; }

    void Apply() { group.gameObject.SetActive(Settings.KeyHints); }

    void SetKeys(bool gamepad)
    {
        pad = gamepad;
        var src = gamepad ? PadKeys : KeyboardKeys;
        for (int i = 0; i < keys.Length && i < src.Length; i++) keys[i].text = src[i];
        if (keys.Length > 2 && keys[2] != null && keys[2].transform.parent != null)
        {
            var holder = keys[2].transform.parent.parent;
            int idx = keys[2].transform.parent.GetSiblingIndex() + 1;
            if (holder != null && idx < holder.childCount)
            {
                var lab = holder.GetChild(idx).GetComponent<TMP_Text>();
                if (lab != null) lab.text = gamepad ? "Lăn" : "Cung";
            }
        }
    }

    void Update()
    {
        if (!group.gameObject.activeSelf) return;
        if (InteractPrompt.UsingGamepad != pad) SetKeys(InteractPrompt.UsingGamepad);
        var p = PlayerController.Instance;
        bool busy = p == null || Mathf.Abs(GameInput.Horizontal) > 0.1f || !p.Grounded || p.IsRolling || p.Stunned
                    || GameInput.Attack || GameInput.Bomb;
        still = busy ? 0f : still + Time.unscaledDeltaTime;
        float target = still > 1.2f ? idleAlpha : busyAlpha;
        group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * (target > group.alpha ? 1.2f : 3f));
    }
}
