using System;
using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    public AudioClip potionPickSound;
    public AudioClip uiErrorSound;
    public AudioClip drinkSound;
    public AudioClip hurtSound;
    public AudioClip deathSound;

    public static event Action Changed;
    public static event Action Hurt;
    public static event Action Died;

    public float invulnerableAfterHit = 1f;
    public float knockbackForce = 7f;
    public float stunTime = 0.25f;
    public int potionHeal = 2;
    public float drinkTime = 0.7f;
    public SpriteRenderer sprite;

    PlayerController controller;
    float invulnerableUntil;
    bool drinking;
    bool forceKill;


    public int Current { get; private set; }
    public int Max => GameManager.Instance.Data.MaxHp;
    public bool Dead { get; private set; }
    public bool Invulnerable => Time.time < invulnerableUntil;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        if (GetComponent<WaterShield>() == null) gameObject.AddComponent<WaterShield>();
    }

    void Start()
    {
        Current = Max;
        Changed?.Invoke();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (Dead || drinking || controller.Locked) return;
        var data = GameManager.Instance.Data;
        if (GameInput.Potion)
        {
            if (data.potions <= 0) { GameManager.Announce("Hết thuốc"); Sound.Play(uiErrorSound, 0.3f); }
            else if (Current >= Max) GameManager.Announce("Tim đã đầy");
            else StartCoroutine(Drink());
        }
    }

    IEnumerator Drink()
    {
        drinking = true;
        controller.Locked = true;
        Sound.Play(drinkSound, 0.6f);
        bool interrupted = true;
        yield return PotionFx.Drink(controller, this, Mathf.Max(drinkTime, 0.7f), ok => interrupted = !ok);
        if (!Dead) controller.Locked = false;
        if (!interrupted)
        {
            GameManager.Instance.Data.potions--;
            int before = Current;
            Heal(potionHeal);
            PotionFx.HealBurst(controller, Current - before);
            Sound.Play(potionPickSound, 0.5f);
        }
        drinking = false;
    }

    public void Heal(int amount)
    {
        Current = Mathf.Min(Max, Current + amount);
        Changed?.Invoke();
    }

    public void RefreshMax()
    {
        Current = Max;
        Changed?.Invoke();
    }

    public void SetInvulnerable(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    public void TakeHit(HitInfo hit)
    {
        if (Dead || Invulnerable) return;
        if (!forceKill && hit.source != HitSource.Fall && hit.damage > 0)
        {
            var shield = GetComponent<WaterShield>();
            if (shield != null && shield.TryBlock()) return;
        }
        Current = Mathf.Max(0, Current - hit.damage);
        Sound.Play(hurtSound, 0.65f);
        Changed?.Invoke();
        Hurt?.Invoke();
        HitStop.Do(0.05f);
        CameraFollow.Shake(0.12f, 0.2f);

        if (Current == 0)
        {
            Dead = true;
            Sound.Play(deathSound, 0.7f);
            Died?.Invoke();
            controller.Locked = true;
            GameManager.Instance.PlayerDied();
            return;
        }

        if (hit.source == HitSource.Fall) controller.LandStagger(0.45f);
        else controller.Knockback(hit.origin, knockbackForce, stunTime);
        SetInvulnerable(invulnerableAfterHit);
        StartCoroutine(Blink());
    }

    public void Kill(Vector2 origin)
    {
        if (Dead) return;
        invulnerableUntil = 0f;
        forceKill = true;
        TakeHit(new HitInfo { damage = Current, origin = origin, source = HitSource.Enemy });
        forceKill = false;
    }

    public void Fall(Vector2 safePosition)
    {
        controller.Respawn(safePosition);
        TakeHit(new HitInfo { damage = 1, origin = safePosition, source = HitSource.Enemy });
    }

    IEnumerator Blink()
    {
        while (Invulnerable)
        {
            sprite.enabled = !sprite.enabled;
            yield return new WaitForSeconds(0.08f);
        }
        sprite.enabled = true;
    }
}
