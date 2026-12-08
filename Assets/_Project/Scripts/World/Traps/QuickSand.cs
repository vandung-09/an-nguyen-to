using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class QuickSand : MonoBehaviour
{
    public AudioClip crumbleSound;
    public AudioClip landSound;

    public float sinkSpeed = 0.75f;
    public float struggleVelocity = 4.6f;
    public float maxSideSpeed = 2.2f;
    public float deathDepth = 1.6f;
    [Tooltip("Cát lún chết người: rơi vào là bị nuốt (lún nhanh rồi gục ngã)")]
    public bool lethal;
    public float lethalDelay = 0.6f;
    float sunkFor;
    public BubbleEmitter dust;

    BoxCollider2D zone;
    PlayerController player;
    Rigidbody2D prb;

    float Surface => zone.bounds.max.y;

    void Awake() { zone = GetComponent<BoxCollider2D>(); }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        player = other.GetComponentInParent<PlayerController>();
        prb = player.GetComponent<Rigidbody2D>();
        sunkFor = 0f;
        Sound.PlayAt(crumbleSound, player.transform.position, 0.3f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || player == null) return;
        player.Sinking = false;
        player = null;
    }

    void Update()
    {
        if (player == null) return;
        float depth = Surface - player.transform.position.y;
        player.Sinking = depth > 0.05f;
        if (!player.Sinking) return;
        if (lethal)
        {
            sunkFor += Time.deltaTime;
            if (sunkFor >= lethalDelay && !player.GetComponent<PlayerHealth>().Dead)
            {
                player.GetComponent<PlayerHealth>().Kill(player.transform.position);
                player.Sinking = false;
                player = null;
            }
            return;
        }
        if (depth > deathDepth)
        {
            player.Sinking = false;
            player.GetComponent<PlayerHealth>().Fall(player.LastSafe);
            player = null;
            return;
        }
        if (GameInput.JumpDown && !player.Locked)
        {
            var v = prb.linearVelocity;
            v.y = struggleVelocity;
            prb.linearVelocity = v;
            Sound.PlayAt(landSound, player.transform.position, 0.18f);
            if (dust != null) dust.Burst(player.transform.position + Vector3.up * 0.2f, 3, 0.3f, Surface + 0.3f);
        }
    }

    void FixedUpdate()
    {
        if (player == null || !player.Sinking) return;
        var v = prb.linearVelocity;
        if (v.y < -sinkSpeed) v.y = -sinkSpeed;
        v.x = Mathf.Clamp(v.x, -maxSideSpeed, maxSideSpeed);
        prb.linearVelocity = v;
    }
}
