// Bản 14d — CỬA THEO ẢNH THẬT HÀ NỘI.
// Menu: NgoHem › Bản 14 › 7. Lắp cửa theo ảnh thật (96 cửa + chớp cửa sổ)
//
// Cách làm (vì sao chọn vậy):
//  • KHÔNG thay object cửa cũ: mỗi ApartmentDoor giữ nguyên transform (= bản lề), collider và script mở/đóng/trượt.
//    Ta chỉ TẮT renderer cũ (tấm phẳng) và gắn mẫu cửa mới làm CON của chính transform đó -> cửa mới quay/trượt theo,
//    logic game không phải sửa một dòng nào.
//  • Mẫu cửa được co giãn cho khớp đúng khung hình hộp của cánh cũ (rộng/cao/dày đo trong hệ toạ độ của bản lề),
//    và xoay sao cho mốc HingeMark của mẫu nằm về phía bản lề thật (phía gần gốc transform nhất).
//    Dùng mốc thay vì đoán trục vì Blender->FBX->Unity đổi hệ toạ độ (đảo X), đoán sai là tay nắm nằm phía bản lề.
//  • Chạy lại nhiều lần được: lần sau xoá đúng các object "Door14_*" / "Map14Openings" do chính công cụ này tạo.
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class DoorKit14
{
    const string KitPath = "Assets/NgoHem/Art/Map07Repairs/Map14DoorKit.fbx";
    const string OpeningsPath = "Assets/NgoHem/Art/Map07Repairs/Map14Openings.fbx";
    const string Prefix = "Door14_";

    [MenuItem("NgoHem/Bản 14/7. Lắp cửa theo ảnh thật (96 cửa + chớp cửa sổ)")]
    public static void Run()
    {
        var kit = AssetDatabase.LoadAssetAtPath<GameObject>(KitPath);
        if (!kit) { Debug.LogError("[DoorKit14] Không thấy " + KitPath); return; }
        var report = new List<string>();
        int fitted = 0, skipped = 0;
        foreach (var door in Object.FindObjectsByType<ApartmentDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            // xoá bản lắp trước (chỉ object do công cụ này tạo)
            foreach (Transform ch in door.transform.Cast<Transform>().ToArray())
                if (ch.name.StartsWith(Prefix)) Object.DestroyImmediate(ch.gameObject);

            var olds = door.GetComponentsInChildren<MeshRenderer>(true).Where(r => !InKit(r.transform, door.transform)).ToList();
            var filters = olds.Select(r => r.GetComponent<MeshFilter>()).Where(f => f && f.sharedMesh).ToList();
            if (filters.Count == 0) { skipped++; report.Add("- BỎ QUA " + door.name + ": không có mesh cũ"); continue; }
            // thân cánh = mesh có khối bao lớn nhất (tay nắm/bản lề chrome, đen nhỏ hơn nhiều)
            // The chrome handle assembly has a bigger bounding volume than the leaf.
            // Match the leaf with its own collider before considering a fallback.
            var body = filters.OrderByDescending(f => f.GetComponent<BoxCollider>() != null)
                              .ThenByDescending(f => f.name.StartsWith("DoorLeaf_") || f.name.StartsWith("InteriorDoor05_"))
                              .ThenByDescending(f => Vol(BoundsIn(door.transform, f))).First();
            Bounds lb = BoundsIn(door.transform, body);

            string variant = PickVariant(door, olds);
            var srcRoot = FindDeep(kit.transform, "Kit_" + variant);
            if (!srcRoot) { skipped++; report.Add("- BỎ QUA " + door.name + ": kit thiếu " + variant); continue; }

            var inst = (GameObject)Object.Instantiate(srcRoot.gameObject, door.transform);
            inst.name = Prefix + variant;
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            if (!Fit(door.transform, inst.transform, variant, lb)) { Object.DestroyImmediate(inst); skipped++; report.Add("- BỎ QUA " + door.name + ": không đo được"); continue; }

            foreach (var r in olds) r.enabled = false;                   // tấm phẳng cũ: tắt hiển thị, giữ collider
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
            {
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);   // cửa động: không static batching
                r.shadowCastingMode = r.name.Contains("Hardware") || r.name.Contains("Padlock") || r.name.Contains("Glass")
                    ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
            fitted++;
        }
        report.Insert(0, $"Cửa đã lắp: {fitted}, bỏ qua: {skipped}");

        // chớp cửa sổ + khuôn + bậu + song sắt ô thoáng: đã ở toạ độ bản đồ -> con của B2 neighborhood tại gốc
        var map = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .FirstOrDefault(t => t.name.Contains("Hanoi B2 neighborhood"));
        var op = AssetDatabase.LoadAssetAtPath<GameObject>(OpeningsPath);
        if (map && op)
        {
            foreach (Transform ch in map.Cast<Transform>().ToArray()) if (ch.name == "Map14Openings") Object.DestroyImmediate(ch.gameObject);
            var o = (GameObject)PrefabUtility.InstantiatePrefab(op, map);
            o.name = "Map14Openings"; o.transform.localPosition = Vector3.zero; o.transform.localRotation = Quaternion.identity; o.transform.localScale = Vector3.one;
            foreach (var r in o.GetComponentsInChildren<MeshRenderer>())
            {
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI);
                if (r.name.Contains("IronBar")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // song mảnh: bóng chỉ tốn shadow map
            }
            report.Add("Chớp cửa sổ: đã thêm Map14Openings dưới " + map.name);
        }
        else report.Add("CHÚ Ý: không thấy " + (map ? OpeningsPath : "'Map07 / Hanoi B2 neighborhood'"));

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        System.IO.Directory.CreateDirectory("Verification/Ban14");
        System.IO.File.WriteAllText("Verification/Ban14/cua.md", "# Bản 14d — cửa\n\n" + string.Join("\n", report) + "\n");
        Debug.Log("[DoorKit14] " + report[0] + " — chi tiết: Verification/Ban14/cua.md");
    }

    static bool InKit(Transform t, Transform stop)
    {
        for (; t && t != stop; t = t.parent) if (t.name.StartsWith(Prefix)) return true;
        return false;
    }

    // Màu cửa căn hộ theo ảnh thật: chủ yếu xanh lá, có xanh dương, nâu gỗ; giữ ý đồ màu cũ nếu cửa cũ là Teal/Wood
    static string PickVariant(ApartmentDoor d, List<MeshRenderer> olds)
    {
        string n = d.name + " " + string.Join(" ", olds.Select(r => r.name));
        if (n.Contains("Bathroom")) return "Door_Bath_cream";
        if (n.Contains("Bedroom") || n.Contains("InteriorDoor")) return "Door_Inner_cream";
        if (n.Contains("Teal")) return "Door_Entry_green";
        int h = 1;
        foreach (char c in (d.roomNumber + d.name)) h = (h * 31 + c) & 3;
        if (n.Contains("Wood")) return h == 0 ? "Door_Entry_blue" : "Door_Entry_brown";
        return h < 2 ? "Door_Entry_green" : h == 2 ? "Door_Entry_blue" : "Door_Entry_brown";
    }

    static bool Fit(Transform door, Transform kit, string variant, Bounds lb)
    {
        var bodyT = kit.Cast<Transform>().FirstOrDefault(t => t.name == variant && t.GetComponent<MeshFilter>());
        var hinge = FindDeep(kit, variant + "_HingeMark"); var top = FindDeep(kit, variant + "_TopMark");
        if (!bodyT || !hinge || !top) return false;
        Bounds kb = BoundsIn(kit, bodyT.GetComponent<MeshFilter>());

        // trục trong hệ của bản lề (door): cao = trục gần phương thẳng đứng thế giới; rộng = trục ngang dài hơn
        Vector3 upL = door.InverseTransformDirection(Vector3.up);
        int dh = MaxAbs(upL); int[] rest = Others(dh);
        int dw = lb.size[rest[0]] >= lb.size[rest[1]] ? rest[0] : rest[1]; int dt = 3 - dh - dw;
        float hingeSign = Mathf.Abs(lb.min[dw]) <= Mathf.Abs(lb.max[dw]) ? -1f : 1f;   // đầu gần gốc transform = bản lề
        Vector3 A = Axis(dw) * hingeSign, B = Axis(dh) * Mathf.Sign(upL[dh]);

        // trục trong hệ của mẫu: theo mốc HingeMark / TopMark
        Vector3 hp = kit.InverseTransformPoint(hinge.position) - kb.center, tp = kit.InverseTransformPoint(top.position) - kb.center;
        int kw = MaxAbs(hp), kh = MaxAbs(tp); if (kw == kh) return false; int kt = 3 - kw - kh;
        Vector3 a = Axis(kw) * Mathf.Sign(hp[kw]), b = Axis(kh) * Mathf.Sign(tp[kh]);

        Quaternion q = Quaternion.LookRotation(Vector3.Cross(A, B), B) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(a, b), b));
        Vector3 s = Vector3.one;
        s[kw] = lb.size[dw] / kb.size[kw]; s[kh] = lb.size[dh] / kb.size[kh]; s[kt] = Mathf.Max(.6f, lb.size[dt] / kb.size[kt]);
        kit.localRotation = q; kit.localScale = s;
        kit.localPosition = lb.center - q * Vector3.Scale(s, kb.center);
        return true;
    }

    static Bounds BoundsIn(Transform space, MeshFilter f)
    {
        var mb = f.sharedMesh.bounds; var t = f.transform; bool first = true; var b = new Bounds();
        for (int i = 0; i < 8; i++)
        {
            var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            var p = space.InverseTransformPoint(t.TransformPoint(c));
            if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
        }
        return b;
    }
    static float Vol(Bounds b) => b.size.x * b.size.y * b.size.z + b.size.sqrMagnitude * .001f;
    static int MaxAbs(Vector3 v) => Mathf.Abs(v.x) >= Mathf.Abs(v.y) && Mathf.Abs(v.x) >= Mathf.Abs(v.z) ? 0 : Mathf.Abs(v.y) >= Mathf.Abs(v.z) ? 1 : 2;
    static int[] Others(int i) => i == 0 ? new[] { 1, 2 } : i == 1 ? new[] { 0, 2 } : new[] { 0, 1 };
    static Vector3 Axis(int i) { var v = Vector3.zero; v[i] = 1; return v; }
    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
        return null;
    }
}
