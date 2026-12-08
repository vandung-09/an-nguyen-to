using System.Collections;
using UnityEngine;

public class BarrierReveal : MonoBehaviour
{
    public AudioClip stoneRiseSound;
    public AudioClip gateSound;
    public AudioClip sigilJingle;

    public SpriteRenderer barrier;
    public Sprite openSprite;
    public Collider2D block;
    public Transform focus;
    public GameObject[] lightsOn;

    void Start()
    {
        bool all = true;
        foreach (var p in GameManager.Instance.Data.altarsPlaced) all &= p;
        if (all) SetOpen();
    }

    public void Play()
    {
        if (!block.enabled) return;
        StartCoroutine(Run());
    }

    void SetOpen()
    {
        block.enabled = false;
        barrier.sprite = openSprite;
        barrier.color = new Color(1f, 1f, 1f, 0.55f);
        foreach (var g in lightsOn) if (g != null) g.SetActive(true);
    }

    IEnumerator Run()
    {
        var pc = PlayerController.Instance;
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (pc != null) pc.Locked = true;
        yield return new WaitForSeconds(1.2f);
        var old = cam != null ? cam.target : null;
        if (cam != null) cam.target = focus;
        yield return new WaitForSeconds(1.2f);
        foreach (var g in lightsOn) if (g != null) g.SetActive(true);
        Sound.Play(stoneRiseSound, 0.65f);
        float t = 0f;
        var home = barrier.transform.localPosition;
        while (t < 1.6f)
        {
            t += Time.deltaTime;
            barrier.transform.localPosition = home + (Vector3)(Random.insideUnitCircle * 0.06f);
            CameraFollow.Shake(0.05f, 0.1f);
            yield return null;
        }
        barrier.transform.localPosition = home;
        SetOpen();
        Sound.Play(gateSound, 0.75f);
        Sound.PlayJingle(sigilJingle);
        GameManager.Announce("Bốn Ấn đã về chỗ — rào rễ mở lối vào lõi Cây Thế Giới!");
        yield return new WaitForSeconds(2f);
        if (cam != null) cam.target = old != null ? old : (pc != null ? pc.transform : null);
        if (pc != null) pc.Locked = false;
    }
}
