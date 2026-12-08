using System.Collections;
using TMPro;
using UnityEngine;

public class DeathScreen : MonoBehaviour
{
    public CanvasGroup group;
    public TMP_Text title;
    public TMP_Text tip;

    static readonly string[] Tips =
    {
        "Mẹo: kẻ địch và bẫy luôn nháy màu hoặc rung trước khi ra đòn — lăn (Shift) đúng lúc để né.",
        "Mẹo: bấm L để bắn cung từ xa. Có Ấn Gió thì cứ 3 giây có một loạt 2 mũi tên.",
        "Mẹo: Ấn Nước cho khiên tự đỡ 1 đòn; sau 8 giây khiên nở lại — nhìn bong bóng quanh người.",
        "Mẹo: Ấn Lửa làm kẻ địch cháy 3 giây; Ấn Đất làm bom nổ mạnh hơn và phá được tường đá.",
        "Mẹo: nghỉ ở chuông (E) để hồi đầy tim và lưu chỗ hồi sinh.",
        "Mẹo: Q để uống thuốc hồi 2 tim. Mua thêm thuốc ở quầy hàng tại Ngã ba.",
        "Mẹo: bấm Space lần nữa khi đang ở trên không để nhảy đôi.",
        "Mẹo: Thủ Hộ Nước nằm nghỉ sau mỗi cú nhảy — đó là lúc ra đòn.",
        "Mẹo: vách tường có vết nứt có thể đánh vỡ. Mở bản đồ (M) để tìm chỗ chưa khám phá.",
        "Mẹo: nước trong bơi được, nước xanh lục là nước độc.",
        "Mẹo: chìa khóa, Ấn và xu đã nhặt không mất khi gục ngã.",
    };

    void OnEnable() { PlayerHealth.Died += Show; }
    void OnDisable() { PlayerHealth.Died -= Show; }
    void Start() { group.alpha = 0f; group.blocksRaycasts = false; }

    void Show()
    {
        tip.text = Tips[Random.Range(0, Tips.Length)];
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.SmoothStep(0f, 1f, t / 0.8f);
            title.characterSpacing = Mathf.Lerp(30f, 8f, t / 0.8f);
            yield return null;
        }
        group.alpha = 1f;
    }
}
