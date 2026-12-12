using UnityEngine;
using System.Collections.Generic;

// Vật lý thứ cấp cho tóc gáy và vạt măng tô (Verlet, ~21 hạt, rất nhẹ):
//  - quán tính thật: đứng khựng lại thì vạt áo văng ra trước, chạy thì bay ra sau, rẽ thì văng theo lực ly tâm;
//  - trọng lực + lực kéo về dáng gốc (độ cứng vải gabardine / tóc);
//  - va chạm với đùi, cẳng chân, hông, lưng, cổ, đầu => vạt áo không xuyên qua chân khi bước;
//  - gió dùng chung NeighborhoodWind04.
// Chạy SAU Animator và GuardMotion10 (thứ tự 200).
[DefaultExecutionOrder(200)]
public class SpringBones11 : MonoBehaviour {
    [System.Serializable] public class Chain {
        public Transform root; public string label;
        [Range(0, 1)] public float stiffness = .06f;   // kéo về dáng gốc mỗi khung (0 = mềm như lụa)
        [Range(0, 1)] public float damping = .14f;     // mất năng lượng (vải dày -> cao)
        public float gravity = 1f, wind = .35f, radius = .03f, airDrag = 2.2f;   // airDrag: cản không khí (1/s) — chạy nhanh thì vạt bay ra sau
        public bool collideLegs = true;
        public bool collideHead = false;                 // Bản 12b: tóc va chạm hộp sọ + cổ + vai (không lún vào mặt)
        [Range(0, 1)] public float tipStiffness = 1f;    // độ cứng ở ngọn so với gốc (<1: ngọn mềm hơn, như tóc/vải thật)
        public float maxAngle = 0f;                      // góc lệch tối đa so với dáng gốc (độ, 0 = không giới hạn) -> tóc không lật ngược
    }
    public List<Chain> chains = new List<Chain>();
    public bool onlyWhenVisible = true;
    const float Step = 1 / 60f;    // bước mô phỏng cố định: kết quả giống nhau ở 30, 60 hay 144 FPS
    float accumulator;

    class Node { public Transform t; public Vector3 pos, prev, restLocalPos, lastTarget; public Quaternion restLocalRot; public float len; }
    struct Capsule { public Transform a, b; public float r; public int group; }   // group: 0 chân+hông, 1 lưng/ngực, 2 cổ+đầu
    readonly List<List<Node>> sims = new List<List<Node>>(); readonly List<Capsule> caps = new List<Capsule>();
    Renderer[] renderers; Animator anim; bool ready;

    void Start() {
        anim = GetComponentInParent<Animator>(); if (!anim) anim = GetComponentInChildren<Animator>();
        renderers = GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (var c in chains) {
            var list = new List<Node>();
            for (var t = c.root; t; t = t.childCount > 0 ? FirstBoneChild(t) : null) {
                var n = new Node { t = t, restLocalPos = t.localPosition, restLocalRot = t.localRotation, pos = t.position, prev = t.position, lastTarget = t.position };
                if (list.Count > 0) n.len = (t.position - list[list.Count - 1].t.position).magnitude;
                list.Add(n);
            }
            sims.Add(list);
        }
        if (anim && anim.isHuman) {
            void Cap(HumanBodyBones a, HumanBodyBones b, float r, int g) { var ta = anim.GetBoneTransform(a); var tb = anim.GetBoneTransform(b); if (ta && tb) caps.Add(new Capsule { a = ta, b = tb, r = r, group = g }); }
            Cap(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, .085f, 0); Cap(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, .085f, 0);
            Cap(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, .062f, 0); Cap(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, .062f, 0);
            Cap(HumanBodyBones.Hips, HumanBodyBones.Spine, .15f, 0); Cap(HumanBodyBones.Spine, HumanBodyBones.Chest, .15f, 1);
            Cap(HumanBodyBones.Chest, HumanBodyBones.Neck, .14f, 1); Cap(HumanBodyBones.Neck, HumanBodyBones.Head, .065f, 2);
            // hộp sọ: một khối cầu (a = b) đặt ở tâm sọ ~9,6 cm trên khớp đầu, bán kính 10,5 cm (sọ ~7,5 cm + độ phồng tóc)
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            if (head) { var skull = new GameObject("SpringSkullCollider12").transform; skull.SetParent(head, false); skull.position = head.position + transform.up * .096f; caps.Add(new Capsule { a = skull, b = skull, r = .105f, group = 2 }); }
        }
        ready = true;
    }
    static Transform FirstBoneChild(Transform t) { for (int i = 0; i < t.childCount; i++) if (t.GetChild(i).name.StartsWith("Guard11_")) return t.GetChild(i); return null; }

    void LateUpdate() {
        if (!ready) return;
        bool visible = !onlyWhenVisible; if (!visible) foreach (var r in renderers) if (r && r.isVisible) { visible = true; break; }
        accumulator = Mathf.Min(accumulator + Time.deltaTime, Step * 4); int steps = Mathf.FloorToInt(accumulator / Step); accumulator -= steps * Step;
        Vector3 wind = NeighborhoodWind04.Direction * NeighborhoodWind04.StrengthAt(Time.time);
        for (int ci = 0; ci < sims.Count; ci++) {
            var c = chains[ci]; var s = sims[ci]; if (s.Count < 2) continue;
            foreach (var n in s) { n.t.localPosition = n.restLocalPos; n.t.localRotation = n.restLocalRot; }   // dáng gốc theo hông/đầu
            if (!visible) { foreach (var n in s) n.prev = n.pos = n.lastTarget = n.t.position; continue; }
            Vector3 rootNow = s[0].t.position; int last = s.Count - 1;
            for (int st = 0; st < steps; st++) {
                float k = (st + 1f) / steps;                                    // nội suy gốc giữa hai khung hình
                s[0].pos = Vector3.Lerp(s[0].lastTarget, rootNow, k);
                Vector3 parentTarget = s[0].pos;
                for (int i = 1; i < s.Count; i++) {
                    var n = s[i]; var parent = s[i - 1];
                    Vector3 target = Vector3.Lerp(n.lastTarget, n.t.position, k);
                    float stiff = c.stiffness * Mathf.Lerp(1f, c.tipStiffness, (i - 1f) / Mathf.Max(1, last - 1));
                    Vector3 v = n.pos - n.prev; n.prev = n.pos;
                    Vector3 air = (wind * c.wind * (1f + .6f * Mathf.PerlinNoise(Time.time * 1.3f, i)) - v / Step) * c.airDrag;   // gió tương đối
                    n.pos += v * (1 - c.damping) + (Physics.gravity * c.gravity + air) * Step * Step;
                    n.pos = Vector3.Lerp(n.pos, target, stiff);
                    for (int ci2 = 0; ci2 < caps.Count; ci2++) {
                        var cap = caps[ci2];
                        bool use = cap.group == 0 ? c.collideLegs : cap.group == 1 ? (c.collideLegs || c.collideHead) : c.collideHead;
                        if (use) PushOut(ref n.pos, cap, c.radius);
                    }
                    Vector3 d = n.pos - parent.pos;
                    if (c.maxAngle > 0) {                                       // giới hạn góc lệch so với dáng gốc (như gân tóc / đường may)
                        Vector3 rest = target - parentTarget;
                        if (rest.sqrMagnitude > 1e-8f && d.sqrMagnitude > 1e-8f && Vector3.Angle(rest, d) > c.maxAngle)
                            d = Vector3.RotateTowards(rest, d, c.maxAngle * Mathf.Deg2Rad, 0f);
                    }
                    n.pos = parent.pos + (d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down) * n.len;
                    parentTarget = target;
                }
            }
            foreach (var n in s) n.lastTarget = n.t.position;
            for (int i = 0; i < s.Count - 1; i++) {
                var a = s[i]; var b = s[i + 1];
                Vector3 from = b.t.position - a.t.position, to = b.pos - a.t.position;
                if (from.sqrMagnitude > 1e-8f && to.sqrMagnitude > 1e-8f) a.t.rotation = Quaternion.FromToRotation(from, to) * a.t.rotation;
            }
        }
    }
    static void PushOut(ref Vector3 p, Capsule c, float radius) {
        Vector3 a = c.a.position, b = c.b.position, ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
        Vector3 q = a + ab * t, d = p - q; float r = c.r + radius, m = d.magnitude;
        if (m < r) p = q + (m > 1e-5f ? d / m : Vector3.forward) * r;
    }
    void OnDisable() { foreach (var s in sims) foreach (var n in s) if (n.t) { n.t.localPosition = n.restLocalPos; n.t.localRotation = n.restLocalRot; } }

    // Cấu hình mặc định cho Guard11 (công cụ Editor gọi)
    public void SetupGuard11(Transform root) {
        chains.Clear();
        Transform F(string n) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        var hair = F("Guard11_HairNape1");
        if (hair) chains.Add(new Chain { root = hair, label = "Tóc gáy", stiffness = .12f, damping = .1f, gravity = .55f, wind = .6f, radius = .02f, airDrag = 1.2f, collideLegs = false, collideHead = true, tipStiffness = .6f, maxAngle = 55f });
        // Bản 12b: tóc toàn đầu. Tóc ngắn có "lò xo" ở gốc (độ cứng cao) nhưng ngọn nhẹ (tipStiffness thấp);
        // mái giới hạn 35° để không lật ngược lên trán, hai bên 45°, sau 40°. Va chạm sọ + cổ + vai.
        // Mô phỏng thử (Python, cùng thuật toán): chạy chậm 3,7 m/s tóc mái lệch ~18-21°, dừng lại về dáng gốc < 0,5 s.
        foreach (var k in new[] { "FL", "FC", "FR", "SL", "SR", "BL", "BR" }) {
            var t = F("Guard11_Hair" + k + "1"); if (!t) continue;
            bool front = k[0] == 'F', side = k[0] == 'S';
            chains.Add(new Chain { root = t, label = "Tóc " + k, stiffness = front ? .3f : .26f, tipStiffness = .6f, damping = .12f, gravity = .4f,
                wind = .55f, radius = .012f, airDrag = .55f, collideLegs = false, collideHead = true, maxAngle = front ? 35f : side ? 45f : 40f });
        }
        foreach (var k in new[] { "FL", "FR", "SL", "SR", "BL", "BR" }) {
            var t = F("Guard11_Coat" + k + "1");
            // vạt trước nhẹ & tự do hơn (áo mở), vạt sau nặng hơn
            if (t) chains.Add(new Chain { root = t, label = "Vạt " + k, stiffness = k[0] == 'B' ? .09f : .06f, damping = .12f, gravity = 1f, wind = k[0] == 'F' ? .45f : .3f, radius = .035f, airDrag = k[0] == 'F' ? 2.6f : 2.2f });
        }
    }
}
