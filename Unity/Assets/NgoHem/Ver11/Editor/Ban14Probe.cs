using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Bản 14: dò các vị trí cần chụp trong scene HanoiMap08_Cast12.
// Chỉ đọc: liệt kê tên + toạ độ các object có tên gợi ý (cửa 302, cầu thang, hành lang,
// khu nhân vật, gương, phòng trực, điểm xuất phát) để chọn toạ độ camera cho 8 ảnh.
// Kết quả: Verification/Ban14/vi-tri.md
public static class Ban14Probe {
    const string ScenePath = "Assets/NgoHem/Scenes/HanoiMap08_Cast12.unity";
    const string OutDir = "Verification/Ban14";

    static readonly string[] Keys = { "302", "stair", "cau thang", "Cầu thang", "hall", "hanh lang",
        "gallery", "Gallery", "mirror", "Guong", "Gương", "desk", "Spawn", "Start", "Player", "Map07" };

    public static void Run() {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Directory.CreateDirectory(OutDir);
        var sb = new StringBuilder();
        sb.AppendLine("# Vị trí dò được (Bản 14)\n");
        sb.AppendLine("| Object | Toạ độ (x, y, z) | Ghi chú |");
        sb.AppendLine("|---|---|---|");

        var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (var t in all) {
            if (!Keys.Any(k => t.name.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0)) continue;
            var p = t.position;
            sb.AppendLine($"| {t.name} | {p.x:F2}, {p.y:F2}, {p.z:F2} | {t.GetType().Name} |");
        }

        // Các mốc mà script đi nhanh dùng.
        var pt = all.FirstOrDefault(t => t.GetComponent<PlaytestShortcuts05>());
        if (pt) {
            var s = pt.GetComponent<PlaytestShortcuts05>();
            sb.AppendLine($"\n## Mốc PlaytestShortcuts05 (object {pt.name})\n");
            sb.AppendLine($"- desk: {(s.desk ? s.desk.position.ToString("F2") : "null")}");
            sb.AppendLine($"- apartment: {(s.apartment ? s.apartment.position.ToString("F2") : "null")}");
            sb.AppendLine($"- mirror: {(s.mirror ? s.mirror.position.ToString("F2") : "null")}");
            sb.AppendLine($"- player: {pt.position.ToString("F2")}");
        }

        var gallery = Object.FindObjectsByType<CastGallery12>(FindObjectsSortMode.None).FirstOrDefault();
        sb.AppendLine($"\n## CastGallery12: {(gallery ? gallery.transform.position.ToString("F2") : "không có")}\n");

        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length;
        var cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        sb.AppendLine($"## Đèn: {lights} · Camera: {cams.Length}");
        foreach (var c in cams) sb.AppendLine($"- {c.name}: {c.transform.position.ToString("F2")} fov {c.fieldOfView:F0} depth {c.depth}");

        File.WriteAllText(Path.Combine(OutDir, "vi-tri.md"), sb.ToString());
        Debug.Log("[Bản 14] Đã ghi vi-tri.md — " + all.Length + " transform");
    }
}
