using UnityEngine;

public class BackdropLayer : MonoBehaviour
{
    public float drift = 0.3f;
    public float offsetY;
    public float anchorX;

    Transform cam;

    void LateUpdate()
    {
        if (cam == null)
        {
            if (Camera.main == null) return;
            cam = Camera.main.transform;
        }
        var c = cam.position;
        transform.position = new Vector3(anchorX + (c.x - anchorX) * (1f - drift), c.y + offsetY, transform.position.z);
    }
}
