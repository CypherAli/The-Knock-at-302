using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class Ngo13Release
{
    [Serializable] class RailData { public RailBox[] colliders; }
    [Serializable] class RailBox { public string name; public float[] center, size; }
    const string Rails = "Assets/NgoHem/Art/Map07Repairs/Map07Guardrails12";
    static Vector3 Vector(float[] v) => new Vector3(v[0], v[1], v[2]);

    static void AddRails()
    {
        var map = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Single(t => t.name == "Map07 / Hanoi B2 neighborhood");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Rails + ".fbx");
        var rails = (GameObject)PrefabUtility.InstantiatePrefab(model, map);
        var iron = AssetDatabase.LoadAssetAtPath<Material>("Assets/NgoHem/Map05Materials/Iron.mat");
        foreach (var r in rails.GetComponentsInChildren<MeshRenderer>())
        {
            if (iron) r.sharedMaterial = iron;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }
        var data = JsonUtility.FromJson<RailData>(File.ReadAllText(Rails + ".json"));
        foreach (var box in data.colliders)
        {
            var obj = new GameObject(box.name);
            obj.transform.SetParent(map, false);
            obj.transform.position = Vector(box.center);
            obj.AddComponent<BoxCollider>().size = Vector(box.size);
        }
    }

    [MenuItem("NgoHem/Build Windows - Ngo 13")]
    public static void Build()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Hãy lưu scene và thoát Play trước khi build.");
        Directory.SetCurrentDirectory(Path.GetFullPath(Application.dataPath + "/.."));
        Directory.CreateDirectory(Path.Combine(Path.GetFullPath(Application.dataPath + "/../.."), "Verification"));
        EditorSceneManager.OpenScene(Map08Builder.ScenePath);
        if (!Object.FindAnyObjectByType<PerformanceGuard11>())
        {
            // The supplied Map08 scene is the Map07 base. Assemble the cast on the first build.
            if (!Object.FindAnyObjectByType<NPCDirector12>()) Map08Builder.BuildScene();
            if (!Object.FindAnyObjectByType<NPCDirector12>() || !Object.FindAnyObjectByType<CastGallery12>())
                throw new InvalidOperationException("Chưa dựng được nhóm NPC của Map08.");
            Guard11Builder.BuildAndSwap();
            NgoHem11Setup.Gait();
            Physics.SyncTransforms();
            NgoHem11Setup.Street();
            NgoHem11Setup.Systems();
            AddRails();
        }
        AlleyFinish.Apply();
        GarmentJoints13.Apply();
        var motion = Object.FindObjectsByType<GuardMotion10>(FindObjectsSortMode.None).Single();
        if (!motion.GetComponent<Animator>().avatar.isHuman || !motion.leftViewMesh || !motion.rightViewMesh ||
            !motion.GetComponent<LODGroup>() || !motion.GetComponent<ClothFolds12>() ||
            motion.GetComponent<SpringBones11>().chains.Count == 0)
            throw new InvalidOperationException("Thiếu dữ liệu nhân vật. Xem Build.log.");
        var scene = EditorSceneManager.GetActiveScene();
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Không lưu được scene.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene.path, true) };
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        AssetDatabase.SaveAssets();
        var exe = Path.GetFullPath(Path.Combine(Application.dataPath,"../../Windows/Ngo13.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(exe));
        var build = BuildPipeline.BuildPlayer(new[] { scene.path }, exe, BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (build.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Build Windows thất bại: " + build.summary.result);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(exe), "build-ok.txt"), build.summary.totalSize.ToString());
        Debug.Log("NGO13_BUILD_OK " + exe);
    }
}



