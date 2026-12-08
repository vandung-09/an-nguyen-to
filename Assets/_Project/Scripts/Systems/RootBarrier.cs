using System.Collections;
using UnityEngine;

public class RootBarrier : MonoBehaviour
{
    public Collider2D block;
    public SpriteRenderer sr;

    public void Open()
    {
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        block.enabled = false;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime;
            var c = sr.color;
            c.a = 1f - Mathf.Clamp01(t);
            sr.color = c;
            yield return null;
        }
        sr.enabled = false;
    }
}
