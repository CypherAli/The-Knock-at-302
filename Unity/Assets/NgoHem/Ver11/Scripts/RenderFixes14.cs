using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Bản 14: các chỉnh sửa hiển thị chạy lúc vào màn, KHÔNG cần sửa scene bằng tay.
// Tự cài: [RuntimeInitializeOnLoadMethod] chạy sau mỗi lần load scene -> không phải kéo thả component nào.
// Mỗi bước có lý do ghi ngay bên cạnh để giải thích được khi bị hỏi.
public static class RenderFixes14 {
    public static bool Enabled = true;              // tắt để so trước/sau (phím F9 trong PlaytestShortcuts nếu agent nối vào)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install() { SceneManager.sceneLoaded += (s, m) => Apply(); Apply(); }

    public static void Apply() {
        if (!Enabled) return;
        int lights = 0, rends = 0;
        // 1) SHADOW ACNE (đốm nâu sẫm lốm đốm trên măng tô): bóng của đèn pin là spot light, bias mặc định quá nhỏ
        //    -> bề mặt tự đổ bóng lên chính nó thành vệt/đốm. Tăng bias + normal bias, đẩy near plane ra 0.1 m.
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) {
            if (l.shadows == LightShadows.None) continue;
            l.shadowBias = Mathf.Max(l.shadowBias, 0.05f);
            l.shadowNormalBias = Mathf.Max(l.shadowNormalBias, 0.4f);
            if (l.type == LightType.Spot || l.type == LightType.Point) l.shadowNearPlane = Mathf.Max(l.shadowNearPlane, 0.1f);
            if (l.shadows == LightShadows.Hard) l.shadows = LightShadows.Soft;   // bóng mềm: mép tóc/áo không thành đường kẻ cứng
            lights++;
        }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            string n = r.name;
            if (!(n.StartsWith("Guard11_") || n.StartsWith("Guard06_") || n.StartsWith("Guard12_"))) continue;
            if (r.gameObject.layer == 30) continue;   // bản sao tay góc nhìn thứ nhất: giữ nguyên (không đổ bóng)
            // 2) VỆT CHÉO TRÊN MÁ: là BÓNG của một sợi tóc mảnh đổ lên mặt (đã kiểm chứng trong Blender: ẩn tóc thì vệt mất).
            //    Tóc là các dải mỏng, bóng của nó thành đường kẻ sắc -> tóc không đổ bóng, vẫn nhận bóng.
            if (n.StartsWith("Guard11_Hair")) r.shadowCastingMode = ShadowCastingMode.Off;
            // 3) Mắt, giác mạc, mi: không đổ bóng (nếu đổ sẽ thành chấm đen trong hốc mắt)
            else if (n.StartsWith("Guard06_Eye") || n.StartsWith("Guard12_Eye") || n.StartsWith("Guard12_Lash") || n.StartsWith("Guard06_LidRim")) { r.shadowCastingMode = ShadowCastingMode.Off; }
            // 4) "Nhân vật không có bóng": mọi phần thân/quần áo khác bật đổ bóng
            else if (r.shadowCastingMode == ShadowCastingMode.Off) r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = !(n.StartsWith("Guard06_Eye") || n.StartsWith("Guard12_Lash"));
            rends++;
        }
        // (Gương: độ phân giải do PerformanceGuard11 quản theo mức đồ hoạ — Bản 14 đã nâng 384/768/1024 ở đó, không ép ở đây.)
        Debug.Log($"[Bản 14] RenderFixes14: chỉnh {lights} đèn có bóng, {rends} renderer nhân vật.");
    }
}
