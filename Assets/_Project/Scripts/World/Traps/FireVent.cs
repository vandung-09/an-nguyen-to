using System.Collections;
using UnityEngine;

public class FireVent : MonoBehaviour
{
    public AudioClip geyserWarnSound;
    public AudioClip geyserSound;

    public Collider2D damageZone;
    public SpriteAnimator anim;
    public LayerMask playerMask;
    public float startDelay;
    public float telegraph = 0.6f;
    public float active = 1f;
    public float rest = 1.5f;
    public int damage = 1;

    bool firing;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(startDelay);
        while (true)
        {
            anim.Play("warn");
            Sound.PlayAt(geyserWarnSound, transform.position, 0.32f);
            yield return new WaitForSeconds(telegraph);
            anim.Play("fire");
            Sound.PlayAt(geyserSound, transform.position, 0.44f);
            firing = true;
            yield return new WaitForSeconds(active);
            firing = false;
            anim.Play("idle");
            yield return new WaitForSeconds(rest);
        }
    }

    void Update()
    {
        if (!firing) return;
        var hit = Physics2D.OverlapBox(damageZone.bounds.center, damageZone.bounds.size, 0f, playerMask);
        if (hit != null) Hazard.Apply(hit, transform.position, damage);
    }
}
