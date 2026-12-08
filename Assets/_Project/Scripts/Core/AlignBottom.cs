using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class AlignBottom : MonoBehaviour
{
    public bool flip;
    public float baseY;

    SpriteRenderer sr;

    void LateUpdate()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr.sprite == null) return;
        float s = Mathf.Abs(transform.localScale.y);
        var p = transform.localPosition;
        p.y = flip ? baseY - sr.sprite.bounds.max.y * s : baseY - sr.sprite.bounds.min.y * s;
        transform.localPosition = p;
    }
}
