using TMPro;
using UnityEngine;

public class AltarHud : MonoBehaviour
{
    public TMP_Text label;

    void Update()
    {
        var data = GameManager.Instance.Data;
        int found = 0;
        int placed = 0;
        for (int i = 0; i < 4; i++)
        {
            if (data.altarsFound[i]) found++;
            if (data.altarsPlaced[i]) placed++;
        }
        label.text = "Bệ " + found + "/4   Ấn " + placed + "/4";
    }
}
