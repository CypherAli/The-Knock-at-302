using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Text;

// Bản 14: công cụ CHẨN ĐOÁN + CHỤP ẢNH CHUẨN cho nhân vật chính.
// Menu NgoHem › Bản 14 › 1. Báo cáo renderer  -> Verification/Ban14/diag-renderers.md
//      NgoHem › Bản 14 › 2. Chụp 6 ảnh chuẩn  -> Verification/Ban14/shot_*.png (so trước/sau mỗi lần sửa)
//      NgoHem › Bản 14 › 3. Bật/tắt từng nhóm   -> cô lập lỗi (áo, tóc, mặt, cổ)
// Mục đích: agent không đoán; mọi kết luận "lỗi do mesh nào / vật liệu nào" phải dựa trên báo cáo + ảnh này.
public static class Diag14 {
    const string Dir = "Verification/Ban14";
    static GameObject FindGuard() {
        var all = Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var a = all.FirstOrDefault(x => x.gameObject.activeInHierarchy && x.GetComponentsInChildren<Renderer>(true).Any(r => r.name.StartsWith("Guard11_")));
        return a ? a.gameObject : null;
    }
    [MenuItem("NgoHem/Bản 14/1. Báo cáo renderer nhân vật")]
    public static void Report() {
        var g = FindGuard(); if (!g) { Debug.LogError("[Bản 14] Không thấy nhân vật Guard11 trong scene đang mở."); return; }
        Directory.CreateDirectory(Dir); var sb = new StringBuilder();
        sb.AppendLine("# Báo cáo renderer nhân vật (Bản 14)\n");
        sb.AppendLine("| Renderer | Active | Layer | Tris | Shadow | Vật liệu (shader / mode / queue / alpha / texture) |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var r in g.GetComponentsInChildren<Renderer>(true).OrderBy(r => r.name)) {
            Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null;
            int tris = m ? (int)(m.triangles.Length / 3) : 0;
            var mats = string.Join("<br>", r.sharedMaterials.Select(mt => mt == null ? "**NULL**" :
                $"{mt.name} / {mt.shader.name} / mode {(mt.HasProperty("_Mode") ? mt.GetFloat("_Mode") : -1)} / q{mt.renderQueue} / a{(mt.HasProperty("_Color") ? mt.color.a.ToString("0.00") : "-")} / {(mt.HasProperty("_MainTex") && mt.mainTexture ? mt.mainTexture.name : "-")}"));
            sb.AppendLine($"| {r.name} | {r.gameObject.activeInHierarchy} | {r.gameObject.layer} | {tris} | {r.shadowCastingMode} | {mats} |");
        }
        // các kiểm tra tự động — mỗi dòng [LỖI] là một việc phải làm
        sb.AppendLine("\n## Kiểm tra tự động\n");
        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) {
            foreach (var mt in r.sharedMaterials) {
                if (!mt) { sb.AppendLine($"- [LỖI] {r.name}: có slot vật liệu rỗng"); continue; }
                if (r.name.StartsWith("Guard06_Eye_") && mt.renderQueue < 3000) sb.AppendLine($"- [LỖI] {r.name}: giác mạc không trong suốt (queue {mt.renderQueue}, cần 3000 Transparent) -> mắt bị che xám/đen");
                if (r.name.StartsWith("Guard12_EyeBall") && (!mt.mainTexture || !mt.mainTexture.name.Contains("T12_EyeIris"))) sb.AppendLine($"- [LỖI] {r.name}: chưa gắn texture T12_EyeIris");
                if (r.name.StartsWith("Guard11_Coat") && mt.name.ToLower().Contains("in") && r.sharedMaterials.Length > 1) sb.AppendLine($"- [CHÚ Ý] {r.name}: có vật liệu mặt trong '{mt.name}' — nếu thấy đốm nâu sẫm, thử tắt slot này (mục 1 tài liệu)");
            }
            if ((r.name.StartsWith("Guard12_Lashes") || r.name.StartsWith("Guard06_Eye_")) && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) sb.AppendLine($"- [LỖI] {r.name}: không được đổ bóng");
        }
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in lights.Where(l => l.shadows != LightShadows.None))
            if (l.shadowBias < 0.04f || l.shadowNormalBias < 0.3f) sb.AppendLine($"- [CHÚ Ý] Đèn '{l.name}' ({l.type}) bias {l.shadowBias:0.000} / normalBias {l.shadowNormalBias:0.00}: thấp -> dễ 'shadow acne' (đốm tối trên áo)");
        var rm = Object.FindAnyObjectByType<ReflectionManager05>();
        if (rm) sb.AppendLine($"- Gương: mirrorResolution = {rm.mirrorResolution} (yêu cầu ≥ 1024)");
        File.WriteAllText(Path.Combine(Dir, "diag-renderers.md"), sb.ToString());
        Debug.Log("[Bản 14] Đã ghi " + Dir + "/diag-renderers.md"); EditorUtility.RevealInFinder(Path.Combine(Dir, "diag-renderers.md"));
    }
    // 6 góc chuẩn quanh nhân vật, ánh sáng của chính scene + một đèn chiếu kiểm tra tắt được
    [MenuItem("NgoHem/Bản 14/2. Chụp 6 ảnh chuẩn")]
    public static void Shots() {
        var g = FindGuard(); if (!g) { Debug.LogError("[Bản 14] Không thấy nhân vật."); return; }
        Directory.CreateDirectory(Dir); var root = g.transform; var anim = g.GetComponent<Animator>();
        Transform head = anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : root;
        var camGo = new GameObject("Diag14Cam"); var cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = .02f; cam.allowMSAA = true;
        var shots = new (string name, Vector3 local, Vector3 look, float fov)[] {
            ("mat_can", new Vector3(0, 1.68f, .55f), new Vector3(0, 1.66f, 0), 28),
            ("dau_34", new Vector3(.45f, 1.72f, .45f), new Vector3(0, 1.64f, 0), 32),
            ("than_truoc", new Vector3(0, 1.3f, 1.6f), new Vector3(0, 1.15f, 0), 40),
            ("than_nghieng", new Vector3(1.6f, 1.3f, 0), new Vector3(0, 1.15f, 0), 40),
            ("than_sau", new Vector3(0, 1.4f, -1.6f), new Vector3(0, 1.2f, 0), 40),
            ("co_ao", new Vector3(.15f, 1.55f, .5f), new Vector3(0, 1.5f, 0), 26) };
        foreach (var s in shots) {
            cam.transform.position = root.TransformPoint(s.local); cam.transform.LookAt(root.TransformPoint(s.look)); cam.fieldOfView = s.fov;
            var rt = new RenderTexture(1280, 1280, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(1280, 1280, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 1280), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(Dir, $"shot_{s.name}_{System.DateTime.Now:HHmm}.png"), tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
        Object.DestroyImmediate(camGo); Debug.Log("[Bản 14] Đã chụp 6 ảnh vào " + Dir);
    }
    static void Toggle(string prefix) {
        var g = FindGuard(); if (!g) return;
        foreach (var r in g.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith(prefix))) { Undo.RecordObject(r, "Diag14"); r.enabled = !r.enabled; Debug.Log($"[Bản 14] {r.name} enabled={r.enabled}"); }
    }
    [MenuItem("NgoHem/Bản 14/3a. Bật-tắt măng tô")] static void T1() => Toggle("Guard11_Coat");
    [MenuItem("NgoHem/Bản 14/3b. Bật-tắt tóc")] static void T2() => Toggle("Guard11_Hair");
    [MenuItem("NgoHem/Bản 14/3c. Bật-tắt hoodie")] static void T3() => Toggle("Guard11_Hoodie");
    [MenuItem("NgoHem/Bản 14/3d. Bật-tắt cổ đỡ (NeckSupport)")] static void T4() => Toggle("Guard06_NeckSupport");
    [MenuItem("NgoHem/Bản 14/3e. Bật-tắt viền mí (LidRim)")] static void T5() => Toggle("Guard06_LidRim");
}
