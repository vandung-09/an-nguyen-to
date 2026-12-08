using UnityEngine;

public class LavaZone : MonoBehaviour
{
    public LavaTide lava;
    void OnTriggerEnter2D(Collider2D other) { if (lava != null) lava.Touch(other); }
    void OnTriggerStay2D(Collider2D other) { if (lava != null) lava.Touch(other); }
}
