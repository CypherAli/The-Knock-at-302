using UnityEditor;
using UnityEditor.SceneManagement;

// Bản 14: chạy các menu của SUA_CHI_TIET_BAN14.md ở chế độ nền (không cần mở cửa sổ Unity).
// Dùng cho agent kiểm tra tự động:
//   Unity.exe -batchmode -quit -projectPath <PROJECT> -executeMethod Ban14Batch.Run -logFile <log>
// Trình tự đúng như tài liệu mục 0.4 và 0.5: mở scene -> dựng lại nhân vật -> báo cáo renderer -> chụp 6 ảnh chuẩn.
// Không lưu scene: thay đổi chỉ nằm trong bộ nhớ, giống chạy menu rồi thoát mà không bấm Ctrl+S.
public static class Ban14Batch {
    const string ScenePath = "Assets/NgoHem/Scenes/HanoiMap08_Cast12.unity";

    public static void Run() {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Guard11Builder.BuildAndSwap();
        Diag14.Report();
        Diag14.Shots();
    }
}
