using UnityEngine;

public class FxOnce : MonoBehaviour
{
    public SpriteAnimator anim;
    public string clip = "play";
    public float maxLife = 2f;

    float age;

    void Start()
    {
        if (anim != null) anim.Play(clip, true);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= maxLife || (anim != null && anim.Finished)) Destroy(gameObject);
    }
}
