using UnityEngine;

public class FireBar : MonoBehaviour
{
    public Transform arm;
    public float speed = 90f;
    public float startAngle;

    void Start() { arm.localRotation = Quaternion.Euler(0f, 0f, startAngle); }

    void Update() { arm.Rotate(0f, 0f, speed * Time.deltaTime); }
}
