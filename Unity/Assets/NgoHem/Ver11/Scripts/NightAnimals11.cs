using UnityEngine;
using System.Collections.Generic;

// Động vật đêm: quạ đậu dây điện / mép mái, bay vụt khi người chơi tới gần hoặc chạy;
// mèo đen ngồi, liếm lông, đi men chân tường, bỏ chạy khi bị dí; mắt phản quang khi rọi đèn pin.
// Mesh dựng bằng code (vài trăm tam giác/con), không va chạm vật lý, chỉ cập nhật khi trong 45 m.
public class NightAnimals11 : MonoBehaviour {
    public int crows = 7, cats = 2;
    public Transform[] perches;                 // điểm đậu (StreetDressing11 điền tự động)
    public Transform[] catSpots;                // điểm mèo hay ngồi (đầu ngõ, bậc cửa, gầm xe máy)
    public float scareDistance = 5.5f, runScareDistance = 10f, activeRadius = 45f;
    AlleyGame player; Light torch; Material black, eyeMat; Mesh crowBody, crowWing, catBody, catHead, catLeg, catTail;
    readonly List<Crow> flock = new List<Crow>(); readonly List<Cat> pack = new List<Cat>();
    AudioClip caw, flap, meow, hiss; System.Random rng = new System.Random(1311);
    public static NightAnimals11 Instance { get; private set; }
    CharacterController cc; static MaterialPropertyBlock eyeBlock;

    void Awake() { Instance = this; }
    void Start() {
        player = FindAnyObjectByType<AlleyGame>(); torch = player ? player.flashlight : null;
        black = new Material(Shader.Find("Standard")) { name = "Animal11 black feather/fur", color = new Color(.035f, .035f, .04f) }; black.SetFloat("_Glossiness", .55f); black.enableInstancing = true;
        eyeMat = new Material(Shader.Find("Standard")) { name = "Animal11 tapetum eye", color = Color.black }; eyeMat.EnableKeyword("_EMISSION"); eyeMat.enableInstancing = true;
        BuildMeshes(); caw = Caw(); flap = Flap(); meow = Meow(); hiss = Hiss();
        if (perches == null || perches.Length == 0) perches = AutoPerches();
        for (int i = 0; i < crows && perches.Length > 0; i++) flock.Add(new Crow(this, perches[(i * 3 + rng.Next(perches.Length)) % perches.Length], i));
        if (catSpots == null || catSpots.Length == 0) catSpots = AutoCatSpots();
        for (int i = 0; i < cats && catSpots.Length > 0; i++) pack.Add(new Cat(this, catSpots[(i * 5) % catSpots.Length], i));
    }
    float R() => (float)rng.NextDouble();

    // ---------- tìm chỗ đậu khi map chưa có dây điện: mép mái / lan can cao 4-14 m quanh người chơi
    Transform[] AutoPerches() {
        var list = new List<Transform>(); var root = new GameObject("Animals11 / perches (auto)").transform; root.SetParent(transform);
        Vector3 c = player ? player.transform.position : Vector3.zero;
        for (int i = 0; i < 160 && list.Count < 18; i++) {
            Vector3 p = c + new Vector3(R() * 60 - 30, 18, R() * 60 - 30);
            if (Physics.Raycast(p, Vector3.down, out var h, 18, ~0, QueryTriggerInteraction.Ignore) && h.point.y > c.y + 4 && h.point.y < c.y + 14 && h.normal.y > .9f) {
                // phải là mép: cách 0,6 m ra ngoài là khoảng trống
                bool edge = false; foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                    if (!Physics.Raycast(h.point + d * .6f + Vector3.up * .2f, Vector3.down, 2f)) { edge = true; break; }
                if (!edge) continue;
                var t = new GameObject("perch").transform; t.SetParent(root); t.position = h.point; list.Add(t);
            }
        }
        return list.ToArray();
    }
    Transform[] AutoCatSpots() {
        var list = new List<Transform>(); var root = new GameObject("Animals11 / cat spots (auto)").transform; root.SetParent(transform);
        Vector3 c = player ? player.transform.position : Vector3.zero;
        for (int i = 0; i < 200 && list.Count < 10; i++) {
            Vector3 p = c + new Vector3(R() * 50 - 25, 3, R() * 50 - 25);
            if (!Physics.Raycast(p, Vector3.down, out var h, 6, ~0, QueryTriggerInteraction.Ignore) || h.normal.y < .9f || Mathf.Abs(h.point.y - c.y) > 1.2f) continue;
            if (!Physics.Raycast(h.point + Vector3.up * .3f, Vector3.up, 30)) { // ngoài trời, sát tường
                foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                    if (Physics.Raycast(h.point + Vector3.up * .2f, d, out var w, .7f)) { var t = new GameObject("cat spot").transform; t.SetParent(root); t.position = h.point; t.rotation = Quaternion.LookRotation(-d); list.Add(t); break; }
            }
        }
        return list.ToArray();
    }

    void Update() {
        if (!player) return; Vector3 pp = player.transform.position;
        if (!cc) cc = player.GetComponent<CharacterController>(); float speed = cc ? new Vector2(cc.velocity.x, cc.velocity.z).magnitude : 0;
        foreach (var c in flock) c.Tick(pp, speed, Time.deltaTime);
        foreach (var c in pack) c.Tick(pp, speed, Time.deltaTime);
    }

    // =================================================================== QUẠ
    class Crow {
        NightAnimals11 o; Transform root, wingL, wingR, head; AudioSource voice; Transform perch;
        enum S { Perched, Flying, Landing } S s = S.Perched; Vector3 vel, target; float t, nextCaw, flapT, hop; int id;
        public Crow(NightAnimals11 owner, Transform p, int i) {
            o = owner; id = i; perch = p; root = new GameObject("Crow11 #" + i).transform; root.SetParent(o.transform);
            var body = Part(root, o.crowBody, Vector3.zero, Vector3.one); head = Part(root, null, new Vector3(0, .07f, .11f), Vector3.one * .055f);
            Part(head, null, new Vector3(0, 0, .9f), new Vector3(.35f, .3f, .9f));   // mỏ
            wingL = Part(root, o.crowWing, new Vector3(-.04f, .05f, 0), Vector3.one); wingR = Part(root, o.crowWing, new Vector3(.04f, .05f, 0), new Vector3(-1, 1, 1));
            voice = root.gameObject.AddComponent<AudioSource>(); voice.spatialBlend = 1; voice.minDistance = 2; voice.maxDistance = 40; voice.rolloffMode = AudioRolloffMode.Logarithmic;
            root.position = perch.position + Vector3.right * (o.R() * .8f - .4f); root.rotation = Quaternion.Euler(0, o.R() * 360, 0); nextCaw = Time.time + 4 + o.R() * 20;
        }
        Transform Part(Transform parent, Mesh m, Vector3 pos, Vector3 scale) {
            GameObject g; if (m) { g = new GameObject("part"); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>(); }
            else { g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(g.GetComponent<Collider>()); }
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = o.black; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; return g.transform;
        }
        public void Tick(Vector3 player, float pspeed, float dt) {
            float d = Vector3.Distance(player, root.position); if (d > o.activeRadius && s == S.Perched) return; t += dt;
            if (s == S.Perched) {
                // nghiêng đầu, thỉnh thoảng nhảy lò cò dọc dây, kêu "quạ" từng tràng 2-4 tiếng
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * .7f + id) * 15, Mathf.PerlinNoise(t * .4f, id) * 80 - 40, 0);
                wingL.localRotation = wingR.localRotation = Quaternion.identity;
                if (Time.time > nextCaw) { nextCaw = Time.time + 6 + o.R() * 25; o.StartCoroutine(CawBurst()); }
                bool scared = d < o.scareDistance || (pspeed > 2.6f && d < o.runScareDistance) || (o.torch && o.torch.enabled && d < 14 && Vector3.Angle(o.torch.transform.forward, root.position - o.torch.transform.position) < 9);
                if (scared) { s = S.Flying; vel = ((root.position - player).normalized + Vector3.up * 1.4f) * 3.5f; target = root.position + (root.position - player).normalized * 18 + Vector3.up * 6; t = 0; voice.PlayOneShot(o.flap, .7f); voice.PlayOneShot(o.caw, .5f); }
            } else if (s == S.Flying) {
                flapT += dt * (t < 1.5f ? 9 : 5.5f);
                float flapA = Mathf.Sin(flapT * Mathf.PI * 2) * 62; wingL.localRotation = Quaternion.Euler(0, 0, flapA); wingR.localRotation = Quaternion.Euler(0, 0, -flapA);
                Vector3 desire = (target - root.position).normalized * 6.5f; vel = Vector3.Lerp(vel, desire, dt * 1.6f); root.position += vel * dt;
                if (vel.sqrMagnitude > .01f) root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(vel), dt * 4);
                if ((root.position - target).sqrMagnitude < 4) { // lượn rồi chọn chỗ đậu mới cách xa người chơi
                    if (t > 6 && o.perches.Length > 0) { perch = o.perches[o.rng.Next(o.perches.Length)]; if (Vector3.Distance(perch.position, player) > 12) { s = S.Landing; target = perch.position + Vector3.right * (o.R() - .5f); } }
                    else target = player + Quaternion.Euler(0, o.R() * 360, 0) * Vector3.forward * 22 + Vector3.up * (10 + o.R() * 6);
                }
            } else {
                flapT += dt * 4; float flapA = Mathf.Sin(flapT * Mathf.PI * 2) * 40; wingL.localRotation = Quaternion.Euler(0, 0, flapA); wingR.localRotation = Quaternion.Euler(0, 0, -flapA);
                root.position = Vector3.MoveTowards(root.position, target, dt * 4.5f); Vector3 flat = target - root.position; flat.y = 0; if (flat.sqrMagnitude > .01f) root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(flat), dt * 5);
                if ((root.position - target).sqrMagnitude < .0025f) { s = S.Perched; t = 0; nextCaw = Time.time + 3 + o.R() * 8; }
            }
        }
        System.Collections.IEnumerator CawBurst() { int n = 2 + o.rng.Next(3); for (int i = 0; i < n; i++) { voice.pitch = .9f + o.R() * .2f; voice.PlayOneShot(o.caw, .55f); yield return new WaitForSeconds(.45f + o.R() * .2f); } }
    }

    // =================================================================== MÈO ĐEN
    class Cat {
        NightAnimals11 o; Transform root, head, tail0; Transform[] legs = new Transform[4]; Transform[] tail = new Transform[6]; Renderer[] eyes = new Renderer[2]; AudioSource voice;
        enum S { Sit, Groom, Walk, Flee, Stare } S s = S.Sit; float t, stateEnd, gait; Vector3 goal; int id;
        public Cat(NightAnimals11 owner, Transform spot, int i) {
            o = owner; id = i; root = new GameObject("BlackCat11 #" + i).transform; root.SetParent(o.transform); root.SetPositionAndRotation(spot.position, spot.rotation);
            Part(root, o.catBody, new Vector3(0, .2f, 0), Vector3.one); head = Part(root, o.catHead, new Vector3(0, .27f, .2f), Vector3.one);
            for (int e = 0; e < 2; e++) { var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(eye.GetComponent<Collider>()); eye.transform.SetParent(head, false); eye.transform.localPosition = new Vector3(e == 0 ? -.022f : .022f, .012f, .045f); eye.transform.localScale = new Vector3(.016f, .012f, .008f); eyes[e] = eye.GetComponent<Renderer>(); eyes[e].sharedMaterial = o.eyeMat; eyes[e].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            Vector3[] lp = { new Vector3(-.045f, .16f, .14f), new Vector3(.045f, .16f, .14f), new Vector3(-.045f, .16f, -.12f), new Vector3(.045f, .16f, -.12f) };
            for (int l = 0; l < 4; l++) legs[l] = Part(root, o.catLeg, lp[l], Vector3.one);
            Transform parent = root; Vector3 at = new Vector3(0, .22f, -.17f);
            for (int k = 0; k < 6; k++) { tail[k] = Part(parent, o.catTail, at, Vector3.one * (1 - k * .08f)); parent = tail[k]; at = new Vector3(0, 0, -.045f); }
            voice = root.gameObject.AddComponent<AudioSource>(); voice.spatialBlend = 1; voice.minDistance = 1; voice.maxDistance = 18;
            Next(S.Sit, 6);
        }
        Transform Part(Transform parent, Mesh m, Vector3 pos, Vector3 scale) {
            var g = new GameObject("part"); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = o.black;
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; return g.transform;
        }
        void Next(S st, float seconds) { s = st; t = 0; stateEnd = seconds; }
        public void Tick(Vector3 player, float pspeed, float dt) {
            Vector3 toP = player - root.position; float d = toP.magnitude; if (d > o.activeRadius) return; t += dt;
            // Mắt mèo phản quang (tapetum) chỉ khi đèn pin chiếu vào mặt nó
            bool lit = o.torch && o.torch.enabled && d < 20 && Vector3.Angle(o.torch.transform.forward, head.position - o.torch.transform.position) < o.torch.spotAngle * .5f && Vector3.Dot(head.forward, -toP) > .2f;
            var block = eyeBlock ??= new MaterialPropertyBlock(); block.SetColor("_EmissionColor", lit ? new Color(1.6f, 1.9f, .6f) * Mathf.Clamp01(1.4f - d / 20f) : Color.black); foreach (var e in eyes) e.SetPropertyBlock(block);
            if (s != S.Flee && (d < 2.2f || (pspeed > 2.6f && d < 7))) { goal = root.position - toP.normalized * 9 + Quaternion.Euler(0, o.R() * 60 - 30, 0) * root.right * 2; Next(S.Flee, 4); if (d < 2.2f) voice.PlayOneShot(o.hiss, .5f); }
            switch (s) {
                case S.Sit: Pose(0, 0); TailSwish(.6f); LookAt(d < 9 ? player : root.position + root.forward); if (t > stateEnd) { if (d < 9 && o.R() < .5f) Next(S.Stare, 4); else if (o.R() < .4f) Next(S.Groom, 5); else Walk(); } break;
                case S.Stare: Pose(0, 0); TailSwish(.25f); LookAt(player); if (t > 1.2f && t - dt <= 1.2f && o.R() < .5f) voice.PlayOneShot(o.meow, .45f); if (t > stateEnd) Next(S.Sit, 5); break;
                case S.Groom: Pose(0, 0); head.localRotation = Quaternion.Euler(35 + Mathf.Sin(t * 9) * 8, -25, 0); TailSwish(.3f); if (t > stateEnd) Next(S.Sit, 4 + o.R() * 6); break;
                case S.Walk: Move(.55f, dt); if (t > stateEnd || (root.position - goal).sqrMagnitude < .09f) Next(S.Sit, 5 + o.R() * 10); break;
                case S.Flee: Move(4.2f, dt); if (t > stateEnd) Next(S.Sit, 8); break;
            }
        }
        void Walk() {
            var spots = o.catSpots; goal = spots.Length > 0 ? spots[o.rng.Next(spots.Length)].position : root.position + root.forward * 4;
            if ((goal - root.position).sqrMagnitude > 400) goal = root.position + (goal - root.position).normalized * 6; Next(S.Walk, 12);
        }
        void Move(float speed, float dt) {
            Vector3 dir = goal - root.position; dir.y = 0; if (dir.sqrMagnitude < .0001f) return; dir.Normalize();
            if (Physics.Raycast(root.position + Vector3.up * .15f, dir, .45f, ~0, QueryTriggerInteraction.Ignore)) dir = Quaternion.Euler(0, 70 * (id % 2 == 0 ? 1 : -1), 0) * dir;   // né tường
            root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(dir), dt * 6); Vector3 next = root.position + root.forward * speed * dt;
            if (Physics.Raycast(next + Vector3.up * .5f, Vector3.down, out var h, 1.2f, ~0, QueryTriggerInteraction.Ignore)) next.y = h.point.y; else return;   // không đi ra mép rơi
            root.position = next; gait += dt * speed * (speed > 2 ? 3.2f : 4.2f); Pose(1, speed > 2 ? 1 : 0); TailSwish(speed > 2 ? 0 : .4f);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.identity, dt * 4);
        }
        void Pose(float walking, float run) {
            // Mèo ngồi: chân sau gập, thân dựng; đi: dáng đi chéo (trước trái + sau phải cùng nhịp)
            float sit = 1 - walking; root.GetChild(0).localRotation = Quaternion.Euler(-28 * sit, 0, 0); root.GetChild(0).localPosition = new Vector3(0, .2f - .04f * sit, -.03f * sit);
            for (int l = 0; l < 4; l++) {
                float ph = gait * Mathf.PI * 2 + (l == 0 || l == 3 ? 0 : Mathf.PI); float swing = Mathf.Sin(ph) * Mathf.Lerp(22, 45, run) * walking;
                legs[l].localRotation = Quaternion.Euler(swing + (l >= 2 ? 60 * sit : 0), 0, 0);
            }
        }
        void TailSwish(float amount) { for (int k = 0; k < tail.Length; k++) tail[k].localRotation = Quaternion.Euler(-12 - k * 4 * (1 - amount), Mathf.Sin(Time.time * 1.6f + k * .6f + id) * 18 * amount, 0); }
        void LookAt(Vector3 p) { Vector3 l = root.InverseTransformPoint(p) - head.localPosition; head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.LookRotation(l.sqrMagnitude > .001f ? l : Vector3.forward), Time.deltaTime * 3); }
    }

    // =================================================================== MESH & ÂM THANH
    void BuildMeshes() {
        crowBody = Ellipsoid(new Vector3(.065f, .06f, .17f), 10, 8, z => z < 0 ? 1 - .5f * -z : 1); crowWing = Wing();
        catBody = Ellipsoid(new Vector3(.075f, .085f, .2f), 12, 9, z => 1); catHead = Ellipsoid(new Vector3(.055f, .05f, .05f), 10, 8, z => 1, true);
        catLeg = Box(new Vector3(.022f, .16f, .022f), new Vector3(0, -.08f, 0)); catTail = Box(new Vector3(.018f, .018f, .05f), new Vector3(0, 0, -.022f));
    }
    static Mesh Ellipsoid(Vector3 r, int seg, int rings, System.Func<float, float> taper, bool ears = false) {
        var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i <= rings; i++) { float a = Mathf.PI * i / rings; for (int j = 0; j <= seg; j++) { float b = 2 * Mathf.PI * j / seg; float z = Mathf.Cos(a); float k = Mathf.Sin(a) * taper(z); v.Add(new Vector3(Mathf.Cos(b) * k * r.x, Mathf.Sin(b) * k * r.y, z * r.z)); } }
        for (int i = 0; i < rings; i++) for (int j = 0; j < seg; j++) { int a = i * (seg + 1) + j, b = a + seg + 1; tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
        if (ears) for (int s = -1; s <= 1; s += 2) { int b0 = v.Count; v.Add(new Vector3(.018f * s, .03f, .0f)); v.Add(new Vector3(.045f * s, .035f, .01f)); v.Add(new Vector3(.034f * s, .085f, .0f)); v.Add(new Vector3(.03f * s, .04f, -.012f)); tri.AddRange(new[] { b0, b0 + 2, b0 + 1, b0, b0 + 1, b0 + 2, b0 + 3, b0 + 2, b0 + 1 }); }
        var m = new Mesh { name = "Animal11 ellipsoid" }; m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    static Mesh Wing() {   // cánh quạ: gốc dày, đầu cánh xẻ 5 lông
        var v = new List<Vector3> { new Vector3(0, 0, .07f), new Vector3(0, 0, -.06f), new Vector3(-.16f, .01f, .04f), new Vector3(-.17f, .01f, -.08f) };
        var t = new List<int> { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 };
        for (int f = 0; f < 5; f++) { int b = v.Count; float z = .04f - f * .03f; v.Add(new Vector3(-.16f, .01f, z)); v.Add(new Vector3(-.16f, .01f, z - .025f)); v.Add(new Vector3(-.3f + f * .012f, .015f, z - .02f)); t.AddRange(new[] { b, b + 2, b + 1, b, b + 1, b + 2 }); }
        var m = new Mesh { name = "Crow11 wing" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); return m;
    }
    static Mesh Box(Vector3 s, Vector3 c) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); var m = Instantiate(g.GetComponent<MeshFilter>().sharedMesh); Destroy(g); var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], s) + c; m.vertices = v; m.RecalculateBounds(); m.name = "Animal11 box"; return m; }
    static AudioClip Synth(string name, float sec, System.Func<float, float, float> f) { int rate = 22050; var d = new float[(int)(sec * rate)]; var r = new System.Random(name.Length * 31); for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)rate, (float)r.NextDouble() * 2 - 1); var c = AudioClip.Create(name, d.Length, 1, rate, false); c.SetData(d, 0); return c; }
    static AudioClip Caw() { float lp = 0; return Synth("Crow11 caw", .38f, (t, n) => { lp = Mathf.Lerp(lp, n, .5f); float env = Mathf.Sin(Mathf.Clamp01(t / .38f) * Mathf.PI); float f0 = 520 - 140 * t; return (Mathf.Sin(t * 2 * Mathf.PI * f0) * .5f + Mathf.Sin(t * 2 * Mathf.PI * f0 * 2.02f) * .3f + lp * .45f) * env * (Mathf.Sin(t * 2 * Mathf.PI * 38) * .35f + .65f) * .6f; }); }
    static AudioClip Flap() { float lp = 0; return Synth("Crow11 flap", .5f, (t, n) => { lp = Mathf.Lerp(lp, n, .25f); return lp * Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI * 9)) * Mathf.Exp(-t * 2.5f); }); }
    static AudioClip Meow() => Synth("Cat11 meow", .7f, (t, n) => { float f = 620 + 260 * Mathf.Sin(Mathf.Clamp01(t / .7f) * Mathf.PI) - 200 * t; float env = Mathf.Sin(Mathf.Clamp01(t / .7f) * Mathf.PI); return (Mathf.Sin(t * 2 * Mathf.PI * f) * .45f + Mathf.Sin(t * 2 * Mathf.PI * f * 2) * .2f + n * .04f) * env * .5f; });
    static AudioClip Hiss() { float lp = 0; return Synth("Cat11 hiss", .6f, (t, n) => { lp = Mathf.Lerp(lp, n, .8f); return (n - lp) * Mathf.Sin(Mathf.Clamp01(t / .6f) * Mathf.PI) * .5f; }); }
}
