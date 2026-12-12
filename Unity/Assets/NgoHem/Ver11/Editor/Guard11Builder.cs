using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using System.Collections.Generic;

// Bản 11b: nhân vật Guard11 = Model08 đã sửa tỷ lệ (bắp tay 0,187H, vai 0,79H) + trang phục + tóc gáy dài
// + xương vật lý (tóc gáy 3, vạt áo 6x3). Dựng prefab Humanoid dùng chung Animator của Guard10 rồi thay vào scene.
public static class Guard11Builder {
    public const string Fbx = "Assets/NgoHem/Ver11/Art/Guard11.fbx", PrefabPath = "Assets/NgoHem/Ver11/Guard11.prefab";
    const string Controller = "Assets/NgoHem/Guard10/Guard10.controller", G10Prefab = "Assets/NgoHem/Prefabs/Guard10.prefab", OldMats = "Assets/NgoHem/Guard08Materials/";

    static Dictionary<HumanBodyBones, string> Mixamo() {
        var m = new Dictionary<HumanBodyBones, string> {
            [HumanBodyBones.Hips] = "Hips", [HumanBodyBones.Spine] = "Spine", [HumanBodyBones.Chest] = "Spine1", [HumanBodyBones.UpperChest] = "Spine2",
            [HumanBodyBones.Neck] = "Neck", [HumanBodyBones.Head] = "Head", [HumanBodyBones.Jaw] = "Jaw", [HumanBodyBones.LeftEye] = "LeftEye", [HumanBodyBones.RightEye] = "RightEye" };
        foreach (var s in new[] { "Left", "Right" }) {
            void A(string h, string b) => m[(HumanBodyBones)Enum.Parse(typeof(HumanBodyBones), s + h)] = s + b;
            A("Shoulder", "Shoulder"); A("UpperArm", "Arm"); A("LowerArm", "ForeArm"); A("Hand", "Hand");
            A("UpperLeg", "UpLeg"); A("LowerLeg", "Leg"); A("Foot", "Foot"); A("Toes", "ToeBase");
            string[] f = { "Thumb", "Index", "Middle", "Ring", "Little" }; string[] mx = { "Thumb", "Index", "Middle", "Ring", "Pinky" }; string[] seg = { "Proximal", "Intermediate", "Distal" };
            for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) A(f[i] + seg[j], "Hand" + mx[i] + (j + 1));
        }
        return m.ToDictionary(k => k.Key, k => "mixamorig:" + k.Value);
    }

    static Avatar Humanoid() {
        var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        if (imp.animationType == ModelImporterAnimationType.Human && imp.userData == "Guard11_v5") { var c = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault(a => a.isHuman && a.isValid); if (c) return c; }
        imp.animationType = ModelImporterAnimationType.Generic; imp.importAnimation = false; imp.optimizeGameObjects = false; imp.importBlendShapes = true;   // Bản 12b: cần blendshape nếp gấp (Fold_*)
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; imp.materialLocation = ModelImporterMaterialLocation.InPrefab; imp.SaveAndReimport();
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx); var o = UnityEngine.Object.Instantiate(asset);
        try {
            var all = o.GetComponentsInChildren<Transform>(true); var present = new HashSet<string>(all.Select(t => t.name)); var desc = imp.humanDescription;
            desc.human = Mixamo().Where(x => present.Contains(x.Value)).Select(x => new HumanBone { boneName = x.Value, humanName = HumanTrait.BoneName[(int)x.Key], limit = new HumanLimit { useDefaultValues = true } }).ToArray();
            desc.skeleton = all.Where(t => t == o.transform || !t.GetComponent<Renderer>()).Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
            desc.armStretch = .05f; desc.legStretch = .05f; desc.upperArmTwist = .5f; desc.lowerArmTwist = .5f; desc.upperLegTwist = .5f; desc.lowerLegTwist = .5f; desc.feetSpacing = 0; desc.hasTranslationDoF = false;
            imp.animationType = ModelImporterAnimationType.Human; imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; imp.humanDescription = desc; imp.userData = "Guard11_v5"; imp.SaveAndReimport();
        } finally { UnityEngine.Object.DestroyImmediate(o); }
        var av = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault(a => a.isHuman && a.isValid);
        if (!av) throw new Exception("Avatar Humanoid của Guard11 không hợp lệ — xem Console.");
        return av;
    }

    [MenuItem("NgoHem/Bản 11/1. Dựng nhân vật Guard11 (tỷ lệ chuẩn, tóc gáy dài, vật lý) và thay vào scene", false, 10)]
    public static void BuildAndSwap() {
        var prefab = BuildPrefab(); if (!prefab) return;
        int n = Swap(prefab); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[Bản 11] Guard11 đã thay cho {n} nhân vật (bản Guard10 cũ chỉ bị tắt). Play rồi nhìn gương/góc thứ ba để kiểm tra.");
    }

    public static GameObject BuildPrefab() {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(Fbx)) { Debug.LogError("[Bản 11] Thiếu " + Fbx); return null; }
        var avatar = Humanoid(); var mats11 = NgoHem11Setup.MaterialSet();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); inst.name = "Guard11 / animated guard";
        try {
            // vật liệu: đồ mới dùng M11_*, đầu/mắt/tóc/tay dùng lại vật liệu Guard08 đã chỉnh trong dự án
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) {
                r.sharedMaterials = r.sharedMaterials.Select(m => {
                    if (!m) return m; var mapped = NgoHem11Setup.Remap(m, mats11); if (mapped != m) return mapped;
                    string safe = string.Concat(m.name.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_'));
                    return AssetDatabase.LoadAssetAtPath<Material>(OldMats + safe + ".mat") ?? m;
                }).ToArray();
                if (r is SkinnedMeshRenderer sk) { sk.updateWhenOffscreen = false; sk.quality = SkinQuality.Bone4; sk.skinnedMotionVectors = false; }
                if (r.name.Contains("Button") || r.name.Contains("Lapel") || r.name.Contains("Brows") || r.name.Contains("Lash") || r.name.Contains("LidRim") || r.name.Contains("Buckle")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var anim = inst.GetComponent<Animator>(); if (!anim) anim = inst.AddComponent<Animator>(); anim.avatar = avatar;
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Controller); anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (!inst.GetComponent<GuardCharacter01>()) inst.AddComponent<GuardCharacter01>().animate = false;
            // mắt + lớp (layer) lấy từ Guard10 cũ để góc nhìn thứ nhất/gương hoạt động như trước
            int bodyLayer = inst.layer;
            bool eyes12 = inst.GetComponentsInChildren<Renderer>(true).Any(r => r.name.StartsWith("Guard12_EyeBall"));   // Bản 12c có nhãn cầu riêng
            if (System.IO.File.Exists(G10Prefab)) {
                var g10 = PrefabUtility.LoadPrefabContents(G10Prefab);
                try {
                    var hands10 = g10.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.name == "GuardHands"); if (hands10) bodyLayer = hands10.gameObject.layer;
                    var bones = inst.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                    foreach (var eye in g10.GetComponentsInChildren<Renderer>(true).Where(r => !eyes12 && r.name.StartsWith("Guard10_Eye"))) {
                        if (!eye.transform.parent || !bones.TryGetValue(eye.transform.parent.name, out var b)) continue;
                        var copy = UnityEngine.Object.Instantiate(eye.gameObject, b, false); copy.name = eye.name;
                        foreach (var old in inst.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Guard06_Eye"))) old.gameObject.SetActive(false);
                    }
                } finally { PrefabUtility.UnloadPrefabContents(g10); }
            }
            var headRoot = inst.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Guard06_HeadRoot");
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                r.gameObject.layer = (headRoot && r.transform.IsChildOf(headRoot)) || r.name.Contains("Hair") ? 28 : bodyLayer;
            GuardDetail.BuildHairLevels(inst);
            if (eyes12) SetupEyes12(inst);
            var spring = inst.GetComponent<SpringBones11>(); if (!spring) spring = inst.AddComponent<SpringBones11>(); spring.SetupGuard11(inst.transform);
            if (!inst.GetComponent<ClothFolds12>()) inst.AddComponent<ClothFolds12>();   // nếp gấp động theo góc khớp
            System.IO.Directory.CreateDirectory("Assets/NgoHem/Ver11");
            var prefab = PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath);
            Debug.Log($"[Bản 11] Prefab Guard11: {inst.GetComponentsInChildren<Renderer>(true).Length} renderer, {spring.chains.Count} chuỗi vật lý, avatar {(avatar.isValid ? "hợp lệ" : "LỖI")}.");
            return prefab;
        } finally { UnityEngine.Object.DestroyImmediate(inst); }
    }

    static int Swap(GameObject prefab) {
        int n = 0; var scene = EditorSceneManager.GetActiveScene();
        var activePlayers = UnityEngine.Object.FindObjectsByType<AlleyGame>(FindObjectsSortMode.None);
        foreach (var player in activePlayers) {
            Component oldMotion = player.GetComponentInChildren<GuardMotion10>();
            if (!oldMotion) oldMotion = player.GetComponentInChildren<GuardMotion09>();
            if (!oldMotion) throw new InvalidOperationException("Không tìm thấy nhân vật cũ trong scene.");
            var oldGo = oldMotion.gameObject; if (oldGo.scene != scene || !oldGo.activeInHierarchy || oldGo.name.StartsWith("Guard11")) continue;
            var newGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); Undo.RegisterCreatedObjectUndo(newGo, "Guard11");
            newGo.transform.SetParent(oldGo.transform.parent, false);
            newGo.transform.localPosition = oldGo.transform.localPosition; newGo.transform.localRotation = oldGo.transform.localRotation; newGo.transform.localScale = oldGo.transform.localScale;
            newGo.transform.SetSiblingIndex(oldGo.transform.GetSiblingIndex() + 1); newGo.layer = oldGo.layer;
            var map = new Dictionary<UnityEngine.Object, UnityEngine.Object> { [oldGo] = newGo, [oldGo.transform] = newGo.transform };
            foreach (var comp in oldGo.GetComponents<Component>()) {
                if (!comp || comp is Transform || comp is SkinnedMeshRenderer || comp is GuardMotion09) continue;
                var t = comp.GetType(); var nc = newGo.GetComponent(t); if (!nc) nc = newGo.AddComponent(t);   // (Editor trả về "fake null" nên không dùng ??)
                if (comp is Animator oa) { var na = (Animator)nc; if (oldMotion is GuardMotion10 && oa.runtimeAnimatorController) na.runtimeAnimatorController = oa.runtimeAnimatorController; na.cullingMode = oa.cullingMode; }
                else EditorUtility.CopySerialized(comp, nc);
                map[comp] = nc;
            }
            var playerMotion = newGo.GetComponent<GuardMotion10>();
            if (!playerMotion) playerMotion = newGo.AddComponent<GuardMotion10>();
            playerMotion.game = player;
            playerMotion.lensShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/NgoHem/Shaders/FlashlightLens10.shader");
            player.useAnimationSteps = true;
            GuardDetail.PrepareHands(playerMotion);
            var byName = newGo.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            foreach (var t in oldGo.GetComponentsInChildren<Transform>(true)) if (byName.TryGetValue(t.name, out var nt) && !map.ContainsKey(t)) { map[t] = nt; map[t.gameObject] = nt.gameObject; }
            // nối lại mọi tham chiếu trong scene đang trỏ vào nhân vật cũ
            int fixedRefs = 0;
            foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (!mb || mb.transform.IsChildOf(oldGo.transform)) continue;
                var so = new SerializedObject(mb); var it = so.GetIterator(); bool changed = false;
                while (it.Next(true)) if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue && map.TryGetValue(it.objectReferenceValue, out var repl)) { it.objectReferenceValue = repl; changed = true; fixedRefs++; }
                if (changed) so.ApplyModifiedProperties();
            }
            Undo.RecordObject(oldGo, "Guard11"); oldGo.SetActive(false); oldGo.tag = "EditorOnly"; oldGo.name += " (cũ — Bản 11 đã thay)"; n++;
            Debug.Log($"[Bản 11] {oldGo.name}: nối lại {fixedRefs} tham chiếu sang Guard11.");
        }
        return n;
    }

    // ===================================================================== Bản 12c: vật liệu mắt
    // Mống mắt: Standard + normal map (sợi xơ nổi), độ bóng 0,62 (bề mặt ướt nhưng nằm dưới giác mạc).
    // Giác mạc: kính gần trong suốt (alpha 0,05, bóng 0,97) — chính lớp này tạo "ánh mắt" phản chiếu đèn.
    // Lông mi: bạch kim hơi tím lạnh, cùng tông tóc trắng; không đổ bóng (sợi quá mảnh, bóng chỉ gây nhiễu).
    const string EyeTexDir = "Assets/NgoHem/Ver11/Art/Textures/";
    static Material LoadOrCreateMat(string path) {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        return m;
    }
    static void SetupEyes12(GameObject inst) {
        if (AssetImporter.GetAtPath(EyeTexDir + "T12_EyeIris_N.png") is TextureImporter tn && tn.textureType != TextureImporterType.NormalMap) { tn.textureType = TextureImporterType.NormalMap; tn.SaveAndReimport(); }
        
        var iris = LoadOrCreateMat("Assets/NgoHem/Ver11/M12_EyeIris.mat");
        iris.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(EyeTexDir + "T12_EyeIris.png"));
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(EyeTexDir + "T12_EyeIris_N.png");
        if (nrm) { iris.SetTexture("_BumpMap", nrm); iris.SetFloat("_BumpScale", .6f); iris.EnableKeyword("_NORMALMAP"); }
        iris.color = Color.white; iris.SetFloat("_Glossiness", .62f); iris.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(iris);
        var cornea = LoadOrCreateMat("Assets/NgoHem/Ver11/M12_Cornea.mat");
        cornea.SetFloat("_Mode", 3f); cornea.SetOverrideTag("RenderType", "Transparent");
        cornea.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One); cornea.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); cornea.SetInt("_ZWrite", 0);
        cornea.DisableKeyword("_ALPHATEST_ON"); cornea.DisableKeyword("_ALPHABLEND_ON"); cornea.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        cornea.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        cornea.color = new Color(1f, 1f, 1f, .05f); cornea.SetFloat("_Glossiness", .97f); cornea.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(cornea);
        var lash = LoadOrCreateMat("Assets/NgoHem/Ver11/M12_LashSilver.mat");
        lash.color = new Color(.80f, .81f, .88f); lash.SetFloat("_Glossiness", .35f); lash.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(lash);
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) {
            if (r.name.StartsWith("Guard12_EyeBall")) r.sharedMaterial = iris;
            else if (r.name.StartsWith("Guard06_Eye_")) { r.sharedMaterial = cornea; r.gameObject.SetActive(true); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            else if (r.name.StartsWith("Guard12_Lashes")) { r.sharedMaterial = lash; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
        AssetDatabase.SaveAssets();
    }
}
