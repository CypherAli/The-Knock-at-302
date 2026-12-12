using UnityEngine;
using System.Collections.Generic;

// Giữ game mượt trên laptop (i7-1355U / RTX 3050 4GB) mà không làm xấu cảnh đêm:
//  1. Ngân sách đèn: chỉ N đèn gần nhất được bật, 2 đèn gần nhất mới đổ bóng (đèn xa mờ dần, không "bụp").
//  2. Thiết lập chất lượng hợp lý cho map ngõ hẹp: bóng 30 m, 2 cascade, LOD bias vừa phải, khoá 60 FPS.
//  3. Tự điều chỉnh: nếu FPS trung bình < 50 trong 3 giây thì giảm phản chiếu gương / số đèn; > 58 thì nâng lại.
//  F9: đổi mức đồ hoạ Thấp / Vừa / Cao. F10: hiện FPS.
[DefaultExecutionOrder(-50)]
public class PerformanceGuard11 : MonoBehaviour {
    public enum Tier { Low, Medium, High }
    public Tier tier = Tier.Medium;
    public bool adaptive = true, showFps;
    public int targetFps = 60;
    public Light[] ignoreLights;                       // đèn pin, đèn cutscene…
    public float Fps { get; private set; }

    class Managed { public Light light; public float baseIntensity; public LightShadows shadows; public float weight, priority; public bool flickers; }
    readonly List<Managed> lights = new List<Managed>();
    Camera cam; ReflectionManager05 reflections; float avgDt = 1 / 60f, adaptTimer, scanTimer; int maxLights, shadowLights; GUIStyle style;
    readonly List<Managed> sorted = new List<Managed>();

    void Start() {
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = targetFps; QualitySettings.maxQueuedFrames = 2;
        reflections = FindAnyObjectByType<ReflectionManager05>();
        var g = FindAnyObjectByType<AlleyGame>(); if (g && g.view) cam = g.view.GetComponent<Camera>(); if (!cam) cam = Camera.main;
        var ignore = new HashSet<Light>(ignoreLights ?? new Light[0]); if (g) { ignore.Add(g.flashlight); ignore.Add(g.streetLamp); }
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
            if (!l.enabled || ignore.Contains(l) || l.type == LightType.Directional || l.GetComponentInParent<AlleyGame>()) continue;
            lights.Add(new Managed { light = l, baseIntensity = l.intensity, flickers = l.TryGetComponent<AlleyFlicker>(out _), shadows = l.shadows, weight = l.enabled ? 1 : 0 });
        }
        Apply(tier);
    }
    public void Apply(Tier t) {
        tier = t;
        QualitySettings.shadowDistance = t == Tier.Low ? 18 : t == Tier.Medium ? 30 : 45;
        QualitySettings.shadowCascades = t == Tier.High ? 4 : 2;
        QualitySettings.shadowResolution = t == Tier.Low ? ShadowResolution.Low : t == Tier.Medium ? ShadowResolution.Medium : ShadowResolution.High;
        QualitySettings.globalTextureMipmapLimit = t == Tier.Low ? 1 : 0;
        QualitySettings.antiAliasing = t == Tier.Low ? 0 : 2;
        QualitySettings.pixelLightCount = t == Tier.Low ? 3 : t == Tier.Medium ? 5 : 8;
        QualitySettings.lodBias = t == Tier.Low ? .6f : t == Tier.Medium ? .9f : 1.4f;
        QualitySettings.anisotropicFiltering = t == Tier.Low ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
        QualitySettings.particleRaycastBudget = 64; QualitySettings.softParticles = false;
        maxLights = t == Tier.Low ? 6 : t == Tier.Medium ? 10 : 16; shadowLights = t == Tier.Low ? 1 : t == Tier.Medium ? 2 : 4;
        if (reflections) {
            reflections.mirrorResolution = t == Tier.Low ? 720 : t == Tier.Medium ? 900 : 1080;   // Bản 14: 512 làm gương vỡ hạt
            reflections.glassResolution = t == Tier.Low ? 96 : t == Tier.Medium ? 160 : 256;
            reflections.maxPlanesPerFrame = t == Tier.High ? 2 : 1;
        }
        var w = FindAnyObjectByType<NightWeather11>(); if (w) w.maxDrops = t == Tier.Low ? 600 : t == Tier.Medium ? 1100 : 1600;
        if (cam) { cam.farClipPlane = t == Tier.Low ? 90 : 140; cam.layerCullSpherical = true; }
    }
    void Update() {
        avgDt = Mathf.Lerp(avgDt, Time.unscaledDeltaTime, .05f); Fps = 1f / Mathf.Max(avgDt, .0001f);
        if (Input.GetKeyDown(KeyCode.F9)) { adaptive = false; Apply((Tier)(((int)tier + 1) % 3)); }
        if (Input.GetKeyDown(KeyCode.F10)) showFps = !showFps;
        if (adaptive && (adaptTimer += Time.unscaledDeltaTime) > 3f) {
            adaptTimer = 0;
            if (Fps < targetFps * .82f && tier > Tier.Low) Apply(tier - 1);
            else if (Fps > targetFps * .97f && tier < Tier.Medium) Apply(tier + 1);   // tự nâng tối đa tới Vừa
        }
        BudgetLights();
    }
    void BudgetLights() {
        if (!cam || lights.Count == 0) return;
        Vector3 p = cam.transform.position;
        if ((scanTimer -= Time.unscaledDeltaTime) <= 0) {
            scanTimer = .25f; sorted.Clear();
            foreach (var entry in lights) {
                if (!entry.light || !entry.light.gameObject.activeInHierarchy) continue;
                var l = entry.light;
                entry.priority = (l.transform.position - p).sqrMagnitude / Mathf.Max(.1f, l.range * l.range);
                sorted.Add(entry);
            }
            sorted.Sort((a,b) => a.priority.CompareTo(b.priority));
        }
        for (int i = 0; i < sorted.Count; i++) {
            var m = sorted[i]; if (!m.light) continue;
            float want = i < maxLights ? 1 : 0;
            m.weight = Mathf.MoveTowards(m.weight, want, Time.unscaledDeltaTime * 2.5f);   // mờ dần 0,4 s
            bool on = m.weight > .01f;
            if (m.light.enabled != on) m.light.enabled = on;
            if (on) {
                // Giữ nhấp nháy của AlleyFlicker: chỉ nhân hệ số khi script khác không điều khiển cường độ
                if (!m.flickers && !Mathf.Approximately(m.light.intensity, m.baseIntensity * m.weight)) m.light.intensity = m.baseIntensity * m.weight;
                var shadows = i < shadowLights ? m.shadows : LightShadows.None;
                if (m.light.shadows != shadows) m.light.shadows = shadows;
            }
        }
    }
    void OnGUI() {
        if (!showFps) return; if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 13 };
        GUI.Label(new Rect(Screen.width - 230, 8, 220, 60), $"{Fps:0} FPS  ·  {tier}\nĐèn bật: {Mathf.Min(maxLights, lights.Count)}/{lights.Count}  ·  F9 đổi mức", style);
    }
}
