using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Bản 14b — MAP: thêm lớp chi tiết tập thể Hà Nội + TỐI ƯU cho máy nhẹ (laptop RTX 3050).
// Menu (mở scene HanoiMap08_Cast12 trước):
//   NgoHem › Bản 14 › 4. Thêm chi tiết tập thể (chuồng cọp, điều hoà, phơi đồ, cơi nới, dây điện)
//   NgoHem › Bản 14 › 5. Tối ưu nặng nhẹ (bóng vật nhỏ, ẩn vật nhỏ ở xa, occlusion)  — chạy 2-10 phút
//   NgoHem › Bản 14 › 6. Làm cả 4 + 5 rồi lưu scene
// Báo cáo trước/sau ghi vào Verification/Ban14/toi-uu.md để so.
public static class Ban14Map {
    const string DressingFbx = "Assets/NgoHem/Art/Map07Repairs/Map14Dressing.fbx";
    const string InteriorFbx = "Assets/NgoHem/Art/Map07Repairs/Map14Interior.fbx";
    const string TubeMat = "Assets/NgoHem/Art/Map07Repairs/M14i_TubeGlow.mat";
    const string HeroFbx = "Assets/NgoHem/Art/Map07Repairs/Map14B2Hero.fbx";
    const string BulbMat = "Assets/NgoHem/Art/Map07Repairs/M14b_BulbGlow.mat";
    const string ParentName = "Map07 / Hanoi B2 neighborhood";
    const string Report = "Verification/Ban14/toi-uu.md";

    [MenuItem("NgoHem/Bản 14/4. Thêm chi tiết: ngoài trời + nội thất 32 căn + nhà chính B2", false, 40)]
    public static void AddDressing() { AddLayer(DressingFbx, "Map14Dressing"); AddLayer(InteriorFbx, "Map14Interior"); AddLayer(HeroFbx, "Map14B2Hero"); }

    // Một lớp chi tiết = một FBX đặt dưới khu B2, toạ độ cục bộ = toạ độ Blender (giống Map07Guardrails12).
    static void AddLayer(string fbx, string name) {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (!asset) { Debug.LogError("[Bản 14] Thiếu " + fbx); return; }
        var parent = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == ParentName)?.gameObject;
        if (!parent) { Debug.LogError("[Bản 14] Không thấy '" + ParentName + "' trong scene đang mở. Mở HanoiMap08_Cast12 trước."); return; }
        var old = parent.transform.Find(name); if (old) Undo.DestroyObjectImmediate(old.gameObject);   // chạy lại không nhân đôi
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent.scene);
        Undo.RegisterCreatedObjectUndo(go, name); go.name = name;
        go.transform.SetParent(parent.transform, false); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) {
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            string n = r.name;
            // không đổ bóng: dây/vải mỏng, trần vôi (nằm sát sàn bê tông phía trên), len chân tường, đèn, đồ nhỏ treo tường
            bool noShadow = n.Contains("Wire") || n.Contains("Cloth") || n.Contains("Limewash") || n.Contains("Skirting") || n.Contains("Tube")
                         || n.Contains("Paper") || n.Contains("Photo") || n.Contains("Fruit") || n.Contains("Gold") || n.Contains("Brass")
                         || n.Contains("Atlas") || n.Contains("Paint") || n.Contains("Conduit") || n.Contains("Cord") || n.Contains("Bulb") || n.Contains("KeyMetal") || n.Contains("Tag");
            r.shadowCastingMode = noShadow ? ShadowCastingMode.Off : ShadowCastingMode.On;
            r.receiveShadows = !(n.Contains("Wire") || n.Contains("Tube"));
            if (n.EndsWith("TubeGlow")) r.sharedMaterial = TubeGlow();   // ống đèn tuýp phát sáng thật (vật liệu FBX không mang emission)
            // phun sơn + mốc: ảnh có kênh alpha -> vật liệu Cutout (FBX không mang chế độ trong suốt)
            if (n.EndsWith("Stencil") || n.EndsWith("Mold")) r.sharedMaterial = Cutout("Assets/NgoHem/Art/Map07Repairs/M14c_" + n.Substring(n.LastIndexOf('_') + 1) + ".mat", r.sharedMaterial);
            if (n.EndsWith("BulbGlow")) r.sharedMaterial = Glow(BulbMat, "M14b_BulbGlow", new Color(1f, .85f, .55f), new Color(1f, .72f, .38f) * 2.2f);   // bóng sợi đốt vàng ấm
        }
        EditorSceneManager.MarkSceneDirty(parent.scene);
        Debug.Log($"[Bản 14] Đã thêm {name} ({go.GetComponentsInChildren<MeshRenderer>(true).Length} mesh).");
    }
    static Material Cutout(string path, Material src) {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m) return m;
        m = new Material(Shader.Find("Standard")) { name = Path.GetFileNameWithoutExtension(path), mainTexture = src ? src.mainTexture : null };
        m.SetFloat("_Mode", 1); m.SetFloat("_Cutoff", .45f); m.EnableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        m.SetFloat("_Glossiness", .05f);
        AssetDatabase.CreateAsset(m, path); return m;
    }
    static Material Glow(string path, string name, Color baseCol, Color emission) {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m) return m;
        m = new Material(Shader.Find("Standard")) { name = name, color = baseCol };
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        AssetDatabase.CreateAsset(m, path); return m;
    }
    static Material TubeGlow() {
        var m = AssetDatabase.LoadAssetAtPath<Material>(TubeMat); if (m) return m;
        m = new Material(Shader.Find("Standard")) { name = "M14i_TubeGlow", color = new Color(.95f, .96f, .92f) };
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.95f, .97f, 1f) * 1.6f);   // trắng hơi lạnh của đèn huỳnh quang
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        AssetDatabase.CreateAsset(m, TubeMat); return m;
    }

    static bool Dynamic(GameObject g) =>
        g.GetComponentInParent<Rigidbody>() || g.GetComponentInParent<Animator>() || g.GetComponentInParent<ApartmentDoor>() || g.GetComponentInParent<AlleyGame>();

    [MenuItem("NgoHem/Bản 14/5. Tối ưu nặng nhẹ (bóng vật nhỏ, ẩn vật nhỏ ở xa, occlusion)", false, 41)]
    public static void Optimize() {
        var sb = new StringBuilder("# Tối ưu Bản 14b\n\n");
        var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int shadowsBefore = all.Count(r => r.shadowCastingMode != ShadowCastingMode.Off);
        int shadowOff = 0, lodAdded = 0, occluderRemoved = 0, statics = 0;
        foreach (var r in all) {
            var go = r.gameObject; if (Dynamic(go)) continue;
            var flags = GameObjectUtility.GetStaticEditorFlags(go); if (flags == 0) continue; statics++;
            float size = r.bounds.size.magnitude;   // đường chéo hộp bao (m)
            // 1) Vật nhỏ (< 0,6 m: cốc, chén, công tắc, tay nắm...) không đổ bóng. Bóng của chúng chỉ vài pixel,
            //    nhưng mỗi đèn có bóng phải vẽ lại chúng (đèn điểm: 6 lần) -> tốn nhất trong các loại tốn.
            if (size < .6f && r.shadowCastingMode != ShadowCastingMode.Off) { Undo.RecordObject(r, "Ban14"); r.shadowCastingMode = ShadowCastingMode.Off; shadowOff++; }
            // 2) Vật che (occluder) chỉ nên là tường/sàn lớn. Cửa đi (mở/đóng được), kính, gương, vật nhỏ KHÔNG được che:
            //    nếu cửa được tính là vật che, mở cửa ra vẫn không thấy phòng bên trong (lỗi occlusion kinh điển).
            bool doorOrGlass = go.name.Contains("Door") || go.name.Contains("Glass") || go.name.Contains("Mirror") || go.name.StartsWith("REFL") || go.name.Contains("Leaf");
            if ((flags & StaticEditorFlags.OccluderStatic) != 0 && (doorOrGlass || size < 2.5f)) { flags &= ~StaticEditorFlags.OccluderStatic; GameObjectUtility.SetStaticEditorFlags(go, flags); occluderRemoved++; }
            if ((flags & StaticEditorFlags.OccludeeStatic) == 0) GameObjectUtility.SetStaticEditorFlags(go, flags | StaticEditorFlags.OccludeeStatic);
            // 3) Vật nhỏ (< 1,2 m) chưa có LOD: ẩn khi nhỏ hơn ~1,5% chiều cao màn hình (ở 1080p ≈ 16 px).
            //    Ví dụ cái cốc 10 cm biến mất khi cách ~4 m — mắt không phân biệt được, nhưng GPU bớt hàng nghìn lệnh vẽ.
            if (size < 1.2f && !go.GetComponentInParent<LODGroup>()) {
                var g = Undo.AddComponent<LODGroup>(go);
                g.SetLODs(new[] { new LOD(Mathf.Lerp(.025f, .012f, Mathf.InverseLerp(.1f, 1.2f, size)), new Renderer[] { r }) });
                g.fadeMode = LODFadeMode.None; lodAdded++;
            }
        }
        sb.AppendLine($"- Renderer tĩnh xét: {statics} / {all.Length}");
        sb.AppendLine($"- Tắt đổ bóng vật nhỏ (< 0,6 m): {shadowOff} (vật đổ bóng: {shadowsBefore} → {shadowsBefore - shadowOff})");
        sb.AppendLine($"- Bỏ cờ 'vật che' khỏi cửa/kính/vật nhỏ: {occluderRemoved}");
        sb.AppendLine($"- Thêm ẩn-khi-xa (LODGroup 1 mức) cho vật < 1,2 m: {lodAdded}");
        // 4) Occlusion culling: chưa từng được bake -> trước đây GPU vẽ cả nội thất 32 căn hộ sau tường.
        StaticOcclusionCulling.smallestOccluder = 1.5f;   // tường/sàn từ 1,5 m mới tính là vật che
        StaticOcclusionCulling.smallestHole = .15f;        // khe cửa sổ/cửa đi hẹp nhất còn nhìn xuyên được
        StaticOcclusionCulling.backfaceThreshold = 100;
        var t0 = System.DateTime.Now; bool ok = StaticOcclusionCulling.Compute();
        sb.AppendLine($"- Bake occlusion: {(ok ? "xong" : "LỖI")} trong {(System.DateTime.Now - t0).TotalSeconds:0} s, dữ liệu {StaticOcclusionCulling.umbraDataSize / 1024} KB");
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Directory.CreateDirectory(Path.GetDirectoryName(Report)); File.WriteAllText(Report, sb.ToString());
        Debug.Log("[Bản 14] Tối ưu xong. Báo cáo: " + Path.GetFullPath(Report) + "\n" + sb);
    }

    [MenuItem("NgoHem/Bản 14/6. Làm cả 4 + 5 rồi lưu scene", false, 42)]
    public static void All() {
        AddDressing(); Optimize();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("[Bản 14] Đã lưu scene. Giờ chạy NgoHem › Build Windows - Ngo 13 để có bản chơi mới.");
    }
}

