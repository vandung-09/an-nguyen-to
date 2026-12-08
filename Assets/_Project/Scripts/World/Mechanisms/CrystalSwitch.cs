using UnityEngine;

public class CrystalSwitch : MonoBehaviour, IDamageable
{
    public AudioClip keySound;

    public SwitchGroup group;
    public SpriteRenderer sr;
    public Sprite litSprite;

    bool lit;
    public bool Lit => lit;

    public void TakeHit(HitInfo hit)
    {
        if (lit || !(hit.source == HitSource.Water || hit.explosive)) return;
        lit = true;
        sr.sprite = litSprite;
        sr.color = Color.white;
        Sound.Play(keySound, 0.6f);
        group.Add();
        if (group.Count < group.required) GameManager.Announce("Pha lê sáng: " + group.Count + " / " + group.required);
    }
}
