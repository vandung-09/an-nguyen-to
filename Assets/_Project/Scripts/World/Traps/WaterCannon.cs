using System.Collections;
using UnityEngine;

public class WaterCannon : MonoBehaviour
{
    public AudioClip cannonSound;

    public SpriteRenderer sr;
    public Projectile boltPrefab;
    public Vector2 direction = Vector2.right;
    public Vector2 muzzle = new Vector2(0.7f, 0f);
    public float speed = 6f;
    public float interval = 2.6f;
    public float startDelay;
    public float telegraph = 0.5f;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(startDelay);
        while (true)
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, interval - telegraph));
            float t = 0f;
            while (t < telegraph)
            {
                t += Time.deltaTime;
                sr.color = (int)(t * 14f) % 2 == 0 ? Color.white : new Color(0.6f, 1f, 1f);
                yield return null;
            }
            sr.color = Color.white;
            var pos = (Vector2)transform.position + new Vector2(muzzle.x * Mathf.Sign(direction.x == 0 ? 1 : direction.x), muzzle.y);
            var bolt = Instantiate(boltPrefab, pos, Quaternion.identity);
            bolt.Launch(direction.normalized * speed);
            Sound.PlayAt(cannonSound, transform.position, 0.5f);
        }
    }
}
