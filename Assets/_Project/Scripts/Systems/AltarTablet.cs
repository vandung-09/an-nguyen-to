using UnityEngine;

public class AltarTablet : MonoBehaviour
{
    public SpriteRenderer[] cradles;
    public Sprite emptySprite;
    public Sprite fullSprite;

    void Update()
    {
        if (cradles == null) return;
        var d = GameManager.Instance.Data;
        for (int i = 0; i < cradles.Length && i < 4; i++)
        {
            if (cradles[i] == null) continue;
            bool on = d.altarsPlaced[i];
            cradles[i].sprite = on ? fullSprite : emptySprite;
            cradles[i].color = on ? Color.Lerp(Color.white, Elements.Colors[i], 0.5f + 0.15f * Mathf.Sin(Time.time * 3f + i)) : new Color(0.6f, 0.55f, 0.6f);
        }
    }
}
