using UnityEngine;

public class LevelInfo : MonoBehaviour
{
    public static LevelInfo Current { get; private set; }

    public int levelIndex;
    public string label = "MÀN 1";
    public string levelName = "SUỐI RÊU";
    public string displayName = "Màn 1 · Suối Rêu";
    public string completeTitle = "Dòng suối đã thông";
    public string nextNote = "Hẹn gặp lại ở Màn 2 · Hang Rễ";

    void Awake() { Current = this; }
    void OnDestroy() { if (Current == this) Current = null; }

    public static string Label => Current != null ? Current.label : "MÀN 1";
    public static string Name => Current != null ? Current.levelName : "SUỐI RÊU";
    public static string Display => Current != null ? Current.displayName : "Màn 1 · Suối Rêu";
    public static string CompleteTitle => Current != null ? Current.completeTitle : "Dòng suối đã thông";
    public static string NextNote => Current != null ? Current.nextNote : "Hẹn gặp lại ở Màn 2 · Hang Rễ";
}
