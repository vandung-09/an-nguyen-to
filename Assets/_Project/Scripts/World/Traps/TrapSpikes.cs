using System.Collections;
using UnityEngine;

public class TrapSpikes : MonoBehaviour
{
    public AudioClip spikesSound;

    public SpriteAnimator[] tiles;
    public BoxCollider2D zone;
    public LayerMask playerMask;
    public float startDelay;
    public float telegraph = 0.6f;
    public float upTime = 0.8f;
    public float rest = 1.5f;
    public int damage = 1;

    bool active;

    IEnumerator Start()
    {
        Play("rest");
        yield return new WaitForSeconds(startDelay);
        while (true)
        {
            Play("warn");
            yield return new WaitForSeconds(telegraph);
            Play("up");
            Sound.PlayAt(spikesSound, transform.position, 0.32f);
            active = true;
            yield return new WaitForSeconds(0.12f);
            Play("hold");
            yield return new WaitForSeconds(Mathf.Max(0f, upTime - 0.12f));
            active = false;
            Play("down");
            yield return new WaitForSeconds(rest);
            Play("rest");
        }
    }

    void Play(string clip)
    {
        foreach (var t in tiles) t.Play(clip, true);
    }

    void Update()
    {
        if (!active) return;
        var hit = Physics2D.OverlapBox(zone.bounds.center, zone.bounds.size, 0f, playerMask);
        if (hit != null) Hazard.Apply(hit, new Vector2(transform.position.x, transform.position.y - 1f), damage);
    }
}
