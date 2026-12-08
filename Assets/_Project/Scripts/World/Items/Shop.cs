using UnityEngine;

public class Shop : MonoBehaviour
{
    public string prompt = "Bấm E để mua hàng";

    bool inRange;

    void Update()
    {
        if (!inRange || ShopUI.Instance == null || ShopUI.IsOpen) return;
        if (Time.timeScale == 0f || ShopUI.ClosedFrame == Time.frameCount) return;
        if (GameInput.Interact) ShopUI.Instance.Open();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = true;
        InteractPrompt.Show(transform, "Mua hàng", 2.1f);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inRange = false;
        InteractPrompt.Hide(transform);
    }
}
