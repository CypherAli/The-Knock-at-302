using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Bản 14: dựng 8 ảnh tĩnh ở đúng 8 vị trí trong DANH_GIA_BAN14.md, không cần Play.
// Ảnh chỉ để chấm bố cục, vật liệu, ánh sáng, tỷ lệ. Không chấm được chuyển động,
// đèn pin và gương (những thứ đó cần chạy game thật).
// Kết quả: Verification/Ban14/views/*.png (1280x720)
public static class Ban14Shots8 {
    const string ScenePath = "Assets/NgoHem/Scenes/HanoiMap08_Cast12.unity";
    const string OutDir = "Verification/Ban14/views";

    struct Shot {
        public string file;      // tên tệp
        public Vector3 pos;      // chỗ đặt camera
        public Vector3 target;   // điểm nhìn
        public float fov;
        public Shot(string f, Vector3 p, Vector3 t, float v = 60f) { file = f; pos = p; target = t; fov = v; }
    }

    public static void Run() {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Directory.CreateDirectory(OutDir);

        var gallery = Object.FindObjectsByType<CastGallery12>(FindObjectsSortMode.None).FirstOrDefault();
        var guard = Object.FindObjectsByType<GuardMotion10>(FindObjectsSortMode.None).FirstOrDefault();

        // Nhân vật đứng ngay tại điểm xuất phát, nên phải tắt đi khi chụp ngoại cảnh,
        // nếu không camera sẽ nằm trong áo nhân vật (ảnh 01 lần đầu bị chặn kín).
        var guardRoot = guard ? guard.gameObject : null;
        bool guardWasActive = guardRoot && guardRoot.activeSelf;
        if (guardRoot) guardRoot.SetActive(false);

        var shots = new Shot[] {
            // 1. Đầu ngõ: đứng ở điểm xuất phát, nhìn dọc ngõ.
            new Shot("01_dau_ngo", new Vector3(0f, 1.69f, -7f), new Vector3(0f, 1.55f, 6f), 68f),
            // 2. Giữa ngõ.
            new Shot("02_giua_ngo", new Vector3(0f, 1.69f, 4f), new Vector3(0f, 1.55f, 18f), 68f),
            // 3. Phòng trực: đứng sau bàn, nhìn vào bàn.
            new Shot("03_phong_truc", new Vector3(-10.30f, 1.75f, 16.60f), new Vector3(-9.90f, 1.20f, 18.30f), 62f),
            // 4. Cầu thang: đứng dưới chân vế thang nhìn lên (toạ độ đã chọn sau khi thử 6 phương án).
            new Shot("04_cau_thang", new Vector3(-6.40f, 1.75f, 26.00f), new Vector3(-10.60f, 4.20f, 24.40f), 75f),
            // 5. Hành lang tầng 3: nhìn chếch dọc hành lang. Đứng thẳng trục z tại 47,5 thì camera nằm trong tường.
            new Shot("05_hanh_lang_t3", new Vector3(-16.60f, 8.30f, 43.60f), new Vector3(-19.00f, 7.95f, 38.00f), 70f),
            // 6. Cửa 302, nhìn vào biển số và cửa.
            new Shot("06_cua_302", new Vector3(-16.20f, 8.30f, 43.60f), new Vector3(-15.20f, 7.95f, 39.55f), 58f),
        };

        foreach (var s in shots) Render(s);
        if (guardRoot) guardRoot.SetActive(guardWasActive);

        // 7. Gương 403: gương nằm trên tường x=-25,59 ở tầng 4 (gốc tầng y=10,19),
        // nên đứng cách tường 1,7 m theo trục +X. Transform "Mirror403" có forward hướng lên,
        // không dùng được làm pháp tuyến.
        var mirror = GameObject.Find("Mirror practical / REFL05_Mirror_B2_403_54");
        if (mirror) {
            var c = mirror.transform.position;
            var pos = new Vector3(c.x + 1.7f, c.y - 0.45f + 1.62f, c.z);
            Render(new Shot("07_guong_403", pos, c + Vector3.up * -0.35f, 58f));
        } else Debug.LogWarning("[Bản 14] Không thấy gương 403");

        // 8. Nhân vật: ảnh toàn thân ba phần tư, dựng theo kích thước thật của nhân vật.
        if (guard) {
            var rends = guard.GetComponentsInChildren<Renderer>();
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            float h = b.size.y;
            var dir = (guard.transform.forward + guard.transform.right * 0.45f).normalized;
            var pos = b.center + dir * (h * 1.05f);
            Render(new Shot("08_nhan_vat", pos, b.center, 55f));
        } else Debug.LogWarning("[Bản 14] Không thấy GuardMotion10");

        Debug.Log("[Bản 14] Đã dựng ảnh tĩnh vào " + OutDir);
    }

    static void Render(Shot s) {
        var go = new GameObject("Ban14ShotCamera");
        try {
            var cam = go.AddComponent<Camera>();
            cam.transform.position = s.pos;
            cam.transform.rotation = Quaternion.LookRotation((s.target - s.pos).normalized, Vector3.up);
            cam.fieldOfView = s.fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.name = "Ban14Shot";
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OutDir, s.file + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Debug.Log("[Bản 14] " + s.file + " tại " + s.pos.ToString("F2"));
        } finally {
            Object.DestroyImmediate(go);
        }
    }
}
