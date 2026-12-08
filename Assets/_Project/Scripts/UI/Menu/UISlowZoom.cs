using UnityEngine;
using UnityEngine.UI;

public class UISlowZoom : MonoBehaviour
{
    public float amount = 0.04f;
    public float period = 24f;

    void Update()
    {
        float k = (Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / period) + 1f) * 0.5f;
        transform.localScale = Vector3.one * (1f + amount * k);
    }
}
