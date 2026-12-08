using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FinaleSequence : MonoBehaviour
{
    public AudioClip bossRoarSound;
    public AudioClip keySound;
    public AudioClip victoryJingle;
    public AudioClip waterBurstSound;

    public SpriteRenderer treeCorrupt;
    public SpriteRenderer treeRestored;
    public SpriteRenderer heart;
    public Sprite heartOpen;
    public Transform focus;
    public Sprite[] burstFrames;
    public Light2D globalLight;
    public Light2D treeLight;
    public SpriteRenderer[] backgrounds;
    [Tooltip("Màu của từng lớp nền sau khi hồi sinh (cùng thứ tự backgrounds); thiếu thì dùng màu trắng = màu gốc của tranh")]
    public Color[] restoredColors;
    public BubbleEmitter[] leaves;
    public GameObject[] beams;
    public StoryPlayer epilogue;
    public string creditsScene = "Ending";
    public float zoomOutSize = 10.5f;

    public bool Done { get; private set; }

    Color[] corruptColors;

    Color RestoredColor(int i) => restoredColors != null && i < restoredColors.Length ? restoredColors[i] : Color.white;

    void Start()
    {
        corruptColors = new Color[backgrounds.Length];
        for (int i = 0; i < backgrounds.Length; i++) corruptColors[i] = backgrounds[i] != null ? backgrounds[i].color : Color.white;
        if (GameManager.Instance.Data.finalBossDefeated) Restored();
        else
        {
            treeRestored.color = new Color(1f, 1f, 1f, 0f);
            foreach (var l in leaves) if (l != null) l.enabled = false;
        }
    }

    void Restored()
    {
        treeCorrupt.color = new Color(1f, 1f, 1f, 0f);
        treeRestored.color = Color.white;
        if (heart != null) heart.enabled = false;
        for (int i = 0; i < backgrounds.Length; i++) if (backgrounds[i] != null) backgrounds[i].color = RestoredColor(i);
        foreach (var l in leaves) if (l != null) l.enabled = true;
        if (treeLight != null) { treeLight.color = new Color(1f, 0.9f, 0.55f); treeLight.intensity = 1.2f; }
    }

    public void Run() => StartCoroutine(Sequence());

    IEnumerator Sequence()
    {
        var pc = PlayerController.Instance;
        if (pc != null)
        {
            pc.Locked = true;
            pc.GetComponent<PlayerHealth>().SetInvulnerable(60f);
        }
        Sound.StopMusic();
        yield return new WaitForSeconds(2.2f);
        var cam = Camera.main.GetComponent<CameraFollow>();
        cam.target = focus;
        float size0 = Camera.main.orthographicSize;
        float z = 0f;
        while (z < 1.5f)
        {
            z += Time.deltaTime;
            Camera.main.orthographicSize = Mathf.Lerp(size0, zoomOutSize, Mathf.SmoothStep(0f, 1f, z / 1.5f));
            yield return null;
        }

        Sound.Play(bossRoarSound, 0.32f);
        float t = 0f;
        var hs = heart.transform.localScale;
        while (t < 3f)
        {
            t += Time.deltaTime;
            float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.Lerp(2f, 7f, t / 3f))), 6f);
            heart.transform.localScale = hs * (1f + 0.18f * beat * (0.4f + t / 3f));
            if (treeLight != null) treeLight.intensity = Mathf.Lerp(0.4f, 2.2f, t / 3f) * (0.7f + 0.3f * beat);
            if (beat > 0.95f) CameraFollow.Shake(0.05f, 0.1f);
            yield return null;
        }
        heart.transform.localScale = hs;
        heart.sprite = heartOpen;

        foreach (var b in beams) { if (b != null) b.SetActive(true); Sound.Play(keySound, 0.42f); yield return new WaitForSeconds(0.35f); }
        yield return new WaitForSeconds(0.5f);

        Sound.PlayJingle(victoryJingle);
        var gFrom = globalLight != null ? globalLight.color : Color.white;
        float gIntFrom = globalLight != null ? globalLight.intensity : 1f;
        for (int i = 0; i < 4; i++) StartCoroutine(Burst(i * 0.55f));
        t = 0f;
        foreach (var l in leaves) if (l != null) l.enabled = true;
        while (t < 4f)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 4f);
            treeCorrupt.color = new Color(1f, 1f, 1f, 1f - k);
            treeRestored.color = new Color(1f, 1f, 1f, k);
            heart.color = new Color(1f, 1f, 1f, 1f - k);
            for (int i = 0; i < backgrounds.Length; i++)
                if (backgrounds[i] != null) backgrounds[i].color = Color.Lerp(corruptColors[i], RestoredColor(i), k);
            if (globalLight != null)
            {
                globalLight.color = Color.Lerp(gFrom, new Color(1f, 0.96f, 0.86f), k);
                globalLight.intensity = Mathf.Lerp(gIntFrom, 1.05f, k);
            }
            if (treeLight != null) treeLight.color = Color.Lerp(new Color(1f, 0.4f, 0.8f), new Color(1f, 0.9f, 0.55f), k);
            yield return null;
        }
        heart.enabled = false;
        yield return new WaitForSeconds(2f);

        if (epilogue != null)
        {
            epilogue.Play();
            while (!epilogue.Finished) yield return null;
        }
        Done = true;
        GameManager.Instance.SaveWithIcon();
        GameManager.Instance.Go(creditsScene, false);
    }

    IEnumerator Burst(float delay)
    {
        yield return new WaitForSeconds(delay);
        var g = new GameObject("RestorationBurst");
        g.transform.position = heart.transform.position;
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Effects";
        sr.sortingOrder = 30;
        CameraFollow.Shake(0.18f, 0.4f);
        Sound.Play(waterBurstSound, 0.68f);
        float t = 0f;
        while (t < 1.6f)
        {
            t += Time.deltaTime;
            float k = t / 1.6f;
            sr.sprite = burstFrames[Mathf.Min(burstFrames.Length - 1, (int)(k * burstFrames.Length))];
            g.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 9f, k);
            sr.color = new Color(1f, 1f, 1f, 1f - k);
            yield return null;
        }
        Destroy(g);
    }
}
