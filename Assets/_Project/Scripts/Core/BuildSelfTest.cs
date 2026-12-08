using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BuildSelfTest : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-selftest") < 0) return;
        var go = new GameObject("BuildSelfTest");
        DontDestroyOnLoad(go);
        go.AddComponent<BuildSelfTest>();
    }

    int fails;

    void Log(bool ok, string what)
    {
        if (!ok) fails++;
        Debug.Log("[SelfTest] " + (ok ? "OK   " : "FAIL ") + what);
    }

    IEnumerator Start()
    {
        Debug.Log("[SelfTest] bắt đầu · " + Application.version);
        SceneManager.LoadScene("Level1");
        yield return new WaitForSeconds(2.5f);

        var p = PlayerController.Instance;
        var shop = FindFirstObjectByType<Shop>();
        Log(p != null && shop != null && ShopUI.Instance != null, "Có nhân vật, quầy hàng, bảng cửa hàng");
        if (p == null || shop == null || ShopUI.Instance == null) { Quit(); yield break; }

        int ground = 1 << LayerMask.NameToLayer("Ground");
        var down = Physics2D.Raycast(new Vector2(273.9f, 20f), Vector2.down, 10f, ground);
        Log(down.collider != null && Mathf.Abs(down.point.y - 17f) < 0.1f, "Cuối phòng boss: mặt đất liền ở y=17 (hố cũ đã lấp) · chạm ở " + (down.collider != null ? down.point.y.ToString("0.0") : "không có"));

        p.Respawn(shop.transform.position + new Vector3(0.5f, 0.2f, 0f));
        yield return new WaitForSeconds(1.2f);

        int opened = 0;
        for (int i = 0; i < 5; i++)
        {
            if (ShopUI.IsOpen) { GameInput.SimulateInteract(); yield return null; yield return null; }
            yield return new WaitForSeconds(0.3f);
            GameInput.SimulateInteract();
            yield return null;
            yield return null;
            if (ShopUI.IsOpen) opened++;
            yield return new WaitForSeconds(0.2f);
        }
        Log(opened == 5, "Bấm E cạnh quầy: bảng cửa hàng mở " + opened + "/5 lần");
        if (ShopUI.IsOpen)
        {
            GameInput.SimulateInteract();
            yield return null;
            yield return null;
            Log(!ShopUI.IsOpen && !p.Locked, "Bấm E lần nữa: đóng cửa hàng, nhân vật đi lại được");
        }
        yield return new WaitForSeconds(1.5f);
        var d = GameManager.Instance.Data;
        d.bombBag = false;
        int thrown = 0;
        yield return CountThrow(n => thrown = n);
        Log(thrown == 1, "Chưa có Túi bom lớn: mỗi lần K ném " + thrown + " quả");
        d.coins = Mathf.Max(d.coins, 200);
        ShopUI.Instance.Open();
        yield return null;
        ShopUI.Instance.Buy(1);
        ShopUI.Instance.Close();
        Log(d.bombBag, "Mua Túi bom lớn ở cửa hàng");
        yield return new WaitForSeconds(1.5f);
        yield return CountThrow(n => thrown = n);
        Log(thrown == 2, "Có Túi bom lớn: mỗi lần K ném " + thrown + " quả");
        Quit();
    }

    IEnumerator CountThrow(Action<int> result)
    {
        var before = FindObjectsByType<Projectile>(FindObjectsSortMode.None).Where(pr => pr.fromPlayer).Select(pr => pr.GetInstanceID()).ToList();
        GameInput.SimulateBomb();
        yield return new WaitForSeconds(0.15f);
        result(FindObjectsByType<Projectile>(FindObjectsSortMode.None).Count(pr => pr.fromPlayer && !before.Contains(pr.GetInstanceID())));
    }

    void Quit()
    {
        Debug.Log("[SelfTest] KẾT QUẢ: " + (fails == 0 ? "TẤT CẢ ĐỀU QUA" : fails + " lỗi"));
        var dir = Path.GetDirectoryName(Application.dataPath);
        try { File.WriteAllText(Path.Combine(dir, "selftest_result.txt"), fails == 0 ? "PASS" : "FAIL " + fails); } catch { }
        Application.Quit(fails == 0 ? 0 : 1);
    }
}
