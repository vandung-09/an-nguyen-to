using UnityEngine;

public class MapMarker : MonoBehaviour
{
    public enum Kind { Checkpoint, Shop, Exit, Boss, Chest }

    public Kind kind;

    public bool Done
    {
        get
        {
            if (kind == Kind.Chest) { var c = GetComponent<LootContainer>(); return c != null && c.IsOpened; }
            if (kind == Kind.Boss) return GameManager.Instance != null && GameManager.Instance.Data.bosses[0];
            return false;
        }
    }
}
