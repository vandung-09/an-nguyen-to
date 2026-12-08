using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    const float QuietStart = 3f;

    static CameraFollow instance;

    public Transform target;
    public Vector2 offset = new Vector2(0f, 1f);
    public float smooth = 8f;

    Camera cam;
    Bounds zone;
    bool hasZone;
    float shakeTime;
    float shakeDuration;
    float shakePower;

    void Awake()
    {
        instance = this;
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (target == null && PlayerController.Instance != null) target = PlayerController.Instance.transform;
        if (target == null) return;
        PickZone();
        transform.position = Clamp(Wanted());
    }

    public static void Shake(float power, float duration)
    {
        if (instance == null || !Settings.ScreenShake || Time.timeSinceLevelLoad < QuietStart) return;
        instance.shakePower = power;
        instance.shakeDuration = duration;
        instance.shakeTime = duration;
    }

    public static void ShakeAt(Vector2 source, float power, float duration)
    {
        if (instance == null) return;
        float halfH = instance.cam.orthographicSize;
        var d = source - (Vector2)instance.transform.position;
        if (Mathf.Abs(d.x) > halfH * instance.cam.aspect || Mathf.Abs(d.y) > halfH + 2f) return;
        Shake(power, duration);
    }

    public static void SetZone(Bounds bounds)
    {
        if (instance == null) return;
        bool first = !instance.hasZone;
        instance.zone = bounds;
        instance.hasZone = true;
        if (first && instance.target != null) instance.transform.position = instance.Clamp(instance.Wanted());
    }

    Vector3 Wanted()
    {
        var p = target.position + (Vector3)offset;
        p.z = -10f;
        return p;
    }

    Vector3 Clamp(Vector3 p)
    {
        if (!hasZone) return p;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        p.x = zone.size.x <= halfW * 2f ? zone.center.x : Mathf.Clamp(p.x, zone.min.x + halfW, zone.max.x - halfW);
        p.y = zone.size.y <= halfH * 2f ? zone.center.y : Mathf.Clamp(p.y, zone.min.y + halfH, zone.max.y - halfH);
        return p;
    }

    CameraZone current;

    public static CameraZone CurrentZone => instance != null ? instance.current : null;

    public static event System.Action<CameraZone> ZoneChanged;

    void PickZone()
    {
        var z = CameraZone.Find((Vector2)target.position + Vector2.up * 0.45f);
        if (z == null || z == current) return;
        current = z;
        SetZone(z.Bounds);
        if (GameManager.Instance != null) GameManager.Instance.MarkVisited(z.roomId);
        ZoneChanged?.Invoke(z);
    }

    void LateUpdate()
    {
        if (target == null) return;
        PickZone();
        var goal = Clamp(Wanted());
        var pos = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            pos += (Vector3)(Random.insideUnitCircle * shakePower * Mathf.Clamp01(shakeTime / shakeDuration));
        }
        transform.position = pos;
    }
}
