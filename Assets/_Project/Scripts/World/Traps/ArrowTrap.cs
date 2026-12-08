using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ArrowTrap : MonoBehaviour
{
    public AudioClip leverSound;
    public AudioClip throwSound;

    public SpriteRenderer plate;
    public Sprite plateUp;
    public Sprite plateDown;
    public Transform[] muzzles;
    public Vector2 direction = Vector2.left;
    public Projectile arrowPrefab;
    public float delay = 0.35f;
    public float speed = 12f;
    public float rearm = 1.1f;

    float readyAt;
    int inside;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inside++;
        plate.sprite = plateDown;
        if (Time.time >= readyAt) StartCoroutine(Fire());
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inside = Mathf.Max(0, inside - 1);
        if (inside == 0) plate.sprite = plateUp;
    }

    IEnumerator Fire()
    {
        readyAt = Time.time + delay + rearm;
        Sound.PlayAt(leverSound, plate.transform.position, 0.48f);
        yield return new WaitForSeconds(delay);
        foreach (var m in muzzles)
        {
            if (m == null) continue;
            var a = Instantiate(arrowPrefab, m.position, Quaternion.identity);
            a.Launch(direction.normalized * speed);
        }
        Sound.PlayAt(throwSound, muzzles.Length > 0 && muzzles[0] != null ? muzzles[0].position : transform.position, 0.4f);
    }
}
