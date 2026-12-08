using System.Collections;
using UnityEngine;

public class WindCycle : MonoBehaviour
{
    public AudioClip geyserWarnSound;
    public AudioClip geyserSound;

    public GameObject wind;
    public GameObject warnFx;
    public SpriteRenderer fan;
    public Sprite still;
    public Sprite spin;
    public Transform shakeTarget;
    public bool alwaysOn;
    public float warn = 0.8f;
    public float onTime = 2f;
    public float offTime = 2f;
    public float startDelay;

    public bool Blowing { get; private set; }
    public bool Warning { get; private set; }

    Vector3 shakeHome;

    IEnumerator Start()
    {
        if (shakeTarget != null) shakeHome = shakeTarget.localPosition;
        if (alwaysOn) { Set(true); yield break; }
        Set(false);
        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);
        while (true)
        {
            Warning = true;
            if (warnFx != null) warnFx.SetActive(true);
            Sound.PlayAt(geyserWarnSound, transform.position, 0.22f);
            yield return new WaitForSeconds(warn);
            Warning = false;
            if (warnFx != null) warnFx.SetActive(false);
            Set(true);
            Sound.PlayAt(geyserSound, transform.position, 0.3f);
            yield return new WaitForSeconds(onTime);
            Set(false);
            yield return new WaitForSeconds(offTime);
        }
    }

    void Set(bool on)
    {
        Blowing = on;
        if (wind != null) wind.SetActive(on);
    }

    void Update()
    {
        if (fan != null && spin != null && still != null)
        {
            float rate = Blowing ? 16f : Warning ? 5f : 0f;
            fan.sprite = rate > 0f && (int)(Time.time * rate) % 2 == 0 ? spin : still;
        }
        if (shakeTarget != null)
            shakeTarget.localPosition = shakeHome + (Warning ? (Vector3)(Random.insideUnitCircle * 0.04f) : Vector3.zero);
    }
}
