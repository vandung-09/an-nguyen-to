using UnityEngine;

public class Altar : MonoBehaviour
{
    public AudioClip uiErrorSound;
    public AudioClip throwSound;
    public AudioClip sigilJingle;
    public AudioClip noticeSound;

    public int element;
    public SpriteRenderer sr;
    public Sprite emptySprite;
    public Sprite filledSprite;
    [Tooltip("Tia sáng kiểu cũ (đã bỏ, luôn tắt)")]
    public GameObject beam;
    public SpriteRenderer seed;

    const float SigilPixelX = 24f, SigilPixelY = 51.5f;
    const float SigilSize = 0.75f;

    SpriteRenderer glow;

    bool inRange;
    float fly = -1f;
    Vector3 flyFrom;

    void Start()
    {
        if (beam != null) beam.SetActive(false);
        BuildGlow();
        if (seed != null)
        {
            float w = seed.sprite != null ? Mathf.Max(seed.sprite.bounds.size.x, seed.sprite.bounds.size.y) : 1f;
            seed.transform.localScale = Vector3.one * (SigilSize / Mathf.Max(0.01f, w));
            seed.transform.position = SigilPoint();
        }
        Refresh();
    }

    Vector3 PixelToWorld(float px, float pyTop)
    {
        var s = emptySprite;
        float texH = s.texture.height;
        var local = new Vector3((px - s.rect.x - s.pivot.x) / s.pixelsPerUnit, (texH - pyTop - s.rect.y - s.pivot.y) / s.pixelsPerUnit, 0f);
        return sr.transform.TransformPoint(local);
    }

    Vector3 SigilPoint()
    {
        var p = PixelToWorld(SigilPixelX, SigilPixelY);
        if (seed != null && seed.sprite != null) p -= Vector3.Scale(seed.sprite.bounds.center, seed.transform.lossyScale);
        return p;
    }

    void BuildGlow()
    {
        string[] names = { "Water", "Earth", "Wind", "Fire" };
        var data = Resources.Load<TextAsset>("AltarGlow/" + names[element]);
        if (data == null) return;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.LoadImage(data.bytes);
        var go = new GameObject("Glow");
        go.transform.SetParent(sr.transform, false);
        go.transform.position = PixelToWorld(emptySprite.texture.width * 0.5f, emptySprite.texture.height * 0.5f);
        glow = go.AddComponent<SpriteRenderer>();
        glow.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), emptySprite.pixelsPerUnit);
        glow.sortingLayerID = sr.sortingLayerID;
        glow.sortingOrder = sr.sortingOrder + 1;
        var unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (unlit != null) glow.material = new Material(unlit);
        glow.enabled = false;
    }

    void Update()
    {
        if (glow != null && glow.enabled)
        {
            var c = Color.Lerp(Elements.Colors[element], Color.white, 0.15f);
            c.a = 0.9f + 0.1f * Mathf.Sin(Time.time * 1.6f);
            glow.color = c;
        }
        if (fly >= 0f && seed != null)
        {
            fly += Time.deltaTime / 0.8f;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fly));
            var to = SigilPoint();
            seed.transform.position = Vector3.Lerp(flyFrom, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
            if (fly >= 1f) { fly = -1f; Placed(); }
        }
        if (!inRange || Time.timeScale == 0f || !GameInput.Interact) return;
        var data = GameManager.Instance.Data;
        if (data.altarsPlaced[element] || fly >= 0f) return;
        if (!data.sigils[element])
        {
            GameManager.Announce("Cần Ấn " + Elements.Names[element]);
            Sound.Play(uiErrorSound, 0.3f);
            return;
        }
        data.altarsPlaced[element] = true;
        GameManager.Instance.SaveWithIcon();
        InteractPrompt.Hide(transform);
        if (seed != null && PlayerController.Instance != null)
        {
            seed.enabled = true;
            flyFrom = PlayerController.Instance.transform.position + Vector3.up;
            seed.transform.position = flyFrom;
            fly = 0f;
            Sound.Play(throwSound, 0.4f);
        }
        else Placed();
    }

    void Placed()
    {
        Refresh();
        Sound.PlayJingle(sigilJingle);
        CameraFollow.Shake(0.1f, 0.3f);
        int placed = 0;
        foreach (var p in GameManager.Instance.Data.altarsPlaced) if (p) placed++;
        GameManager.Announce("Ấn " + Elements.Names[element] + " đã về bệ  (" + placed + " / 4)");
    }

    void Refresh()
    {
        bool placed = GameManager.Instance.Data.altarsPlaced[element];
        sr.sprite = emptySprite;
        if (glow != null) glow.enabled = placed;
        if (seed != null)
        {
            seed.enabled = placed;
            if (placed) seed.transform.position = SigilPoint();
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = true;
        var data = GameManager.Instance.Data;
        if (!data.altarsPlaced[element]) InteractPrompt.Show(transform, data.sigils[element] ? "Đặt Ấn " + Elements.Names[element] : "Cần Ấn " + Elements.Names[element], 3.6f);
        if (data.altarsFound[element]) return;
        data.altarsFound[element] = true;
        GameManager.Instance.Save();
        int found = 0;
        foreach (var f in data.altarsFound) if (f) found++;
        GameManager.Announce("Tìm thấy Bệ " + Elements.Names[element] + "  (Bệ " + found + " / 4)");
        Sound.Play(noticeSound, 0.25f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
