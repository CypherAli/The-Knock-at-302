using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

// NgoHem / Bản 11 — các bước áp dụng bản sửa nhân vật + map. Mỗi bước đều Undo được (Ctrl+Z) và
// chỉ đánh dấu scene là "đã sửa": bạn kiểm tra rồi mới Ctrl+S lưu.
public static class NgoHem11Setup {
    const string Root = "Assets/NgoHem/Ver11/";
    const string OutfitFbx = Root + "Art/Guard11_Outfit.fbx";
    const string PropDir = Root + "Art/Props/";
    const string MatDir = Root + "Materials/";
    const string TexDir = Root + "Art/Textures/";
    const string Guard10Prefab = "Assets/NgoHem/Prefabs/Guard10.prefab";
    const string Guard10Controller = "Assets/NgoHem/Guard10/Guard10.controller";
    const string AnimFbx = "Assets/NgoHem/Art/Animation10/UAL_Normalized.fbx";

    // ===================================================================== MENU
    [MenuItem("NgoHem/Bản 11/0. Làm tất cả (1→5)", false, 0)]
    public static void All() { Guard11Builder.BuildAndSwap(); Gait(); Street(); Systems(); Audit(); Debug.Log("[Bản 11] Xong. Kiểm tra bằng Play rồi Ctrl+S để lưu scene."); }

    [MenuItem("NgoHem/Bản 11/(cũ) Chỉ thay đồ, giữ tỷ lệ Guard10", false, 40)]
    public static void Outfit() {
        PrepareImporters();
        var mats = Materials();
        int n = 0;
        // 1a. Prefab Guard10 (mọi scene dùng prefab sẽ tự nhận bộ đồ mới)
        if (File.Exists(Guard10Prefab)) {
            var root = PrefabUtility.LoadPrefabContents(Guard10Prefab);
            try { var anim = root.GetComponentInChildren<Animator>(true); if (anim && ApplyOutfit(anim.gameObject, mats)) { PrefabUtility.SaveAsPrefabAsset(root, Guard10Prefab); n++; } }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        // 1b. Nhân vật trong scene đang mở (nếu đã unpack, không phải bản sao prefab)
        foreach (var motion in UnityEngine.Object.FindObjectsByType<GuardMotion10>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            var go = motion.gameObject; var src = PrefabUtility.GetCorrespondingObjectFromSource(go);
            if (src && AssetDatabase.GetAssetPath(src) == Guard10Prefab) continue;   // đã cập nhật qua prefab
            Undo.RegisterFullObjectHierarchyUndo(go, "Bản 11 trang phục"); if (ApplyOutfit(go, mats)) n++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[Bản 11] Đã thay trang phục cho {n} nhân vật. Nhìn gương (F4) hoặc góc thứ ba để kiểm tra.");
    }

    static readonly string[] OldClothes = { "GuardUniform", "GuardTrousers", "GuardShoes", "GuardRolledCuff", "Guard07_", "Guard06_Boot" };

    static bool ApplyOutfit(GameObject character, Dictionary<string, Material> mats) {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(OutfitFbx);
        if (!model) { Debug.LogError("[Bản 11] Thiếu " + OutfitFbx); return false; }
        // Gỡ lần áp dụng trước (chạy lại an toàn)
        foreach (Transform t in character.GetComponentsInChildren<Transform>(true).ToArray()) if (t && t.name.StartsWith("Guard11 / ")) UnityEngine.Object.DestroyImmediate(t.gameObject);
        var bones = new Dictionary<string, Transform>();
        foreach (var t in character.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
        Transform Bone(string name) {
            if (name == null) return null;
            if (bones.TryGetValue(name, out var b)) return b;
            string shortName = name.Contains(":") ? name.Substring(name.LastIndexOf(':') + 1) : name;   // mixamorig:Hips -> Hips
            foreach (var kv in bones) if (kv.Key.EndsWith(":" + shortName) || kv.Key == shortName) return kv.Value;
            return null;
        }
        var body = character.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.name == "GuardHands") ?? character.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault();
        if (!body) { Debug.LogError("[Bản 11] Không tìm thấy mesh thân của nhân vật " + character.name); return false; }
        Transform parent = body.transform.parent; int layer = body.gameObject.layer;
        var inst = (GameObject)UnityEngine.Object.Instantiate(model);
        int missing = 0;
        try {
            foreach (var src in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
                var go = new GameObject("Guard11 / " + src.name); go.layer = layer; go.transform.SetParent(parent, false);
                var dst = go.AddComponent<SkinnedMeshRenderer>(); dst.sharedMesh = src.sharedMesh;
                var mapped = new Transform[src.bones.Length];
                for (int i = 0; i < mapped.Length; i++) { mapped[i] = Bone(src.bones[i] ? src.bones[i].name : null); if (!mapped[i]) { mapped[i] = Bone("mixamorig:Hips"); missing++; } }
                dst.bones = mapped; dst.rootBone = Bone(src.rootBone ? src.rootBone.name : "mixamorig:Hips") ?? body.rootBone;
                dst.sharedMaterials = src.sharedMaterials.Select(m => Remap(m, mats)).ToArray();
                dst.quality = SkinQuality.Bone4; dst.updateWhenOffscreen = false; dst.localBounds = body.localBounds;
                dst.shadowCastingMode = body.shadowCastingMode; dst.receiveShadows = true; dst.skinnedMotionVectors = false;
                // Chi tiết nhỏ không cần đổ bóng (đỡ tốn bóng đổ)
                if (src.name.Contains("Button") || src.name.Contains("Lapel") || src.name.Contains("Hood") || src.name.Contains("Turtleneck")) dst.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var src in inst.GetComponentsInChildren<MeshRenderer>(true)) {    // khóa thắt lưng, cúc gắn xương
                var b = Bone(src.transform.parent ? src.transform.parent.name : null) ?? Bone("mixamorig:Hips");
                var go = new GameObject("Guard11 / " + src.name); go.layer = layer; go.transform.SetParent(b, false);
                go.transform.localPosition = src.transform.localPosition; go.transform.localRotation = src.transform.localRotation; go.transform.localScale = src.transform.localScale;
                go.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = src.sharedMaterials.Select(m => Remap(m, mats)).ToArray(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        } finally { UnityEngine.Object.DestroyImmediate(inst); }
        // Cất (không xoá) đồng phục cũ để có thể bật lại
        int hidden = 0;
        foreach (var t in character.GetComponentsInChildren<Transform>(true))
            if (OldClothes.Any(p => t.name.StartsWith(p)) && t.GetComponent<Renderer>()) { t.gameObject.SetActive(false); hidden++; }
        if (missing > 0) Debug.LogWarning($"[Bản 11] {missing} xương không khớp tên, đã gắn tạm vào Hips.");
        Debug.Log($"[Bản 11] {character.name}: thêm trang phục Guard11, cất {hidden} mảnh đồng phục cũ.");
        return true;
    }

    public static Dictionary<string, Material> MaterialSet() { PrepareImporters(); return Materials(); }
    public static Material Remap(Material m, Dictionary<string, Material> mats) {
        if (!m) return mats["coat"]; string n = m.name; if (!n.StartsWith("M_Guard11") && !n.StartsWith("M11_")) return m;
        if (n.Contains("CoatLining")) return mats["lining"]; if (n.Contains("Coat")) return mats["coat"]; if (n.Contains("Hoodie")) return mats["hoodie"];
        if (n.Contains("Turtleneck")) return mats["knit"]; if (n.Contains("Trousers")) return mats["pants"]; if (n.Contains("SneakerSole")) return mats["sole"];
        if (n.Contains("Sneaker")) return mats["sneaker"]; if (n.Contains("Belt")) return mats["belt"]; if (n.Contains("Buckle")) return mats["steel"]; if (n.Contains("Button")) return mats["button"];
        return m;   // không phải vật liệu trang phục Bản 11
    }

    static void PrepareImporters() {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(OutfitFbx) is ModelImporter mi) {
            bool dirty = false;
            if (mi.animationType != ModelImporterAnimationType.Generic) { mi.animationType = ModelImporterAnimationType.Generic; dirty = true; }
            if (mi.importAnimation) { mi.importAnimation = false; dirty = true; }
            if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportStandard) { mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab; dirty = true; }
            if (mi.importBlendShapes) { mi.importBlendShapes = false; dirty = true; }
            if (dirty) mi.SaveAndReimport();
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir })) {
            var p = AssetDatabase.GUIDToAssetPath(guid); var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (!ti) continue;
            bool normal = p.EndsWith("_Normal.png") || p.EndsWith("_N.png");
            int size = p.Contains("T12_EyeIris") ? 1024 : 512; var want = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != want || ti.maxTextureSize != size || !ti.mipmapEnabled) { ti.textureType = want; ti.maxTextureSize = size; ti.mipmapEnabled = true; ti.anisoLevel = 2; ti.SaveAndReimport(); }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { PropDir })) {
            var mi2 = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ModelImporter; if (!mi2) continue;
            if (mi2.animationType != ModelImporterAnimationType.None) { mi2.animationType = ModelImporterAnimationType.None; mi2.importAnimation = false; mi2.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi2.SaveAndReimport(); }
        }
    }

    static Material Mat(string name, Color c, float gloss, string tex = null, float tile = 6, float metal = 0, Color? emit = null) {
        Directory.CreateDirectory(MatDir); string path = MatDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Standard")) { name = name }; AssetDatabase.CreateAsset(m, path); }
        m.color = c; m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", metal); m.enableInstancing = true;
        if (tex != null) {
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "T11_" + tex + "_Albedo.png"); var nm = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "T11_" + tex + "_Normal.png");
            if (a) { m.mainTexture = a; m.color = Color.white; m.mainTextureScale = Vector2.one * tile; }
            if (nm) { m.SetTexture("_BumpMap", nm); m.SetFloat("_BumpScale", .8f); m.EnableKeyword("_NORMALMAP"); }
        }
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        EditorUtility.SetDirty(m); return m;
    }
    static Dictionary<string, Material> Materials() {
        var d = new Dictionary<string, Material> {
            ["coat"] = Mat("M11_Coat_CamelGabardine", new Color(.69f, .55f, .38f), .22f, "CoatGabardine", 7),
            ["lining"] = Mat("M11_Coat_Lining", new Color(.36f, .26f, .17f), .35f),
            ["hoodie"] = Mat("M11_Hoodie_WhiteJersey", new Color(.88f, .87f, .85f), .08f, "HoodieJersey", 9),
            ["knit"] = Mat("M11_Turtleneck_BlackRib", new Color(.07f, .07f, .08f), .1f, "TurtleneckKnit", 5),
            ["pants"] = Mat("M11_Trousers_OffWhiteTwill", new Color(.87f, .86f, .82f), .12f, "TrouserTwill", 8),
            ["sneaker"] = Mat("M11_Sneaker_WhiteLeather", new Color(.93f, .92f, .9f), .38f, "Leather", 4),
            ["sole"] = Mat("M11_Sneaker_Sole", new Color(.84f, .82f, .78f), .2f),
            ["belt"] = Mat("M11_Belt_BlackLeather", new Color(.05f, .05f, .05f), .55f, "Leather", 3),
            ["steel"] = Mat("M11_Buckle_Steel", new Color(.6f, .6f, .62f), .75f, null, 1, 1),
            ["button"] = Mat("M11_Button_Horn", new Color(.2f, .14f, .09f), .7f),
        };
        AssetDatabase.SaveAssets(); return d;
    }

    // ===================================================================== 2. DÁNG ĐI
    [MenuItem("NgoHem/Bản 11/2. Dáng đi thật (khớp tốc độ clip, thêm bước đi chậm)", false, 12)]
    public static void Gait() {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Guard10Controller);
        if (!ac) { Debug.LogError("[Bản 11] Thiếu " + Guard10Controller); return; }
        Undo.RecordObject(ac, "Bản 11 dáng đi");
        BlendTree tree = null; AnimatorState locoState = null;
        foreach (var st in ac.layers[0].stateMachine.states) if (st.state.motion is BlendTree bt) { tree = bt; locoState = st.state; }
        if (!tree) { Debug.LogError("[Bản 11] Không thấy blend tree Locomotion"); return; }
        // Bản 12: tham số PlaybackDir (1 = phát xuôi, -1 = phát ngược) gắn vào hệ số tốc độ của state Locomotion.
        // Đi lùi = phát ngược clip đi tới: gót chạm đất trước, chân không trượt — đúng như người thật bước lùi.
        if (!ac.parameters.Any(p => p.name == "PlaybackDir")) {
            ac.AddParameter(new AnimatorControllerParameter { name = "PlaybackDir", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        }
        Undo.RecordObject(locoState, "Bản 12 PlaybackDir");
        locoState.speedParameterActive = true; locoState.speedParameter = "PlaybackDir"; EditorUtility.SetDirty(locoState);
        var clips = AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
        AnimationClip Find(string n) => clips.FirstOrDefault(c => c.name.Split('|').Last() == n);
        var children = tree.children.ToList();
        // Thêm bước đi chậm/thong thả nếu chưa có (đi tuần đêm, ~1,3-1,5 m/s)
        var slow = Find("Walk_Formal_Loop");
        if (slow && !children.Any(c => c.motion == slow)) children.Add(new ChildMotion { motion = slow, timeScale = 1, threshold = 1.4f });
        var sb = new StringBuilder();
        for (int i = 0; i < children.Count; i++) {
            var c = children[i]; var clip = c.motion as AnimationClip; if (!clip) continue;
            float natural = clip.averageSpeed.magnitude;   // tốc độ thật của clip (từ root motion)
            string n = clip.name.Split('|').Last();
            if (n.StartsWith("Idle")) natural = 0;
            else if (natural < .3f || natural > 7) natural = n.Contains("Formal") ? 1.4f : n.Contains("Jog") ? 3.7f : 1.75f;   // clip đã khoá root: dùng số đo người thật
            c.threshold = Mathf.Round(natural * 100) / 100f; children[i] = c; sb.Append($"{n}={c.threshold:0.00} ");
        }
        children.Sort((a, b) => a.threshold.CompareTo(b.threshold));
        tree.useAutomaticThresholds = false; tree.children = children.ToArray();
        EditorUtility.SetDirty(tree); EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
        float max = children.Max(c => c.threshold), minWalk = children.Where(c => c.threshold > .3f).Select(c => c.threshold).DefaultIfEmpty(1.4f).Min();
        foreach (var motion in UnityEngine.Object.FindObjectsByType<GuardMotion10>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { motion.SetGaitThresholds(minWalk, max); EditorUtility.SetDirty(motion); }

        // Tốc độ người chơi = tốc độ clip tương ứng => chân không trượt
        foreach (var g in UnityEngine.Object.FindObjectsByType<AlleyGame>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            Undo.RecordObject(g, "Bản 11 dáng đi"); g.realisticGait = true;
            g.realWalkSpeed = Mathf.Clamp(minWalk, 1.3f, 1.7f); g.realJogSpeed = Mathf.Clamp(max, 3.2f, 4.2f); EditorUtility.SetDirty(g);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Bản 11] Ngưỡng blend tree: " + sb);
    }

    // ===================================================================== 3. CHI TIẾT KHU PHỐ
    [MenuItem("NgoHem/Bản 11/3. Dựng chi tiết phố (cột điện, dây, đèn đường, xe máy, biển hiệu, điều hoà, ghế nhựa, thùng rác)", false, 13)]
    public static void Street() {
        PrepareImporters();
        var old = GameObject.Find("Ver11 / Street dressing"); if (old) Undo.DestroyObjectImmediate(old);
        var root = new GameObject("Ver11 / Street dressing"); Undo.RegisterCreatedObjectUndo(root, "Bản 11 phố");
        var report = StreetDressing11.Build(root.transform, PropDir, MatDir);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Bản 11] Phố: " + report);
    }

    // ===================================================================== 4. HỆ THỐNG CHẠY
    [MenuItem("NgoHem/Bản 11/4. Thời tiết + gió + quạ + mèo đen + tối ưu FPS", false, 14)]
    public static void Systems() {
        var old = GameObject.Find("Ver11 / Systems"); if (old) Undo.DestroyObjectImmediate(old);
        var go = new GameObject("Ver11 / Systems"); Undo.RegisterCreatedObjectUndo(go, "Bản 11 hệ thống");
        go.AddComponent<NightWeather11>(); var a = go.AddComponent<NightAnimals11>(); go.AddComponent<PerformanceGuard11>();
        var dressing = GameObject.Find("Ver11 / Street dressing");
        if (dressing) {
            a.perches = dressing.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Perch11")).ToArray();
            a.catSpots = dressing.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("CatSpot11")).ToArray();
        }
        // Cây có sẵn (Tree04) đã lắc theo NeighborhoodWind04; mưa dùng cùng hướng gió đó.
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[Bản 11] Đã thêm thời tiết, {a.crows} quạ, {a.cats} mèo đen, bộ giữ FPS (F9 đổi mức đồ hoạ, F10 xem FPS).");
    }

    // ===================================================================== 5. KIỂM TRA KÍCH THƯỚC
    [MenuItem("NgoHem/Bản 11/5. Kiểm tra kích thước như ngoài đời (báo cáo + sửa đồ rời)", false, 15)]
    public static void Audit() {
        var r = DimensionAudit11.Run(fixLooseFurniture: true);
        string path = Path.GetFullPath("../Verification/dimension-audit11.md");
        try { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, r); } catch { path = Path.GetFullPath("dimension-audit11.md"); File.WriteAllText(path, r); }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Bản 11] Báo cáo kích thước: " + path);
    }

    [MenuItem("NgoHem/Bản 11/6. Bake occlusion culling (giảm tải mạnh, chạy 2-10 phút)", false, 30)]
    public static void Occlusion() {
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
            var go = r.gameObject; if (go.GetComponentInParent<Rigidbody>() || go.GetComponentInParent<ApartmentDoor>() || go.GetComponentInParent<Animator>()) continue;
            var f = GameObjectUtility.GetStaticEditorFlags(go);
            if (r.bounds.size.magnitude > 3f) f |= StaticEditorFlags.OccluderStatic; f |= StaticEditorFlags.OccludeeStatic;
            GameObjectUtility.SetStaticEditorFlags(go, f);
        }
        StaticOcclusionCulling.smallestOccluder = 1.5f; StaticOcclusionCulling.smallestHole = .25f; StaticOcclusionCulling.backfaceThreshold = 90;
        StaticOcclusionCulling.Compute(); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Bản 11] Đã bake occlusion culling.");
    }
}
