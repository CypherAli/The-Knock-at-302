using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class GuardDetail
{
    const string Art = "Assets/NgoHem/Ver11/Art/";
    public static void BuildHairLevels(GameObject guard)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "GuardHairDistance.fbx");
        if (!model) throw new InvalidOperationException("Thiếu lưới tóc nhìn xa.");
        var original = guard.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var bones = guard.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name);
        var near = new System.Collections.Generic.List<Renderer>();
        var far = new System.Collections.Generic.List<Renderer>();
        foreach (var src in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var sourceName = src.name.Replace("_Distance", "");
            var high = original.Single(r => r.name == sourceName);
            var obj = new GameObject(src.name);
            obj.layer = high.gameObject.layer;
            obj.transform.SetParent(high.transform, false);
            var low = obj.AddComponent<SkinnedMeshRenderer>();
            low.sharedMesh = src.sharedMesh;
            low.bones = src.bones.Select(b => bones[b.name].Single()).ToArray();
            low.rootBone = high.rootBone;
            low.localBounds = high.localBounds;
            low.sharedMaterials = high.sharedMaterials;
            low.quality = SkinQuality.Bone4;
            low.skinnedMotionVectors = false;
            low.updateWhenOffscreen = false;
            low.shadowCastingMode = high.shadowCastingMode;
            near.Add(high);
            far.Add(low);
        }
        if (far.Count != 2) throw new InvalidOperationException("Cần hai lưới tóc nhìn xa.");
        var group = guard.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.1f, near.ToArray()), new LOD(0f, far.ToArray()) });
        group.RecalculateBounds();
    }

    public static void PrepareHands(GuardMotion10 motion)
    {
        var hands = motion.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "GuardHands");
        motion.leftViewMesh = SaveHand(hands, "Left");
        motion.rightViewMesh = SaveHand(hands, "Right");
        EditorUtility.SetDirty(motion);
    }

    static Mesh SaveHand(SkinnedMeshRenderer hands, string side)
    {
        var path = Art + "ViewHand" + side + ".asset";
        var mesh = GuardMotion10.HalfHand(hands, side);
        if (mesh.GetIndexCount(0) == 0) throw new InvalidOperationException("Bàn tay rỗng: " + side);
        var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (stored)
        {
            EditorUtility.CopySerialized(mesh, stored);
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(stored);
        }
        else { AssetDatabase.CreateAsset(mesh, path); stored = mesh; }
        return stored;
    }
}
