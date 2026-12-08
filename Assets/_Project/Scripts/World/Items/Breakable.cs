using System.Collections;
using UnityEngine;

public class Breakable : MonoBehaviour, IDamageable
{
    public AudioClip hitSound;
    public AudioClip wallBreakSound;

    public HitSource requiredSource = HitSource.Heavy;
    public bool requiresFire;
    [Tooltip("Vách nứt bí mật kiểu Momodora: đòn nào cũng phá được (chém, bom)")]
    public bool anySource;
    public int hp = 1;
    public GameObject debrisPrefab;
    public string revealText;

    string id;
    bool told;
    Vector3 home;
    Color[] baseColors;

    void Start()
    {
        home = transform.position;
        id = GameManager.IdFor(transform);
        if (GameManager.Instance.IsCollected(id)) Destroy(gameObject);
    }

    IEnumerator Wobble()
    {
        var srs = GetComponentsInChildren<SpriteRenderer>();
        if (baseColors == null || baseColors.Length != srs.Length)
        {
            baseColors = new Color[srs.Length];
            for (int i = 0; i < srs.Length; i++) baseColors[i] = srs[i].color;
        }
        var cols = baseColors;
        Vector3 basePos = home;
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            float k = 1f - t / 0.25f;
            transform.position = basePos + new Vector3(Mathf.Sin(t * 90f) * 0.08f * k, 0f, 0f);
            for (int i = 0; i < srs.Length; i++) srs[i].color = Color.Lerp(cols[i], Color.white, 0.6f * k);
            yield return null;
        }
        transform.position = basePos;
        for (int i = 0; i < srs.Length; i++) srs[i].color = cols[i];
    }

    public void TakeHit(HitInfo hit)
    {
        bool allowed = anySource ? hit.source != HitSource.Enemy : requiresFire ? hit.fire : (hit.source == requiredSource || (requiredSource == HitSource.Heavy && hit.source == HitSource.Sword && GameManager.Instance.Data.sigils[1]));
        if (!allowed) return;
        hp--;
        Sound.Play(hitSound, 0.48f);
        CameraFollow.Shake(0.06f, 0.12f);
        if (hp > 0)
        {
            if (anySource)
            {
                StopAllCoroutines();
                StartCoroutine(Wobble());
                if (!told || hp == 1)
                    GameManager.Announce(hp == 1 ? "Tường sắp vỡ! Đánh thêm 1 lần nữa" : "TƯỜNG NỨT — phá được! Chém hoặc ném bom thêm " + hp + " lần nữa");
                told = true;
            }
            return;
        }
        Sound.Play(wallBreakSound, 0.7f);
        if (!string.IsNullOrEmpty(revealText)) GameManager.Announce(revealText);
        GameManager.Instance.Collect(id);
        if (debrisPrefab != null) Instantiate(debrisPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
