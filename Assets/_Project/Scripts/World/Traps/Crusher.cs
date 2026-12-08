using System.Collections;
using UnityEngine;

public class Crusher : MonoBehaviour
{
    public AudioClip crusherWarnSound;
    public AudioClip crusherSound;

    public Transform block;
    public SpriteRenderer chain;
    public BoxCollider2D hitBox;
    public LayerMask playerMask;
    public float dropDistance = 4f;
    public float startDelay;
    public float restTop = 1.6f;
    public float telegraph = 0.5f;
    public float fallSpeed = 20f;
    public float stayBottom = 0.6f;
    public float riseSpeed = 2.5f;
    public int damage = 1;

    Vector3 top;
    bool deadly;

    IEnumerator Start()
    {
        top = block.localPosition;
        UpdateChain();
        yield return new WaitForSeconds(startDelay);
        while (true)
        {
            yield return new WaitForSeconds(restTop);
            Sound.PlayAt(crusherWarnSound, block.position, 0.3f);
            float t = 0f;
            while (t < telegraph)
            {
                t += Time.deltaTime;
                block.localPosition = top + (Vector3)(Random.insideUnitCircle * 0.05f);
                yield return null;
            }
            block.localPosition = top;
            deadly = true;
            var bottom = top + Vector3.down * dropDistance;
            while (block.localPosition.y > bottom.y)
            {
                block.localPosition = Vector3.MoveTowards(block.localPosition, bottom, fallSpeed * Time.deltaTime);
                UpdateChain();
                yield return null;
            }
            CameraFollow.ShakeAt(block.position, 0.12f, 0.2f);
            Sound.PlayAt(crusherSound, block.position, 1f);
            yield return new WaitForSeconds(0.15f);
            deadly = false;
            yield return new WaitForSeconds(stayBottom);
            while (block.localPosition.y < top.y)
            {
                block.localPosition = Vector3.MoveTowards(block.localPosition, top, riseSpeed * Time.deltaTime);
                UpdateChain();
                yield return null;
            }
        }
    }

    void UpdateChain()
    {
        if (chain == null) return;
        float len = transform.position.y - block.position.y + 0.2f;
        chain.transform.localPosition = new Vector3(0f, -len * 0.5f + 0.1f, 0f);
        chain.transform.localScale = new Vector3(1.2f, Mathf.Max(0.1f, len) / 0.25f, 1f);
    }

    void Update()
    {
        if (!deadly) return;
        var b = hitBox.bounds;
        var hit = Physics2D.OverlapBox(b.center, b.size, 0f, playerMask);
        if (hit != null) Hazard.Apply(hit, b.center + Vector3.up, damage);
        foreach (var c in Physics2D.OverlapBoxAll(b.center, b.size, 0f))
        {
            var pb = c.GetComponent<PushBlock>();
            if (pb != null) pb.Shatter();
        }
    }
}
