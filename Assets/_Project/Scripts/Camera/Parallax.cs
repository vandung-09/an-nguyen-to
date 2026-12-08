using UnityEngine;

public class Parallax : MonoBehaviour
{
    public float factor = 0.5f;
    public float factorY = -1f;

    Transform cam;
    Vector3 last;

    void Start()
    {
        cam = Camera.main.transform;
        last = cam.position;
    }

    void LateUpdate()
    {
        var delta = cam.position - last;
        float fy = factorY < 0f ? factor : factorY;
        transform.position += new Vector3(delta.x * factor, delta.y * fy, 0f);
        last = cam.position;
    }
}
