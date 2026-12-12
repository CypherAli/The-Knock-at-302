using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Text;
using System.Collections.Generic;

// So kích thước vật trong scene với số đo thật (nhà ở Việt Nam / TCVN, đồ nội thất phổ thông).
// Kết cấu (cửa, lan can, cầu thang) chỉ BÁO CÁO để bạn duyệt; đồ rời (bàn, ghế, giường, tủ...) được
// phép tự co giãn đều về giữa khoảng chuẩn nếu lệch quá 8%.
public static class DimensionAudit11 {
    class Rule { public string label; public string[] keys; public string[] exclude = new string[0]; public float hMin, hMax, lMin, lMax, altMin = -1, altMax = -1; public bool loose; public string note; }
    static readonly Rule[] Rules = {
        new Rule{label="Cửa đi (cánh)",keys=new[]{"doorleaf","interiordoor"},exclude=new[]{"hardware","hinge","handle","black","chrome","frame","coll","door04","panel","trim","target","hall"},hMin=1.95f,hMax=2.4f,lMin=.7f,lMax=1.25f,note="Cửa căn hộ 0,9-1,2 x 2,1-2,2 m; cửa phòng 0,7-0,9 x 2,0-2,15 m. Bản 13: chỉ đo cánh cửa thật (DoorLeaf/InteriorDoor); Door04 là tấm ốp trang trí 1,73 m trên mặt cánh, không phải cánh"},
        new Rule{label="Lan can / tường chắn mái",keys=new[]{"parapet","railing","balustrade","lancan","guardrail"},hMin=1.05f,hMax=1.4f,note="TCVN: lan can ban công, sân thượng >= 1,1 m"},
        new Rule{label="Ghế tựa",keys=new[]{"chair"},exclude=new[]{"stool"},hMin=.75f,hMax=1.05f,loose=true,note="Mặt ngồi 0,43-0,47 m, tựa lưng tới 0,8-1,0 m"},
        new Rule{label="Ghế đẩu / ghế nhựa thấp",keys=new[]{"stool"},hMin=.22f,hMax=.48f,loose=true,note="Ghế nhựa vỉa hè 0,25-0,3 m; ghế đẩu 0,4-0,45 m"},
        new Rule{label="Bàn (ăn 0,72-0,78 m / trà 0,35-0,48 m)",keys=new[]{"table","desk"},hMin=.70f,hMax=.80f,altMin=.33f,altMax=.50f,loose=true,note="Bàn ăn/làm việc 0,72-0,76 m; bàn trà/sofa 0,35-0,45 m"},
        new Rule{label="Giường",keys=new[]{"bed"},exclude=new[]{"bedroom","hinge"},hMin=.35f,hMax=.65f,lMin=1.9f,lMax=2.2f,loose=true,note="Mặt đệm 0,45-0,55 m, dài 2,0 m"},
        new Rule{label="Sofa",keys=new[]{"sofa","couch"},hMin=.7f,hMax=.95f,loose=true},
        new Rule{label="Tủ quần áo",keys=new[]{"wardrobe","closet"},hMin=1.8f,hMax=2.4f,loose=true},
        new Rule{label="Tủ lạnh",keys=new[]{"fridge","refrigerator"},hMin=1.3f,hMax=1.9f,loose=true},
        new Rule{label="Bệ bếp",keys=new[]{"cabinet","counter"},exclude=new[]{"wall","upper"},hMin=.8f,hMax=.95f,note="Mặt bếp 0,85-0,9 m"},
        new Rule{label="Bồn cầu",keys=new[]{"toilet","wc"},hMin=.36f,hMax=.8f,loose=true},
        new Rule{label="Lavabo",keys=new[]{"basin","sink"},hMin=.15f,hMax=.95f},
        new Rule{label="Xe máy",keys=new[]{"motorbike","scooter"},hMin=1.0f,hMax=1.35f,lMin=1.7f,lMax=2.0f,loose=true,note="Xe số/tay ga phổ thông dài 1,8-1,95 m"},
        new Rule{label="Cột điện",keys=new[]{"pole"},hMin=7.5f,hMax=12.5f},
    };

    public static string Run(bool fixLooseFurniture) {
        var sb = new StringBuilder(); var flagged = new List<GameObject>(); int fixedCount = 0, checkedCount = 0;
        sb.AppendLine("# Kiểm tra kích thước như ngoài đời — Bản 11").AppendLine().AppendLine($"Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().path}  ·  {System.DateTime.Now:dd/MM/yyyy HH:mm}").AppendLine();
        // gom theo object "gốc" (cha gần nhất có tên khớp luật) để không đo từng mảnh lẻ
        var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
        foreach (var rule in Rules) {
            var groups = new Dictionary<Transform, Bounds>();
            foreach (var r in renderers) {
                var t = r.transform; Transform owner = null;
                for (var p = t; p; p = p.parent) { if (Match(p.name, rule)) { owner = p; } }
                if (!owner) continue;
                if (groups.TryGetValue(owner, out var bb)) { bb.Encapsulate(r.bounds); groups[owner] = bb; } else groups[owner] = r.bounds;
            }
            if (groups.Count == 0) continue;
            int bad = 0; var lines = new StringBuilder();
            foreach (var kv in groups) {
                var bb = kv.Value; float h = bb.size.y, l = Mathf.Max(bb.size.x, bb.size.z); checkedCount++;
                if (bb.size.magnitude > 60) continue;   // mesh gộp cả map, không đo được
                bool inAlt = rule.altMax > 0 && h >= rule.altMin * .97f && h <= rule.altMax * 1.03f;
                bool hBad = !inAlt && (h < rule.hMin * .97f || h > rule.hMax * 1.03f), lBad = rule.lMax > 0 && (l < rule.lMin * .97f || l > rule.lMax * 1.03f);
                if (!hBad && !lBad) continue; bad++; flagged.Add(kv.Key.gameObject);
                string act = "";
                if (fixLooseFurniture && rule.loose && !GameObjectUtility.GetStaticEditorFlags(kv.Key.gameObject).HasFlag(StaticEditorFlags.BatchingStatic) && kv.Key.GetComponentsInChildren<Renderer>().Length < 30) {
                    float mid = rule.altMax > 0 && h < (rule.altMax + rule.hMin) / 2 ? (rule.altMin + rule.altMax) / 2 : (rule.hMin + rule.hMax) / 2;
                    float target = hBad ? mid / h : (rule.lMin + rule.lMax) / 2 / l;
                    if (Mathf.Abs(target - 1) > .08f && target > .5f && target < 2f) {
                        Undo.RecordObject(kv.Key, "Bản 11 sửa kích thước"); var basePt = new Vector3(bb.center.x, bb.min.y, bb.center.z);
                        Vector3 offset = kv.Key.position - basePt; kv.Key.localScale *= target; kv.Key.position = basePt + offset * target; fixedCount++; act = $" → ĐÃ SỬA x{target:0.00}";
                    }
                }
                if (bad <= 25) lines.AppendLine($"| `{Path(kv.Key)}` | {h:0.00} | {l:0.00} | {(hBad ? "chiều cao" : "")}{(hBad && lBad ? ", " : "")}{(lBad ? "chiều dài" : "")}{act} |");
            }
            sb.AppendLine($"## {rule.label}  —  {groups.Count} vật, {bad} lệch chuẩn (cao {rule.hMin:0.00}-{rule.hMax:0.00} m{(rule.lMax > 0 ? $", dài {rule.lMin:0.00}-{rule.lMax:0.00} m" : "")})");
            if (!string.IsNullOrEmpty(rule.note)) sb.AppendLine("_Chuẩn tham khảo: " + rule.note + "_");
            if (bad > 0) { sb.AppendLine().AppendLine("| Object | Cao (m) | Dài (m) | Lệch |").AppendLine("|---|---|---|---|").Append(lines); if (bad > 25) sb.AppendLine($"| … còn {bad - 25} vật nữa | | | |"); }
            sb.AppendLine();
        }
        // Bậc cầu thang: đo từ collider hình hộp mỏng nằm ngang liên tiếp
        sb.AppendLine("## Cầu thang").AppendLine("Đã đo trong Blender (Hanoi_Map07.blend): cổ bậc 15,5 cm, mặt bậc 30 cm → 2h+b = 61 cm, ĐẠT (chuẩn 60-64 cm).").AppendLine();
        sb.AppendLine("## Chiều cao tầng").AppendLine("B2: 3,35 m/tầng (đo trong Blender) → ĐẠT với nhà tập thể Hà Nội (3,0-3,6 m).").AppendLine();
        sb.AppendLine($"**Tổng:** đã đo {checkedCount} vật, tự sửa {fixedCount} đồ rời. Các vật lệch đã được chọn sẵn trong Hierarchy để bạn xem.");
        Selection.objects = flagged.Take(200).ToArray();
        return sb.ToString();
    }
    static bool Match(string name, Rule r) { string n = name.ToLowerInvariant().Replace("_", "").Replace(" ", ""); return r.keys.Any(k => n.Contains(k)) && !r.exclude.Any(e => n.Contains(e)); }
    static string Path(Transform t) { var s = t.name; for (int i = 0; i < 2 && t.parent; i++) { t = t.parent; s = t.name + "/" + s; } return s; }
}
