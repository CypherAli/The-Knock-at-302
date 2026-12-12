using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Bản 14: dựng vài phương án camera cho cầu thang và hành lang tầng 3.
// Ảnh 04a/05a lần trước nằm trong tường nên đen. Xem 6 ảnh này rồi chọn toạ độ đúng.
// Kết quả: Verification/Ban14/candidates/*.png
public static class Ban14Candidates {
    const string ScenePath = "Assets/NgoHem/Scenes/HanoiMap08_Cast12.unity";
    const string OutDir = "Verification/Ban14/candidates";

    public static void Run() {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Directory.CreateDirectory(OutDir);
        var guard = Object.FindObjectsByType<GuardMotion10>(FindObjectsSortMode.None).FirstOrDefault();
        if (guard) guard.gameObject.SetActive(false);

        // Hành lang tầng 3 chạy dọc trục z quanh x = -16 (dãy cửa) và có gương ở tường x = -25,59.
        // Gương lớn trên tường hành lang x = -25,59, cao 12,05 (tầng 4). Hai phương án đứng nhìn.
        Shot("K_mirror", new Vector3(-20.50f, 11.80f, 34.93f), new Vector3(-25.59f, 11.55f, 34.93f), 62f);
        Shot("L_mirror", new Vector3(-23.00f, 11.80f, 29.50f), new Vector3(-25.59f, 11.55f, 34.93f), 62f);
        // Hành lang tầng 3: nhìn từ phía cầu thang về cuối hành lang.
        Shot("M_hall", new Vector3(-15.80f, 8.30f, 47.50f), new Vector3(-15.80f, 7.90f, 40.00f), 68f);
        Shot("N_hall", new Vector3(-15.80f, 8.30f, 51.50f), new Vector3(-15.80f, 7.90f, 44.00f), 68f);
        Debug.Log("[Bản 14] Đã dựng 6 phương án camera");
    }

    static void Shot(string name, Vector3 pos, Vector3 target, float fov) {
        var go = new GameObject("Ban14CandidateCamera");
        try {
            var cam = go.AddComponent<Camera>();
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation((target - pos).normalized, Vector3.up);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Debug.Log("[Bản 14] " + name);
        } finally {
            Object.DestroyImmediate(go);
        }
    }
}
