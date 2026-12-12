using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Bản 14 — "Look14": hai bộ hình ảnh cho Ngõ 13, bấm F7 để đổi.
//   NGÀY (kiểu Sunwind): nắng ấm xiên 48°, bầu trời tranh vẽ có mây bông, sương xanh nhạt ở xa,
//        ánh sáng môi trường 3 tông (trời xanh / ngang vàng nhạt / đất nâu), màu đậm và tươi.
//   ĐÊM (kinh dị): giữ trời, trăng, sương gốc của scene; chỉ thêm hậu kỳ: vùng tối ngả xanh, vùng sáng ngả vàng đèn
//        natri, quầng sáng quanh đèn, vignette, hạt phim nhẹ.
// Tự cài vào camera người chơi khi load scene -> không phải sửa scene bằng tay. Lựa chọn được nhớ qua PlayerPrefs.
// Vì sao "đẹp hơn" đến từ đây: ảnh Sunwind đẹp phần lớn nhờ ÁNH SÁNG + HẬU KỲ MÀU, không phải nhờ mô hình chi tiết.
[RequireComponent(typeof(Camera))]
public class Look14 : MonoBehaviour {
    public enum Mode { Day, Night }
    public static Mode StartMode = Mode.Day;
    public static bool AutoInstall = false;   // Bản 14b: người dùng giữ màu gốc -> KHÔNG tự gắn; đặt true để bật lại (F7)          // đổi thành Night nếu muốn game mở vào cảnh đêm
    const string PrefKey = "NgoHem.Look14.Mode";

    [System.Serializable]
    public class Grade {
        public float exposure = 1, tonemap = 1, contrast = 1.1f, saturation = 1.2f, vibrance = .3f;
        public float temperature, vignette = .2f, grain, bloomThreshold = 1, bloomKnee = .5f, bloomIntensity = .5f;
        public Color bloomTint = Color.white, shadowTint = Color.white, highlightTint = Color.white, lift = Color.black;
    }
    // Số liệu chọn để giống ảnh Sunwind: bão hoà ~1,3, tương phản nhẹ, tối ngả lam, sáng ngả vàng, quầng sáng mềm.
    public Grade day = new Grade {
        exposure = 1.0f, tonemap = 1f, contrast = 1.12f, saturation = 1.32f, vibrance = .35f, temperature = .10f,
        vignette = .14f, grain = 0f, bloomThreshold = 1.05f, bloomKnee = .5f, bloomIntensity = .55f,
        shadowTint = new Color(.92f, .98f, 1.07f), highlightTint = new Color(1.05f, 1.0f, .93f), lift = new Color(.012f, .016f, .022f)
    };
    public Grade night = new Grade {   // đã thử trên ảnh hành lang B2: đen giữ sâu, tối ngả lam, đèn ngả vàng natri
        exposure = 1.12f, tonemap = .8f, contrast = 1.16f, saturation = .95f, vibrance = .2f, temperature = -.04f,
        vignette = .32f, grain = .06f, bloomThreshold = .85f, bloomKnee = .6f, bloomIntensity = .8f, bloomTint = new Color(1f, .92f, .8f),
        shadowTint = new Color(.92f, .98f, 1.08f), highlightTint = new Color(1.07f, 1.0f, .88f), lift = new Color(.002f, .004f, .008f)
    };
    [Header("Ngày")] public Color sunColor = new Color(1f, .93f, .80f);
    public float sunIntensity = 1.35f; public Vector3 sunEuler = new Vector3(48, -35, 0);
    public Color ambientSky = new Color(.52f, .66f, .86f), ambientEquator = new Color(.60f, .62f, .55f), ambientGround = new Color(.27f, .24f, .19f);
    public Color dayFog = new Color(.68f, .79f, .90f); public float dayFogStart = 25, dayFogEnd = 260;

    public Mode Current { get; private set; }
    Material post, sky; Camera cam; AlleyGame game; Light sun; bool createdSun;
    readonly List<Light> dayOff = new List<Light>();
    Behaviour weather; bool weatherWasOn;
    // trạng thái đêm gốc để trả lại nguyên vẹn
    struct NightState { public bool fog; public FogMode fogMode; public Color fogColor, aSky, aEq, aGround; public float fogDensity, fogStart, fogEnd, ambientIntensity;
        public AmbientMode ambientMode; public Material skybox; public Color sunColor; public float sunIntensity; public Quaternion sunRot; public LightShadows sunShadows; public float sunStrength; public bool sunEnabled; }
    NightState saved;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install() { if (!AutoInstall) return; SceneManager.sceneLoaded += (s, m) => Attach(); Attach(); }
    static void Attach() {
        var g = FindAnyObjectByType<AlleyGame>(); if (!g || !g.view) return;
        var c = g.view.GetComponent<Camera>(); if (c && !c.GetComponent<Look14>()) c.gameObject.AddComponent<Look14>();
    }

    void Start() {
        cam = GetComponent<Camera>(); cam.allowHDR = true;
        game = FindAnyObjectByType<AlleyGame>();
        var ps = Shader.Find("Hidden/NgoHem/Look14"); if (ps && ps.isSupported) post = new Material(ps) { hideFlags = HideFlags.DontSave };
        var ss = Shader.Find("NgoHem/Look14Sky"); if (ss) sky = new Material(ss) { hideFlags = HideFlags.DontSave };
        if (!post) Debug.LogWarning("[Bản 14] Không tìm thấy shader Hidden/NgoHem/Look14 (phải nằm trong thư mục Resources).");
        sun = FindSun();
        weather = FindAnyObjectByType<NightWeather11>(); weatherWasOn = weather && weather.enabled;
        saved = new NightState {
            fog = RenderSettings.fog, fogMode = RenderSettings.fogMode, fogColor = RenderSettings.fogColor, fogDensity = RenderSettings.fogDensity,
            fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance, ambientMode = RenderSettings.ambientMode,
            aSky = RenderSettings.ambientSkyColor, aEq = RenderSettings.ambientEquatorColor, aGround = RenderSettings.ambientGroundColor,
            ambientIntensity = RenderSettings.ambientIntensity, skybox = RenderSettings.skybox,
            sunColor = sun ? sun.color : Color.white, sunIntensity = sun ? sun.intensity : 0, sunRot = sun ? sun.transform.rotation : Quaternion.identity,
            sunShadows = sun ? sun.shadows : LightShadows.None, sunStrength = sun ? sun.shadowStrength : 1, sunEnabled = sun && sun.enabled
        };
        Apply((Mode)PlayerPrefs.GetInt(PrefKey, (int)StartMode));
    }
    Light FindSun() {
        Light best = null;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional && (!best || l.intensity > best.intensity)) best = l;
        if (!best) { best = new GameObject("Sun14 (Bản 14)").AddComponent<Light>(); best.type = LightType.Directional; best.enabled = false; createdSun = true; }
        return best;
    }

    void Update() {
        if (Input.GetKeyDown(KeyCode.F7)) { Apply(Current == Mode.Day ? Mode.Night : Mode.Day); PlayerPrefs.SetInt(PrefKey, (int)Current); }
    }
    public void Apply(Mode m) {
        Current = m;
        if (m == Mode.Day) {
            if (sky) { sky.SetVector("_SunDir", -(Quaternion.Euler(sunEuler) * Vector3.forward)); RenderSettings.skybox = sky; }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = dayFog;
            RenderSettings.fogStartDistance = dayFogStart; RenderSettings.fogEndDistance = dayFogEnd;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientIntensity = 1;
            RenderSettings.ambientSkyColor = ambientSky; RenderSettings.ambientEquatorColor = ambientEquator; RenderSettings.ambientGroundColor = ambientGround;
            if (sun) { sun.enabled = true; sun.color = sunColor; sun.intensity = sunIntensity; sun.transform.rotation = Quaternion.Euler(sunEuler);
                       sun.shadows = LightShadows.Soft; sun.shadowStrength = .78f; sun.shadowBias = .05f; sun.shadowNormalBias = .4f; }
            RenderSettings.sun = sun;
            if (weather) weather.enabled = false;            // nắng thì không mưa
        } else {
            RenderSettings.skybox = saved.skybox; RenderSettings.fog = saved.fog; RenderSettings.fogMode = saved.fogMode; RenderSettings.fogColor = saved.fogColor;
            RenderSettings.fogDensity = saved.fogDensity; RenderSettings.fogStartDistance = saved.fogStart; RenderSettings.fogEndDistance = saved.fogEnd;
            RenderSettings.ambientMode = saved.ambientMode; RenderSettings.ambientIntensity = saved.ambientIntensity;
            RenderSettings.ambientSkyColor = saved.aSky; RenderSettings.ambientEquatorColor = saved.aEq; RenderSettings.ambientGroundColor = saved.aGround;
            if (sun) { sun.color = saved.sunColor; sun.intensity = saved.sunIntensity; sun.transform.rotation = saved.sunRot; sun.shadows = saved.sunShadows;
                       sun.shadowStrength = saved.sunStrength; sun.enabled = saved.sunEnabled && !createdSun; }
            foreach (var l in dayOff) if (l) l.enabled = true;   // PerformanceGuard11 sẽ tự chia ngân sách đèn lại
            dayOff.Clear();
            if (weather) weather.enabled = weatherWasOn;
        }
        DynamicGI.UpdateEnvironment();
        Debug.Log("[Bản 14] Look14: " + (m == Mode.Day ? "NGÀY" : "ĐÊM") + " (F7 để đổi)");
    }
    // Ban ngày tắt đèn đường/đèn phòng: chạy SAU PerformanceGuard11 (nó bật lại đèn trong Update mỗi khung).
    void LateUpdate() {
        if (Current != Mode.Day) return;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) {
            if (!l.enabled || l == sun || l.type == LightType.Directional) continue;
            if (game && (l == game.flashlight || l.transform.IsChildOf(game.transform))) continue;   // đèn pin người chơi giữ nguyên
            l.enabled = false; if (!dayOff.Contains(l)) dayOff.Add(l);
        }
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst) {
        if (!post) { Graphics.Blit(src, dst); return; }
        var g = Current == Mode.Day ? day : night;
        // bloom kiểu "dual filter": thu nhỏ 5 lần rồi phóng to cộng dồn -> quầng rộng, mềm, rẻ
        post.SetFloat("_Threshold", g.bloomThreshold); post.SetFloat("_Knee", Mathf.Max(.01f, g.bloomKnee));
        const int levels = 5; var mips = new RenderTexture[levels];
        int w = Mathf.Max(1, src.width / 2), h = Mathf.Max(1, src.height / 2); int n = 0;
        for (; n < levels && w >= 8 && h >= 8; n++, w /= 2, h /= 2) {
            mips[n] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR); mips[n].filterMode = FilterMode.Bilinear;
            Graphics.Blit(n == 0 ? src : mips[n - 1], mips[n], post, n == 0 ? 0 : 1);
        }
        for (int i = n - 2; i >= 0; i--) Graphics.Blit(mips[i + 1], mips[i], post, 2);
        post.SetTexture("_BloomTex", n > 0 ? mips[0] : Texture2D.blackTexture);
        post.SetFloat("_BloomIntensity", g.bloomIntensity); post.SetColor("_BloomTint", g.bloomTint.linear);
        post.SetFloat("_Exposure", g.exposure); post.SetFloat("_Tonemap", g.tonemap); post.SetFloat("_Contrast", g.contrast);
        post.SetFloat("_Saturation", g.saturation); post.SetFloat("_Vibrance", g.vibrance); post.SetFloat("_Vignette", g.vignette); post.SetFloat("_Grain", g.grain);
        // nhiệt độ màu: >0 ấm (thêm đỏ, bớt lam), <0 lạnh
        post.SetVector("_WhiteBalance", new Vector3(1 + g.temperature * .25f, 1 + g.temperature * .03f, 1 - g.temperature * .3f));
        post.SetVector("_ShadowTint", (Vector4)g.shadowTint); post.SetVector("_HighlightTint", (Vector4)g.highlightTint); post.SetVector("_Lift", (Vector4)g.lift);
        Graphics.Blit(src, dst, post, 3);
        for (int i = 0; i < n; i++) RenderTexture.ReleaseTemporary(mips[i]);
    }
    void OnDestroy() { if (post) Destroy(post); if (sky) Destroy(sky); }
}
