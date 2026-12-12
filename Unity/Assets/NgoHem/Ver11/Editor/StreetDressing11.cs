using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;

// Đặt chi tiết phố Hà Nội lên map có sẵn, theo quy tắc ngoài đời. Chạy trong Editor, kết quả được
// lưu vào scene như object tĩnh (static batching + LOD cull) nên lúc chơi gần như không tốn CPU.
public static class StreetDressing11 {
    const int Seed = 1311;
    const int Mask = ~((1 << 2) | (1 << 26) | (1 << 28) | (1 << 29) | (1 << 30));   // bỏ IgnoreRaycast + lớp nhân vật/gương
    class Cell { public Vector3 p; public float[] wall = new float[8]; public Vector3[] wallHit = new Vector3[8]; public Vector3[] wallNormal = new Vector3[8]; public float width; public int near; public float nearDist; }
    static readonly Vector3[] Dir8 = Enumerable.Range(0, 8).Select(i => Quaternion.Euler(0, i * 45, 0) * Vector3.forward).ToArray();
    static System.Random rng; static Transform root;
    static readonly List<Vector3> taken = new List<Vector3>();

    public static string Build(Transform parent, string propDir, string matDir) {
        rng = new System.Random(Seed); root = parent; taken.Clear();
        GameObject Load(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(propDir + n + ".fbx");
        var bike = Load("Motorbike11_Wave"); var pole = Load("Pole11_Concrete"); var stool = Load("Stool11_Red"); var ac = Load("AC11_Outdoor"); var bin = Load("Bin11_Green120L");
        if (!bike || !pole) return "THIẾU model trong " + propDir;

        // ---------- 1. vùng map + cao độ mặt đường
        var cols = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.enabled && !c.isTrigger && !c.GetComponentInParent<AlleyGame>()).ToArray();
        if (cols.Length == 0) return "scene không có collider";
        var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
        float top = b.max.y + 5;
        var heights = new List<float>();
        for (int i = 0; i < 1500; i++) {
            var o = new Vector3(Mathf.Lerp(b.min.x, b.max.x, R()), top, Mathf.Lerp(b.min.z, b.max.z, R()));
            if (Physics.Raycast(o, Vector3.down, out var h, top - b.min.y + 1, Mask, QueryTriggerInteraction.Ignore) && h.normal.y > .9f) heights.Add(h.point.y);
        }
        if (heights.Count == 0) throw new System.InvalidOperationException("Không tìm thấy mặt đường để đặt đạo cụ.");
        float groundY = heights.GroupBy(y => Mathf.Round(y * 4) / 4).OrderByDescending(g => g.Count()).First().Key;   // độ cao phổ biến nhất = mặt ngõ

        // ---------- 2. lưới 1 m các ô ngoài trời ở cao độ mặt đường
        var cells = new List<Cell>();
        for (float x = b.min.x + .5f; x < b.max.x; x += 1f)
            for (float z = b.min.z + .5f; z < b.max.z; z += 1f) {
                if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out var h, top - b.min.y + 1, Mask, QueryTriggerInteraction.Ignore)) continue;
                if (h.normal.y < .9f || Mathf.Abs(h.point.y - groundY) > .45f) continue;          // tia đầu tiên chạm mái/sàn trên = trong nhà
                var c = new Cell { p = h.point }; Vector3 eye = h.point + Vector3.up * 1.0f; float best = 99;
                for (int d = 0; d < 8; d++) {
                    if (Physics.Raycast(eye, Dir8[d], out var w, 9f, Mask, QueryTriggerInteraction.Ignore) && Mathf.Abs(w.normal.y) < .3f) { c.wall[d] = w.distance; c.wallHit[d] = w.point; c.wallNormal[d] = w.normal; }
                    else c.wall[d] = 9f;
                    if (c.wall[d] < best) { best = c.wall[d]; c.near = d; }
                }
                c.nearDist = best; c.width = Mathf.Min(c.wall[0] + c.wall[4], c.wall[2] + c.wall[6]);
                cells.Add(c);
            }
        // phòng xa: ô sát nhân vật (điểm xuất phát) không đặt đồ
        var player = Object.FindAnyObjectByType<AlleyGame>(); if (player) taken.Add(player.transform.position);

        var mats = Mats(matDir);
        var grpPoles = Group("Poles + street lamps"); var grpCables = Group("Overhead cables"); var grpBikes = Group("Parked motorbikes");
        var grpAC = Group("AC units"); var grpSigns = Group("Shop signs"); var grpStools = Group("Tra da stools"); var grpBins = Group("Bins"); var grpMarkers = Group("Animal markers");

        // ---------- 3. cột điện + đèn natri: sát tường 0,35-0,9 m, ngõ rộng >= 2,6 m, cách nhau >= 24 m
        var poles = new List<(Vector3 pos, Vector3 n)>();
        foreach (var c in Shuffle(cells.Where(c => c.nearDist > .35f && c.nearDist < 1.1f && c.width >= 2.6f))) {
            if (poles.Count >= 14) break;
            if (poles.Any(p => (p.pos - c.p).sqrMagnitude < 24 * 24) || Busy(c.p, 1.2f)) continue;
            Vector3 n = Flat(c.wallNormal[c.near]); Vector3 pos = c.wallHit[c.near] + n * .35f; pos.y = c.p.y;
            if (Blocked(pos, .4f)) continue;
            var t = Place(pole, grpPoles, "Pole11", pos, Quaternion.LookRotation(Vector3.Cross(Vector3.up, n)), true, .012f);
            AddCapsule(t.gameObject, .17f, 8.5f);
            // đèn đường: cần vươn 0,9 m ra lòng ngõ ở 6,2 m, ánh natri 2200 K
            var arm = Cube(grpPoles, "Lamp11 arm", pos + Vector3.up * 6.25f + n * .45f, Quaternion.LookRotation(n), new Vector3(.05f, .05f, .9f), mats["steel"], false);
            var head = Cube(grpPoles, "Lamp11 head", pos + Vector3.up * 6.18f + n * .92f, Quaternion.LookRotation(n), new Vector3(.18f, .07f, .36f), mats["lamp"], false);
            var lg = new GameObject("Lamp11 sodium light"); lg.transform.SetParent(head.transform, false); lg.transform.localPosition = Vector3.down * 2f;
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, .7f, .38f); l.range = 11; l.intensity = 1.25f; l.shadows = LightShadows.Soft; l.shadowStrength = .75f; l.renderMode = LightRenderMode.Auto;
            lg.transform.position = pos + Vector3.up * 6.0f + n * .92f;
            Marker(grpMarkers, "Perch11 crossarm", t.position + Vector3.up * 7.78f + t.right * .8f); Marker(grpMarkers, "Perch11 crossarm", t.position + Vector3.up * 7.78f - t.right * .8f);
            poles.Add((pos, n));
            // thùng rác cạnh nửa số cột
            if (bin && R() < .5f) { Vector3 bp = pos + Vector3.Cross(Vector3.up, n) * (R() < .5f ? .9f : -.9f) + n * .1f; if (!Blocked(bp, .35f)) { var bt = Place(bin, grpBins, "Bin11", bp, Quaternion.LookRotation(n) * Quaternion.Euler(0, R() * 30 - 15, 0), true, .02f); AddBox(bt.gameObject); Marker(grpMarkers, "CatSpot11 bin", bp + n * .5f); } }
        }

        // ---------- 4. dây điện: nối mỗi cột với 2 cột gần nhất nhìn thấy nhau; võng 0,25-0,9 m; dây vào nhà
        int spans = 0, drops = 0; var done = new HashSet<(int, int)>();
        for (int i = 0; i < poles.Count; i++) {
            var near = Enumerable.Range(0, poles.Count).Where(j => j != i).OrderBy(j => (poles[j].pos - poles[i].pos).sqrMagnitude).Take(2);
            foreach (int j in near) {
                var key = (Mathf.Min(i, j), Mathf.Max(i, j)); if (done.Contains(key)) continue;
                float dist = Vector3.Distance(poles[i].pos, poles[j].pos); if (dist > 48) continue;
                if (Physics.Linecast(poles[i].pos + Vector3.up * 7.2f, poles[j].pos + Vector3.up * 7.2f, Mask, QueryTriggerInteraction.Ignore)) continue;
                done.Add(key); spans++;
                var lines = new List<(Vector3, Vector3, float, float)>();
                Vector3 ri = Vector3.Cross(Vector3.up, poles[i].n), rj = Vector3.Cross(Vector3.up, poles[j].n);
                foreach (float off in new[] { -.8f, -.3f, .3f, .8f }) lines.Add((poles[i].pos + Vector3.up * 7.86f + ri * off, poles[j].pos + Vector3.up * 7.86f + rj * off, .012f, .25f + dist * .012f));
                for (int k = 0; k < 3; k++) lines.Add((poles[i].pos + Vector3.up * (5.7f + k * .12f), poles[j].pos + Vector3.up * (5.75f + k * .1f), .02f + k * .01f, .5f + dist * .016f + k * .08f));   // bó cáp viễn thông võng nhiều
                var mesh = CableMesh(lines); var go = new GameObject("Cable11 span " + i + "-" + j); go.transform.SetParent(grpCables, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats["cable"]; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Static(go); SaveMesh(mesh, "Cable11_" + i + "_" + j);
                Vector3 mid = Vector3.Lerp(lines[1].Item1, lines[1].Item2, .5f) + Vector3.down * lines[1].Item4; Marker(grpMarkers, "Perch11 cable", mid);
            }
            // 2 dây vào nhà đối diện (dây "câu" điện)
            for (int k = 0; k < 2; k++) {
                Vector3 from = poles[i].pos + Vector3.up * (6.9f - k * .1f); Vector3 dir = Quaternion.Euler(0, (R() - .5f) * 70, 0) * poles[i].n;
                if (Physics.Raycast(from, dir, out var h, 10, Mask, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < .3f && h.distance > 2) {
                    Vector3 to = h.point + Vector3.down * (1.6f + R() * .8f);
                    var mesh = CableMesh(new List<(Vector3, Vector3, float, float)> { (from, to, .01f, .2f + h.distance * .02f) });
                    var go = new GameObject("Cable11 drop"); go.transform.SetParent(grpCables, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats["cable"]; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Static(go); SaveMesh(mesh, "Cable11_drop_" + i + "_" + k); drops++;
                }
            }
        }

        // ---------- 5. xe máy: ngõ hẹp dựng dọc tường, ngõ rộng dựng vuông góc; luôn chừa lối >= 1,2 m
        int bikes = 0; var bikeMats = new[] { mats["paintRed"], mats["paintBlack"], mats["paintBlue"], mats["paintWhite"] };
        Vector3 bikeBack = LocalLongAxis(bike);
        foreach (var c in Shuffle(cells.Where(c => c.nearDist > .45f && c.nearDist < 1.3f && c.width >= 2.5f))) {
            if (bikes >= 24) break; if (Busy(c.p, 5.5f)) continue;
            Vector3 n = Flat(c.wallNormal[c.near]); Vector3 t = Vector3.Cross(Vector3.up, n);
            bool perpendicular = c.width >= 3.6f; int count = 1 + rng.Next(perpendicular ? 4 : 2);
            for (int k = 0; k < count && bikes < 24; k++) {
                Vector3 basePos = c.wallHit[c.near] + n * (perpendicular ? 1.05f : .45f); basePos.y = c.p.y; basePos += t * (k * (perpendicular ? .78f : 2.05f));
                Quaternion rot = perpendicular ? Quaternion.LookRotation(R() < .7f ? -n : n) : Quaternion.LookRotation(R() < .5f ? t : -t);
                rot *= Quaternion.Euler(0, R() * 12 - 6, 0) * Quaternion.FromToRotation(bikeBack, Vector3.forward);
                if (Blocked(basePos, .5f)) continue;
                var tr = Place(bike, grpBikes, "Motorbike11", basePos, rot, true, .02f);
                var paint = bikeMats[rng.Next(bikeMats.Length)];
                foreach (var r in tr.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name.Contains("BikePaint") ? paint : m).ToArray();
                AddBox(tr.gameObject); bikes++;
                if (R() < .35f) Marker(grpMarkers, "CatSpot11 bike", basePos + n * .9f);
            }
            taken.Add(c.p);
        }

        // ---------- 6. cục nóng điều hoà trên mặt tiền: 2,8-9 m, cách nhau >= 3,5 m
        int acs = 0; Vector3 acBack = LocalBackAxis(ac);
        foreach (var c in Shuffle(cells.Where(c => c.nearDist < 3.5f))) {
            if (!ac || acs >= 30) break;
            float y = c.p.y + 2.8f + R() * 6.2f; Vector3 dir = -Flat(c.wallNormal[c.near]); if (dir == Vector3.zero) continue;
            if (!Physics.Raycast(new Vector3(c.p.x, y, c.p.z), dir, out var h, 4, Mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > .2f) continue;
            if (taken.Any(q => (q - h.point).sqrMagnitude < 3.5f * 3.5f)) continue;
            var rot = Quaternion.LookRotation(Flat(-h.normal)) * Quaternion.Inverse(Quaternion.LookRotation(acBack));   // lưng máy áp vào tường
            Place(ac, grpAC, "AC11", h.point + h.normal * .3f + Vector3.down * .28f, rot, false, .01f); taken.Add(h.point); acs++;
        }

        // ---------- 7. biển hiệu cửa hàng (hộp đèn) ở 2,7 m, ngõ >= 3 m
        string[] names = { "TẠP HOÁ", "CẮT TÓC GỘI ĐẦU", "PHỞ BÒ GIA TRUYỀN", "SỬA XE MÁY", "BÁNH MÌ PATE", "NHÀ THUỐC", "PHOTO - IN ẢNH", "TRÀ ĐÁ - NƯỚC MÍA", "BÚN CHẢ", "KARAOKE", "ĐIỆN NƯỚC", "MAY ĐO", "XÔI XÉO", "CƠM BÌNH DÂN" };
        Color[][] scheme = { new[] { new Color(.72f, .07f, .07f), new Color(1, .86f, .2f) }, new[] { new Color(.08f, .22f, .55f), Color.white }, new[] { new Color(.95f, .93f, .88f), new Color(.75f, .05f, .05f) }, new[] { new Color(.05f, .35f, .18f), new Color(1, .95f, .7f) } };
        int signs = 0;
        foreach (var c in Shuffle(cells.Where(c => c.nearDist < 1.6f && c.width >= 3f))) {
            if (signs >= 14) break;
            Vector3 dir = -Flat(c.wallNormal[c.near]); if (!Physics.Raycast(c.p + Vector3.up * 2.75f, dir, out var h, 2.5f, Mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > .2f) continue;
            if (taken.Any(q => (q - h.point).sqrMagnitude < 7 * 7) || Physics.OverlapBox(h.point + h.normal * .1f, new Vector3(.85f, .35f, .08f), Quaternion.LookRotation(h.normal), Mask, QueryTriggerInteraction.Ignore).Any(x => !x.transform.IsChildOf(root) && x.bounds.size.magnitude < 4)) continue;
            var sc = scheme[rng.Next(scheme.Length)]; bool lit = R() < .45f; var n = h.normal;
            var box = Cube(grpSigns, "Sign11", h.point + n * .07f, Quaternion.LookRotation(n), new Vector3(1.7f, .55f, .1f), lit ? LitSign(matDir, sc[0]) : SignMat(matDir, sc[0]), false);
            var tm = new GameObject("Sign11 text").AddComponent<TextMesh>(); tm.transform.SetParent(box.transform, false); tm.transform.localPosition = new Vector3(0, 0, .52f);
            tm.transform.localRotation = Quaternion.Euler(0, 180, 0); tm.transform.localScale = new Vector3(1 / 1.7f, 1 / .55f, 1);
            tm.text = names[rng.Next(names.Length)]; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = .028f; tm.color = sc[1]; tm.fontStyle = FontStyle.Bold;
            tm.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // chữ dài thì thu nhỏ cho vừa biển
            tm.characterSize *= Mathf.Min(1, 11f / Mathf.Max(6, tm.text.Length));
            taken.Add(h.point); signs++;
        }

        // ---------- 8. góc trà đá: bàn thấp 35 cm + 4 ghế nhựa, ngõ rộng >= 3,6 m
        int stalls = 0;
        foreach (var c in Shuffle(cells.Where(c => c.nearDist > .7f && c.nearDist < 1.4f && c.width >= 3.6f))) {
            if (!stool || stalls >= 3) break; if (Busy(c.p, 14)) continue;
            Vector3 n = Flat(c.wallNormal[c.near]); Vector3 center = c.wallHit[c.near] + n * .75f; center.y = c.p.y; if (Blocked(center, .6f)) continue;
            var table = Cube(grpStools, "TraDa11 table", center + Vector3.up * .33f, Quaternion.LookRotation(n), new Vector3(.55f, .04f, .4f), mats["wood"], true);
            for (int k = 0; k < 4; k++) { var a = Quaternion.Euler(0, 45 + k * 90 + R() * 20, 0) * n; Place(stool, grpStools, "Stool11", center + a * .48f, Quaternion.Euler(0, R() * 90, 0), false, .03f); }
            Cube(grpStools, "TraDa11 leg", center + Vector3.up * .16f, Quaternion.identity, new Vector3(.05f, .32f, .05f), mats["wood"], true);
            Marker(grpMarkers, "CatSpot11 tea stall", center - n * .2f + Vector3.Cross(Vector3.up, n) * .9f);
            taken.Add(c.p); stalls++;
        }
        return $"mặt đường y={groundY:0.00}, {cells.Count} ô ngoài trời, {poles.Count} cột + đèn, {spans} nhịp dây + {drops} dây vào nhà, {bikes} xe máy, {acs} điều hoà, {signs} biển hiệu, {stalls} góc trà đá";
    }

    // ===================================================================== helpers
    static float R() => (float)rng.NextDouble();
    static IEnumerable<Cell> Shuffle(IEnumerable<Cell> s) => s.OrderBy(_ => rng.Next());
    static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-6f ? Vector3.zero : v.normalized; }
    static bool Busy(Vector3 p, float r) => taken.Any(q => (q - p).sqrMagnitude < r * r);
    static bool Blocked(Vector3 p, float r) => Physics.OverlapSphere(p + Vector3.up * (r + .12f), r, Mask, QueryTriggerInteraction.Ignore).Any(c => !c.transform.IsChildOf(root));
    static Transform Group(string n) { var g = new GameObject(n).transform; g.SetParent(root, false); return g; }
    static void Marker(Transform g, string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(g, false); t.position = p; }
    static void Static(GameObject go) { foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic); }
    static Transform Place(GameObject model, Transform g, string name, Vector3 pos, Quaternion rot, bool shadows, float cull) {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, g.gameObject.scene); go.name = name; go.transform.SetParent(g, true); go.transform.SetPositionAndRotation(pos, rot);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        var lod = go.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(cull, go.GetComponentsInChildren<Renderer>()) }); lod.RecalculateBounds();
        Static(go); taken.Add(pos); return go.transform;
    }
    static GameObject Cube(Transform g, string name, Vector3 pos, Quaternion rot, Vector3 size, Material m, bool collider) {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(g, false); go.transform.SetPositionAndRotation(pos, rot); go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m; go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>()); Static(go); return go;
    }
    static void AddBox(GameObject go) {
        var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return; var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        var c = go.AddComponent<BoxCollider>(); c.center = go.transform.InverseTransformPoint(bb.center); var s = go.transform.InverseTransformVector(bb.size); c.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) * .9f;
    }
    static void AddCapsule(GameObject go, float r, float h) { var c = go.AddComponent<CapsuleCollider>(); c.radius = r; c.height = h; c.center = Vector3.up * h / 2; }
    // Trục dài nhất (thân xe) của model, để quay xe song song / vuông góc tường cho đúng
    static Vector3 LocalLongAxis(GameObject m) { var mf = m.GetComponentInChildren<MeshFilter>(); if (!mf) return Vector3.forward; var s = mf.sharedMesh.bounds.size; var t = mf.transform; Vector3 ax = s.x > s.z ? Vector3.right : Vector3.forward; return (t.rotation * ax).normalized; }
    // Hướng "lưng" của cục nóng: giá đỡ thò về sau làm tâm bounds lệch về phía sau
    static Vector3 LocalBackAxis(GameObject m) { var mf = m ? m.GetComponentInChildren<MeshFilter>() : null; if (!mf) return Vector3.back; var c = mf.sharedMesh.bounds.center; var t = mf.transform; Vector3 ax = Mathf.Abs(c.z) >= Mathf.Abs(c.x) ? new Vector3(0, 0, Mathf.Sign(c.z)) : new Vector3(Mathf.Sign(c.x), 0, 0); var w = t.rotation * ax; w.y = 0; return w.sqrMagnitude > 0 ? w.normalized : Vector3.back; }

    static Mesh CableMesh(List<(Vector3 a, Vector3 b, float radius, float sag)> lines) {
        var v = new List<Vector3>(); var tri = new List<int>(); const int seg = 18, sides = 5;
        foreach (var (a, b, radius, sag) in lines) {
            int start = v.Count; Vector3 prev = a;
            for (int i = 0; i <= seg; i++) {
                float t = i / (float)seg; Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * (4 * sag * t * (1 - t));   // võng parabol ~ dây xích
                Vector3 f = (i < seg ? Vector3.Lerp(a, b, (i + 1f) / seg) + Vector3.down * (4 * sag * ((i + 1f) / seg) * (1 - (i + 1f) / seg)) - p : p - prev).normalized; prev = p;
                Vector3 u = Vector3.Cross(f, Vector3.up).normalized; if (u == Vector3.zero) u = Vector3.right; Vector3 w = Vector3.Cross(u, f);
                for (int k = 0; k < sides; k++) { float an = k * Mathf.PI * 2 / sides; v.Add(p + (u * Mathf.Cos(an) + w * Mathf.Sin(an)) * radius); }
            }
            for (int i = 0; i < seg; i++) for (int k = 0; k < sides; k++) { int a0 = start + i * sides + k, a1 = start + i * sides + (k + 1) % sides, b0 = a0 + sides, b1 = a1 + sides; tri.AddRange(new[] { a0, b0, a1, a1, b0, b1 }); }
        }
        var m = new Mesh { name = "Cable11", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    static void SaveMesh(Mesh m, string name) { System.IO.Directory.CreateDirectory("Assets/NgoHem/Ver11/Generated"); AssetDatabase.CreateAsset(m, "Assets/NgoHem/Ver11/Generated/" + name + ".asset"); }

    static Dictionary<string, Material> Mats(string dir) {
        Material M(string n, Color c, float g, float metal = 0, Color? emit = null) {
            System.IO.Directory.CreateDirectory(dir); string p = dir + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find("Standard")) { name = n }; AssetDatabase.CreateAsset(m, p); }
            m.color = c; m.SetFloat("_Glossiness", g); m.SetFloat("_Metallic", metal); m.enableInstancing = true;
            if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); }
            EditorUtility.SetDirty(m); return m;
        }
        return new Dictionary<string, Material> {
            ["steel"] = M("M11_GalvSteel", new Color(.45f, .47f, .48f), .35f, .8f), ["lamp"] = M("M11_SodiumLamp", new Color(.9f, .75f, .5f), .6f, 0, new Color(2.2f, 1.3f, .55f)),
            ["cable"] = M("M11_Cable", new Color(.03f, .03f, .03f), .45f), ["wood"] = M("M11_TeaTableWood", new Color(.42f, .27f, .15f), .3f),
            ["paintRed"] = M("M11_BikePaint_Red", new Color(.55f, .04f, .05f), .72f, .2f), ["paintBlack"] = M("M11_BikePaint_Black", new Color(.03f, .03f, .035f), .78f, .2f),
            ["paintBlue"] = M("M11_BikePaint_Blue", new Color(.06f, .16f, .42f), .72f, .2f), ["paintWhite"] = M("M11_BikePaint_Pearl", new Color(.85f, .85f, .82f), .74f, .2f),
        };
    }
    static Material SignMat(string dir, Color c) { string n = "M11_Sign_" + ColorUtility.ToHtmlStringRGB(c); var m = AssetDatabase.LoadAssetAtPath<Material>(dir + n + ".mat"); if (!m) { m = new Material(Shader.Find("Standard")) { name = n, color = c }; m.SetFloat("_Glossiness", .35f); m.enableInstancing = true; AssetDatabase.CreateAsset(m, dir + n + ".mat"); } return m; }
    static Material LitSign(string dir, Color c) { string n = "M11_SignLit_" + ColorUtility.ToHtmlStringRGB(c); var m = AssetDatabase.LoadAssetAtPath<Material>(dir + n + ".mat"); if (!m) { m = new Material(Shader.Find("Standard")) { name = n, color = c }; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * .9f); m.enableInstancing = true; AssetDatabase.CreateAsset(m, dir + n + ".mat"); } return m; }
}
