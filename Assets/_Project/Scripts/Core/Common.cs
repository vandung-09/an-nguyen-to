using System.Collections;
using UnityEngine;

public static class GameInput
{
    public static float Horizontal => Time.time < simHUntil ? simH : Input.GetAxisRaw("Horizontal");

    public static bool JumpDown => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0) || Time.frameCount == simJumpFrame;
    public static bool JumpUp => Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.JoystickButton0);
    public static bool Attack => Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.JoystickButton2) || Time.frameCount == simAttackFrame;
    public static bool Heavy => Input.GetKeyDown(KeyCode.I) || Time.frameCount == simHeavyFrame;
    static int simAttackFrame = -1, simHeavyFrame = -1;
    public static void SimulateAttack() { simAttackFrame = Time.frameCount + 1; }
    public static void SimulateHeavy() { simHeavyFrame = Time.frameCount + 1; }
    public static bool Bomb => Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.JoystickButton3) || Time.frameCount == simBombFrame;
    public static bool Roll => Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.JoystickButton1);
    public static bool Bow => Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.JoystickButton9);
    public static bool Interact => Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton5) || Time.frameCount == simInteractFrame;

    static int simInteractFrame = -1;
    public static void SimulateInteract() { simInteractFrame = Time.frameCount + 1; }
    static int simBombFrame = -1;
    static int simJumpFrame = -1;
    static float simH, simHUntil = -1f;
    public static void SimulateJump() { simJumpFrame = Time.frameCount + 1; }
    public static void SimulateHorizontal(float value, float seconds) { simH = value; simHUntil = Time.time + seconds; }
    public static void SimulateBomb() { simBombFrame = Time.frameCount + 1; }
    public static bool DropDown => Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Time.frameCount == simDropFrame;
    static int simDropFrame = -1;
    public static void SimulateDrop() { simDropFrame = Time.frameCount + 1; }
    public static bool Potion => Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton4) || Time.frameCount == simPotionFrame;
    static int simPotionFrame = -1;
    public static void SimulatePotion() { simPotionFrame = Time.frameCount + 1; }
    public static bool Pause => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7);
    public static bool Map => Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.JoystickButton6);
    public static bool Cancel => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);

    public const string InteractLabel = "E";
}

public enum HitSource { Enemy, Sword, Heavy, Water, Fall, Arrow }

public struct HitInfo
{
    public int damage;
    public Vector2 origin;
    public HitSource source;
    public bool fire;
    public bool explosive;
    public bool dot;
    public float knockBonus;
}

public interface IDamageable
{
    void TakeHit(HitInfo hit);
}

public static class HitStop
{
    static bool running;

    public static void Do(float duration)
    {
        if (running || GameManager.Instance == null || GameManager.Instance.Paused) return;
        GameManager.Instance.StartCoroutine(Run(duration));
    }

    static IEnumerator Run(float duration)
    {
        running = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duration);
        if (!GameManager.Instance.Paused) Time.timeScale = 1f;
        running = false;
    }
}
