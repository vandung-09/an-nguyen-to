using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class GameBuild
{
    public const string ProductName = "Ấn Nguyên Tố";
    public const string Company = "AnNguyenTo";
    const string ExeName = "AnNguyenTo.exe";

    [MenuItem("Tools/Game/Build bản Windows", priority = 50)]
    public static string BuildWindows()
    {
        PlayerSettings.productName = ProductName;
        PlayerSettings.companyName = Company;
        PlayerSettings.bundleVersion = MainMenuBuilder.Version;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
        string folder = Path.GetFullPath("Builds/AnNguyenTo");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, ExeName),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        var s = report.summary;
        Debug.Log("[Build] " + s.result + " · " + s.totalErrors + " lỗi · " + (s.totalSize / 1048576f).ToString("0.0") + " MB · " + s.totalTime + " · cảnh: " + string.Join(", ", scenes));
        if (s.result != BuildResult.Succeeded) return null;

        foreach (var d in Directory.GetDirectories(folder, "*DoNotShip*")) Directory.Delete(d, true);
        File.WriteAllText(Path.Combine(folder, "DOC_TRUOC.txt"),
            ProductName + " · bản thử nghiệm " + MainMenuBuilder.Version + "\r\n\r\n" +
            "Chạy: mở " + ExeName + " (giữ nguyên các file và thư mục đi kèm).\r\n" +
            "Nội dung: Mở đầu · 5 màn (Suối Rêu, Hang Rễ, Vách Gió, Hầm Nham, Cội Nguồn) · 5 boss · cảnh Kết.\r\n\r\n" +
            "Điều khiển (bàn phím): A/D hoặc ←/→ chạy · Space nhảy (2 lần = nhảy đôi) · J chém · K ném bom · L bắn cung ·\r\n" +
            "Shift lăn né · S/↓ xuống ván gỗ · E tương tác · Q uống thuốc · M/Tab bản đồ · Esc tạm dừng.\r\n" +
            "Tay cầm Xbox: cắm trước khi mở game. Xem đầy đủ trong menu Điều khiển.\r\n\r\n" +
            "Cài đặt (âm lượng, toàn màn hình, độ phân giải...) nằm trong menu chính hoặc khi tạm dừng.\r\n" +
            "Khi gặp lỗi: ghi lại đang ở phòng nào (bấm M xem bản đồ) và đã làm gì ngay trước đó.\r\n");

        Debug.Log("[Build] Thư mục: " + folder);
        return folder;
    }

    public static void BuildWindowsFromCommandLine()
    {
        var folder = BuildWindows();
        EditorApplication.Exit(folder != null ? 0 : 1);
    }
}
