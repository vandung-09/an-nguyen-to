using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class CameraZone : MonoBehaviour
{
    public static readonly List<CameraZone> All = new List<CameraZone>();

    [Tooltip("Nhạc nền của phòng (tên trong AudioLibrary). Để trống = nhạc mặc định, \"-\" = im lặng")]
    public string music;
    [Tooltip("Mã phòng (lưu danh sách phòng đã ghé cho bản đồ)")]
    public string roomId;
    [Tooltip("Tên hiện khi vào phòng và trên bản đồ")]
    public string roomName;
    [Tooltip("Phòng bí mật: tính vào mục Bí mật ở màn hình hoàn thành")]
    public bool secret;
    public bool cave;

    BoxCollider2D box;

    public Bounds Bounds => box.bounds;

    void OnEnable()
    {
        box = GetComponent<BoxCollider2D>();
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    public bool Contains(Vector2 p)
    {
        var b = box.bounds;
        return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
    }

    public static CameraZone Find(Vector2 p)
    {
        foreach (var z in All)
            if (z.Contains(p)) return z;
        return null;
    }
}
