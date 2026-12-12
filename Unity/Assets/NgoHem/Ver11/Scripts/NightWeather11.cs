using UnityEngine;
using System.Collections.Generic;

// Thời tiết đêm Hà Nội cuối thu: trời quang -> mưa phùn -> mưa rào rồi tạnh, chu kỳ vài phút.
// Nhẹ máy: một ParticleSystem bám theo camera (không phủ cả map), không va chạm vật lý,
// đường ướt chỉ đổi độ bóng của vài vật liệu mặt đất (không đổi shader).
public class NightWeather11 : MonoBehaviour {
    public enum Sky { Clear, Drizzle, Rain }
    public Camera viewCamera;
    public int maxDrops = 1400;              // máy yếu: 700
    public float minStateSeconds = 70, maxStateSeconds = 160;
    public bool startWithDrizzle = true;
    public Sky State { get; private set; } = Sky.Clear;
    public float Intensity { get; private set; }   // 0..1, chuyển mượt
    public float Wetness { get; private set; }     // mặt đường khô chậm hơn lúc ướt

    ParticleSystem rain; ParticleSystem.EmissionModule emission; ParticleSystem.MainModule main;
    AudioSource rainAudio, dripAudio; float target, nextChange;
    readonly List<Material> wetMats = new List<Material>(); readonly List<float> dryGloss = new List<float>();
    System.Random rng = new System.Random(2611);

    void Start() {
        if (!viewCamera) { var g = FindAnyObjectByType<AlleyGame>(); if (g && g.view) viewCamera = g.view.GetComponent<Camera>(); }
        if (!viewCamera) viewCamera = Camera.main;
        BuildRain(); BuildAudio(); CollectWetMaterials();
        SetState(startWithDrizzle ? Sky.Drizzle : Sky.Clear);
    }

    void BuildRain() {
        var go = new GameObject("Rain11 (bám camera)"); go.transform.SetParent(transform, false);
        rain = go.AddComponent<ParticleSystem>(); rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        main = rain.main; main.loop = true; main.startLifetime = 1.1f; main.startSpeed = 0; main.maxParticles = maxDrops;
        main.startSize3D = true; main.startSizeX = .012f; main.startSizeY = .42f; main.startSizeZ = .012f; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(.72f, .78f, .82f, .32f); main.gravityModifier = 0; main.scalingMode = ParticleSystemScalingMode.Shape;
        emission = rain.emission; emission.rateOverTime = 0;
        var shape = rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(22, .5f, 22);
        var vel = rain.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0); vel.y = new ParticleSystem.MinMaxCurve(-9.5f); vel.z = new ParticleSystem.MinMaxCurve(0);
        var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .045f; r.lengthScale = 1.0f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
        var m = new Material(shader) { name = "Rain11 streak" }; m.mainTexture = StreakTexture(); m.SetColor("_TintColor", new Color(.6f, .65f, .7f, .35f)); r.sharedMaterial = m;
        // Hạt mưa không xuyên mái: chỉ đẩy collider "plane" theo trần gần nhất khi đứng trong nhà (xem LateUpdate).
        rain.Play();
    }
    static Texture2D StreakTexture() {
        var t = new Texture2D(8, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Rain11 streak tex" };
        for (int y = 0; y < 64; y++) for (int x = 0; x < 8; x++) { float a = Mathf.Sin(y / 63f * Mathf.PI) * Mathf.Clamp01(1 - Mathf.Abs(x - 3.5f) / 3.5f); t.SetPixel(x, y, new Color(1, 1, 1, a)); }
        t.Apply(); return t;
    }
    void BuildAudio() {
        rainAudio = gameObject.AddComponent<AudioSource>(); rainAudio.loop = true; rainAudio.volume = 0; rainAudio.spatialBlend = 0; rainAudio.clip = Noise(6f, 0); rainAudio.Play();
        dripAudio = gameObject.AddComponent<AudioSource>(); dripAudio.spatialBlend = .6f; dripAudio.volume = .0f; dripAudio.clip = Noise(.18f, 1);
    }
    AudioClip Noise(float seconds, int kind) {
        int rate = 22050; var d = new float[(int)(seconds * rate)]; float lp = 0, lp2 = 0; var r = new System.Random(90 + kind);
        for (int i = 0; i < d.Length; i++) {
            float n = (float)r.NextDouble() * 2 - 1; lp = Mathf.Lerp(lp, n, kind == 0 ? .55f : .2f); lp2 = Mathf.Lerp(lp2, lp, .5f);
            if (kind == 0) { float pop = r.NextDouble() < .0025 ? ((float)r.NextDouble() - .5f) * 1.2f : 0; d[i] = (lp2 * .35f + pop) * .6f; }
            else { float t = i / (float)rate; d[i] = Mathf.Sin(t * 2 * Mathf.PI * (900 + 400 * Mathf.Exp(-t * 30))) * Mathf.Exp(-t * 28) * .5f; }
        }
        // làm vòng lặp liền mạch
        int fade = rate / 4; if (kind == 0) for (int i = 0; i < fade; i++) { float k = i / (float)fade; d[i] = d[i] * k + d[d.Length - fade + i] * (1 - k); }
        var c = AudioClip.Create("Weather11 " + kind, d.Length, 1, rate, false); c.SetData(d, 0); return c;
    }
    void CollectWetMaterials() {
        var seen = new HashSet<Material>();
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
            if (r.bounds.center.y > 1.5f || r.bounds.size.y > 2.5f) continue;   // chỉ mặt đất / vỉa hè
            foreach (var m in r.sharedMaterials) {
                if (!m || seen.Contains(m) || !m.HasProperty("_Glossiness")) continue;
                string n = m.name.ToLowerInvariant();
                if (n.Contains("road") || n.Contains("lane") || n.Contains("concrete") || n.Contains("asphalt") || n.Contains("redtile") || n.Contains("faded_red") || n.Contains("stone") || n.Contains("pavement")) {
                    seen.Add(m); wetMats.Add(m); dryGloss.Add(m.GetFloat("_Glossiness"));
                }
            }
        }
    }
    public void SetState(Sky s) {
        State = s; target = s == Sky.Clear ? 0 : s == Sky.Drizzle ? .35f : 1f;
        nextChange = Time.time + Mathf.Lerp(minStateSeconds, maxStateSeconds, (float)rng.NextDouble());
    }
    void Update() {
        if (Time.time > nextChange) {
            // Chuỗi thời tiết hợp lý: quang <-> phùn <-> rào (không nhảy thẳng quang -> rào)
            SetState(State == Sky.Clear ? Sky.Drizzle : State == Sky.Rain ? Sky.Drizzle : (rng.NextDouble() < .45 ? Sky.Rain : Sky.Clear));
        }
        Intensity = Mathf.MoveTowards(Intensity, target, Time.deltaTime / 25f);
        Wetness = Mathf.MoveTowards(Wetness, Mathf.Clamp01(Intensity * 2.2f), Time.deltaTime / (Intensity > Wetness ? 40f : 240f));
        AlleyGame.WeatherWet = Wetness > .35f;
        emission.rateOverTime = Intensity * maxDrops / 1.1f;
        float wind = NeighborhoodWind04.StrengthAt(Time.time);
        var vel = rain.velocityOverLifetime; Vector3 w = NeighborhoodWind04.Direction * wind * (1.2f + Intensity * 2.2f);
        vel.x = w.x; vel.z = w.z; vel.y = Mathf.Lerp(-6.5f, -10.5f, Intensity);   // mưa phùn rơi chậm, hạt nhỏ
        main.startSizeY = Mathf.Lerp(.22f, .48f, Intensity);
        rainAudio.volume = Mathf.Lerp(rainAudio.volume, Intensity * (Indoors() ? .18f : .5f), Time.deltaTime * 2);
        if (Wetness > .3f && Random.value < Time.deltaTime * .6f && viewCamera) { dripAudio.transform.position = viewCamera.transform.position + Random.insideUnitSphere * 4; dripAudio.PlayOneShot(dripAudio.clip, Wetness * .25f); }
        if (Mathf.Abs(lastAppliedWetness - Wetness) < .005f && !(Wetness == 0 && lastAppliedWetness != 0)) return;
        lastAppliedWetness = Wetness;
        for (int i = 0; i < wetMats.Count; i++) if (wetMats[i]) wetMats[i].SetFloat("_Glossiness", Mathf.Lerp(dryGloss[i], .82f, Wetness * .85f));
    }
    float lastAppliedWetness = -1f;
    float indoorCheck; bool indoorCached;
    bool Indoors() {
        if (Time.time < indoorCheck || !viewCamera) return indoorCached; indoorCheck = Time.time + .4f;
        indoorCached = Physics.Raycast(viewCamera.transform.position, Vector3.up, 25f, ~0, QueryTriggerInteraction.Ignore); return indoorCached;
    }
    void LateUpdate() {
        if (!viewCamera || !rain) return;
        // Nguồn mưa đi theo người chơi, cao 9 m; trong nhà thì gần như tắt hạt (chỉ nghe tiếng).
        var p = viewCamera.transform.position; rain.transform.position = new Vector3(p.x, p.y + 9f, p.z) + viewCamera.transform.forward * 5f;
        var em = rain.emission; em.enabled = !Indoors() || Intensity > .9f;
    }
    void OnDisable() { for (int i = 0; i < wetMats.Count; i++) if (wetMats[i]) wetMats[i].SetFloat("_Glossiness", dryGloss[i]); AlleyGame.WeatherWet = false; }
}
