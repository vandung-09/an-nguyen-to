using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerController : MonoBehaviour
{
    public AudioClip jumpSound;
    public AudioClip doubleJumpSound;
    public AudioClip landSound;
    public AudioClip rollSound;
    public AudioClip swimSound;
    public AudioClip teleportSound;

    public static PlayerController Instance { get; private set; }

    public Transform visual;
    public Transform groundCheck;
    public LayerMask groundMask;
    public float speed = 6f;
    public float jumpVelocity = 12.5f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.12f;
    public float rollSpeed = 11f;
    public float rollTime = 0.28f;
    public float rollCooldown = 0.5f;
    [Tooltip("Rơi thấp hơn mức này coi như rơi khỏi bản đồ. Đặt thấp hơn đáy phòng sâu nhất")]
    public float killY = -60f;
    public bool spriteFacesRight = true;

    [Tooltip("Có nhảy đôi ngay từ đầu (kiểu Momodora). Tắt thì chỉ mở khi có Ấn Gió")]
    public bool doubleJumpFromStart = true;
    public float doubleJumpVelocity = 12.5f;
    public GameObject jumpDustPrefab;

    [Tooltip("Rơi (tính từ điểm cao nhất) quá bấy nhiêu ô thì bắt đầu mất tim")]
    public float safeFallHeight = 10f;
    [Tooltip("Mỗi bấy nhiêu ô vượt ngưỡng an toàn mất thêm 1 tim (tối đa maxFallDamage)")]
    public float fallDamageStep = 5f;
    public int maxFallDamage = 3;

    public float swimGravity = 0.6f;
    public float swimMaxFall = 2.5f;
    public float swimStroke = 5.5f;
    public float swimSpeedMultiplier = 0.65f;
    public float wadeSpeedMultiplier = 0.7f;
    public float swimDashSpeed = 8.5f;
    public float swimDashTime = 0.32f;
    [Tooltip("Bọt khí khi bơi (emitter không tự sủi, chỉ Burst)")]
    public BubbleEmitter bubbles;

    public bool Locked { get; set; }
    public bool Grounded { get; private set; }
    public bool IsRolling { get; private set; }
    public bool IsTeleporting { get; private set; }
    public bool Stunned => stunTimer > 0f;
    public int Facing { get; private set; } = 1;
    public float MoveMultiplier { get; set; } = 1f;
    public bool Pushing { get; set; }
    public Vector2 LastSafe => lastSafe;
    public bool InWater => waters.Count > 0;
    public bool Swimming { get; private set; }
    public bool Sinking { get; set; }
    public float ExtraTilt { get; set; }
    public float ExtraLift { get; set; }

    static readonly Vector2 spinCenter = new Vector2(0f, 0.45f);

    Rigidbody2D rb;
    BoxCollider2D col;
    SpriteAnimator anim;
    PlayerCombat combat;
    PlayerHealth health;
    float coyoteTimer;
    float bufferTimer;
    float rollTimer;
    float stunTimer;
    float safeTimer;
    float doubleJumpAnimTimer;
    float baseGravity;
    float strokeTimer;
    float bubbleTimer;
    float tilt;
    float fallPeak;
    int airJumpsUsed;
    Vector2 lastSafe;
    readonly List<WaterVolume> waters = new List<WaterVolume>();

    bool CanAirJump => doubleJumpFromStart || (GameManager.Instance != null && GameManager.Instance.Data.sigils[2]);
    int MaxAirJumps => !CanAirJump ? 0 : 1 + (doubleJumpFromStart && GameManager.Instance != null && GameManager.Instance.Data.sigils[2] ? 1 : 0);

    float windX;
    float windTimer;
    public float WindX => windTimer > 0f ? windX : 0f;
    public void AddWind(float vx) { windX = vx; windTimer = 0.12f; }

    float lungeX;
    float lungeTimer;
    public float LungeX => lungeTimer > 0f ? lungeX : 0f;
    public void Lunge(float vx, float time) { lungeX = vx; lungeTimer = time; }

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        combat = GetComponent<PlayerCombat>();
        health = GetComponent<PlayerHealth>();
        anim = visual.GetComponent<SpriteAnimator>();
        baseGravity = rb.gravityScale;
        lastSafe = rb.position;
        fallPeak = rb.position.y;
        if (GetComponent<PlayerFootsteps>() == null) gameObject.AddComponent<PlayerFootsteps>();
    }

    public void EnterWater(WaterVolume w) { if (!waters.Contains(w)) waters.Add(w); }
    public void ExitWater(WaterVolume w) { waters.Remove(w); }

    void UpdateWaterState()
    {
        waters.RemoveAll(w => w == null);
        Swimming = false;
        foreach (var w in waters)
            if (w.deep && transform.position.y + 0.3f < w.Surface) Swimming = true;
        rb.gravityScale = Swimming ? swimGravity : baseGravity;
        if (Swimming)
        {
            var v = rb.linearVelocity;
            if (v.y < -swimMaxFall) v.y = -swimMaxFall;
            rb.linearVelocity = v;
            airJumpsUsed = 0;
        }
    }

    float WaterSurface()
    {
        float s = float.MinValue;
        foreach (var w in waters) if (w.deep) s = Mathf.Max(s, w.Surface);
        return s;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        CheckGround();
        UpdateWaterState();
        TrackFall();
        rollTimer -= Time.deltaTime;
        doubleJumpAnimTimer -= Time.deltaTime;
        strokeTimer -= Time.deltaTime;
        if (stunTimer > 0f) stunTimer -= Time.deltaTime;
        windTimer -= Time.deltaTime;
        lungeTimer -= Time.deltaTime;
        if (transform.position.y < killY) health.Fall(lastSafe);

        if (Locked)
        {
            var frozen = rb.linearVelocity;
            frozen.x = 0f;
            rb.linearVelocity = frozen;
            if (!IsTeleporting) UpdateAnim();
            UpdatePose();
            return;
        }

        if (stunTimer <= 0f && !IsRolling)
        {
            float h = GameInput.Horizontal;
            if (h != 0f && !combat.Busy) Facing = h > 0f ? 1 : -1;
            float water = Swimming ? swimSpeedMultiplier : InWater ? wadeSpeedMultiplier : 1f;
            var v = rb.linearVelocity;
            v.x = h * speed * MoveMultiplier * water + WindX + LungeX;
            rb.linearVelocity = v;
            if (Swimming) HandleSwim();
            else if (!Sinking)
            {
                if (Grounded && GameInput.DropDown && TryDropThrough()) { }
                else HandleJump();
            }

            bool rollPressed = GameInput.Roll;
            if (rollPressed && rollTimer <= 0f && !combat.Busy && !Sinking) StartCoroutine(Swimming ? SwimDash() : Roll());
        }

        ApplyFacing();
        UpdateAnim();
        UpdatePose();
    }

    void CheckGround()
    {
        bool was = Grounded;
        var size = new Vector2(col.size.x * 0.9f, 0.1f);
        var under = Physics2D.OverlapBox(groundCheck.position, size, 0f, groundMask);
        Grounded = rb.linearVelocity.y <= 0.1f && under != null;
        bool stable = under != null && under.GetComponentInParent<PhasePlatform>() == null
            && under.GetComponentInParent<MovingPlatform>() == null && under.GetComponentInParent<CrumbleBlock>() == null
            && under.GetComponentInParent<WaterBud>() == null;
        if (Grounded && !InWater && stable)
        {
            safeTimer += Time.deltaTime;
            if (safeTimer > 0.4f)
            {
                lastSafe = rb.position;
                safeTimer = 0f;
            }
        }
        else
        {
            safeTimer = 0f;
        }
        if (!was && Grounded)
        {
            Sound.Play(landSound, 0.35f);
            Dust(false);
            Landed(fallPeak - rb.position.y);
        }
    }

    void HandleSwim()
    {
        if (!GameInput.JumpDown) return;
        bool headOut = transform.position.y + 0.75f >= WaterSurface();
        var v = rb.linearVelocity;
        v.y = headOut ? jumpVelocity : swimStroke;
        rb.linearVelocity = v;
        Sound.Play(headOut ? jumpSound : swimSound, 0.4f);
        if (!headOut)
        {
            strokeTimer = 0.4f;
            anim.Play("swimstroke", true);
            Bubble(transform.position + new Vector3(0f, 0.2f, 0f), 5, 0.35f);
        }
    }

    void HandleJump()
    {
        if (GameInput.JumpDown) bufferTimer = jumpBuffer;
        else bufferTimer -= Time.deltaTime;

        if (Grounded)
        {
            coyoteTimer = coyoteTime;
            airJumpsUsed = 0;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        if (bufferTimer > 0f)
        {
            if (coyoteTimer > 0f)
            {
                Jump(jumpVelocity, jumpSound);
                Dust(true);
                coyoteTimer = 0f;
                bufferTimer = 0f;
            }
            else if (!Grounded && airJumpsUsed < MaxAirJumps)
            {
                airJumpsUsed++;
                Jump(doubleJumpVelocity, doubleJumpSound);
                doubleJumpAnimTimer = 0.3f;
                anim.Play("jumpdouble", true);
                Dust(false);
                bufferTimer = 0f;
            }
        }
    }

    void Jump(float velocity, AudioClip sound)
    {
        Sound.Play(sound, 0.47f);
        var v = rb.linearVelocity;
        v.y = velocity;
        rb.linearVelocity = v;
        Grounded = false;
    }

    void Dust(bool takeoff)
    {
        if (jumpDustPrefab == null || InWater) return;
        var d = Instantiate(jumpDustPrefab, transform.position, Quaternion.identity);
        var a = d.GetComponentInChildren<SpriteAnimator>();
        if (a != null) a.Play(takeoff ? "takeoff" : "land", true);
    }

    IEnumerator Roll()
    {
        IsRolling = true;
        Sound.Play(rollSound, 0.45f);
        rollTimer = rollTime + rollCooldown;
        health.SetInvulnerable(rollTime);
        int dir = Facing;
        float t = 0f;
        while (t < rollTime)
        {
            t += Time.deltaTime;
            var v = rb.linearVelocity;
            v.x = dir * rollSpeed;
            rb.linearVelocity = v;
            var rot = Quaternion.Euler(0f, 0f, -dir * 360f * Mathf.Clamp01(t / rollTime));
            visual.localRotation = rot;
            visual.localPosition = (Vector3)spinCenter - rot * (Vector3)spinCenter;
            yield return null;
        }
        visual.localRotation = Quaternion.identity;
        visual.localPosition = Vector3.zero;
        IsRolling = false;
    }

    IEnumerator SwimDash()
    {
        IsRolling = true;
        Sound.Play(swimSound, 0.35f);
        rollTimer = swimDashTime + rollCooldown;
        health.SetInvulnerable(swimDashTime);
        int dir = Facing;
        float t = 0f, trail = 0f;
        anim.Play("swimdash", true);
        while (t < swimDashTime && Swimming)
        {
            t += Time.deltaTime;
            trail -= Time.deltaTime;
            float k = 1f - t / swimDashTime;
            rb.linearVelocity = new Vector2(dir * swimDashSpeed * (0.45f + 0.55f * k), rb.linearVelocity.y * 0.5f);
            var rot = Quaternion.Euler(0f, 0f, -dir * 80f);
            tilt = -dir * 80f;
            visual.localRotation = rot;
            visual.localPosition = (Vector3)spinCenter - rot * (Vector3)spinCenter;
            if (trail <= 0f) { trail = 0.05f; Bubble(transform.position + new Vector3(-dir * 0.4f, 0.45f, 0f), 1, 0.15f); }
            yield return null;
        }
        IsRolling = false;
    }

    void Bubble(Vector3 pos, int count, float spread)
    {
        if (bubbles != null) bubbles.Burst(pos, count, spread, WaterSurface() - 0.1f);
    }

    void UpdatePose()
    {
        if (IsTeleporting || (IsRolling && !Swimming)) return;
        float target = 0f;
        Vector3 bob = Vector3.zero;
        float stretch = 0f;
        if (Swimming && !health.Dead && !IsRolling)
        {
            bool moving = Mathf.Abs(rb.linearVelocity.x) > 0.5f;
            if (strokeTimer > 0f) { target = moving ? -Facing * 20f : 0f; stretch = 0.22f * (strokeTimer / 0.4f); }
            else if (moving) target = -Facing * 32f;
            else bob.y = Mathf.Sin(Time.time * 3.2f) * 0.07f;
            bubbleTimer -= Time.deltaTime;
            if (bubbleTimer <= 0f)
            {
                bubbleTimer = moving ? Random.Range(0.25f, 0.45f) : Random.Range(0.8f, 1.4f);
                Bubble(transform.position + new Vector3(Facing * 0.15f, 0.75f, 0f), 1, 0.05f);
            }
        }
        if (!IsRolling) tilt = Mathf.MoveTowardsAngle(tilt, target, (Swimming ? 220f : 600f) * Time.deltaTime);
        var rot = Quaternion.Euler(0f, 0f, tilt + ExtraTilt * Facing);
        visual.localRotation = rot;
        visual.localPosition = (Vector3)spinCenter - rot * (Vector3)spinCenter + bob + Vector3.up * ExtraLift;
        var s = visual.localScale;
        s.y = 1f + stretch;
        s.x = Mathf.Sign(s.x) * (1f - stretch * 0.4f);
        visual.localScale = s;
    }

    void ApplyFacing()
    {
        var s = visual.localScale;
        s.x = Mathf.Abs(s.x) * Facing * (spriteFacesRight ? 1f : -1f);
        visual.localScale = s;
    }

    void UpdateAnim()
    {
        bool pushing = Pushing;
        Pushing = false;
        if (combat.Busy) return;
        if (health.Dead) { anim.Play("death"); return; }
        if (IsRolling) { anim.Play("roll"); return; }
        if (stunTimer > 0f) { anim.Play("hurt"); return; }
        if (Swimming)
        {
            if (strokeTimer > 0f) { anim.Play("swimstroke"); return; }
            anim.Play(Mathf.Abs(rb.linearVelocity.x) > 0.5f ? "swim" : "swimidle");
            return;
        }
        if (!Grounded)
        {
            if (doubleJumpAnimTimer > 0f) { anim.Play("jumpdouble"); return; }
            anim.Play(rb.linearVelocity.y > 0.1f ? "jumpup" : "jumpdown");
            return;
        }
        if (pushing) { anim.Play("push"); return; }
        anim.Play(Mathf.Abs(rb.linearVelocity.x) > 0.1f ? "run" : "idle");
    }

    public void Knockback(Vector2 from, float force, float time)
    {
        float dir = transform.position.x >= from.x ? 1f : -1f;
        rb.linearVelocity = new Vector2(dir * force, force * 0.8f);
        stunTimer = time;
    }

    public void Respawn(Vector2 position)
    {
        fallPeak = position.y;
        transform.position = position;
        rb.position = position;
        rb.linearVelocity = Vector2.zero;
        lastSafe = position;
    }

    bool TryDropThrough()
    {
        var size = new Vector2(col.size.x * 0.9f, 0.12f);
        foreach (var c in Physics2D.OverlapBoxAll(groundCheck.position, size, 0f, groundMask))
        {
            var eff = c.GetComponent<PlatformEffector2D>();
            if (eff == null || !eff.useOneWay || !c.usedByEffector) continue;
            StartCoroutine(DropThrough(c));
            return true;
        }
        return false;
    }

    IEnumerator DropThrough(Collider2D plank)
    {
        Physics2D.IgnoreCollision(col, plank, true);
        var v = rb.linearVelocity;
        v.y = -3f;
        rb.linearVelocity = v;
        Grounded = false;
        coyoteTimer = 0f;
        yield return new WaitForSeconds(0.35f);
        if (plank != null) Physics2D.IgnoreCollision(col, plank, false);
    }

    void TrackFall()
    {
        float y = rb.position.y;
        if (Grounded || InWater || Sinking || IsTeleporting || health.Dead) fallPeak = y;
        else fallPeak = Mathf.Max(fallPeak, y);
    }

    void Landed(float drop)
    {
        if (health.Dead || InWater || IsTeleporting) return;
        if (drop > safeFallHeight * 0.6f) CameraFollow.Shake(Mathf.Clamp(drop * 0.012f, 0.06f, 0.25f), 0.18f);
        if (drop <= safeFallHeight) return;
        int damage = Mathf.Clamp(1 + Mathf.FloorToInt((drop - safeFallHeight) / fallDamageStep), 1, maxFallDamage);
        health.TakeHit(new HitInfo { damage = damage, origin = rb.position, source = HitSource.Fall });
        LastFallDamage = damage;
    }

    public int LastFallDamage { get; private set; }

    public void ResetFall() { fallPeak = rb.position.y; }
    public void RefreshAirJumps() { airJumpsUsed = 0; }

    public void LandStagger(float time)
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        stunTimer = time;
        Dust(true);
    }

    public void TeleportTo(Vector2 target, GameObject fxPrefab)
    {
        if (!IsTeleporting) StartCoroutine(TeleportRoutine(target, fxPrefab));
    }

    IEnumerator TeleportRoutine(Vector2 target, GameObject fxPrefab)
    {
        IsTeleporting = true;
        Locked = true;
        health.SetInvulnerable(1.2f);
        var sr = visual.GetComponent<SpriteRenderer>();
        anim.Play("idle");
        if (fxPrefab != null) Instantiate(fxPrefab, transform.position, Quaternion.identity);
        Sound.Play(teleportSound, 0.6f);
        yield return Squash(1f, 0f, 0.22f, sr);
        Respawn(target);
        yield return new WaitForSeconds(0.08f);
        if (fxPrefab != null) Instantiate(fxPrefab, target, Quaternion.identity);
        yield return Squash(0f, 1f, 0.28f, sr);
        visual.localScale = new Vector3(Facing * (spriteFacesRight ? 1f : -1f), 1f, 1f);
        sr.color = Color.white;
        Locked = false;
        IsTeleporting = false;
    }

    IEnumerator Squash(float from, float to, float time, SpriteRenderer sr)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.Lerp(from, to, Mathf.Clamp01(t / time));
            float sx = Mathf.Lerp(0.3f, 1f, k);
            float sy = Mathf.Lerp(1.8f, 1f, k) * k;
            visual.localScale = new Vector3(Facing * (spriteFacesRight ? 1f : -1f) * sx, Mathf.Max(0.02f, sy), 1f);
            sr.color = new Color(0.6f + 0.4f * k, 0.95f, 1f, Mathf.Clamp01(k * 1.3f));
            yield return null;
        }
    }
}
