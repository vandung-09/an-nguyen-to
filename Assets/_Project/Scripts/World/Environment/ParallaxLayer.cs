using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("Phần chuyển động của camera mà lớp nền đi theo (0 = đứng yên như khung gần, 0.35 = cảnh xa trôi chậm)")]
    public float follow = 0.3f;
    [Tooltip("Chu kỳ lặp của hoa văn = 2 × bề rộng một tấm")]
    public float period = 20f;

    Transform cam;

    void LateUpdate()
    {
        if (cam == null)
        {
            var c = Camera.main;
            if (c == null) return;
            cam = c.transform;
        }
        var p = transform.position;
        p.x = Mathf.Repeat(cam.position.x * follow, period);
        transform.position = p;
    }
}
