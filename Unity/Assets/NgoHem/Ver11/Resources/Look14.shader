// Bản 14 — hậu kỳ "Look14" cho Built-in RP (không cần package nào).
// Pass 0: lọc vùng sáng (ngưỡng mềm) + thu nhỏ   Pass 1: thu nhỏ   Pass 2: phóng to cộng dồn (bloom)
// Pass 3: ghép cuối: bloom, phơi sáng, cân bằng trắng, nén tông ACES, tương phản, bão hoà, tách tông sáng/tối,
//         nâng vùng tối, vignette, hạt phim, dither.
// Tại sao tự viết thay vì Post Processing Stack v2: project là Built-in RP thuần, không có package nào;
// một shader một lượt ghép (uber pass) rẻ hơn nhiều hiệu ứng riêng lẻ — hợp laptop RTX 3050.
Shader "Hidden/NgoHem/Look14" {
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex; float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _Threshold, _Knee, _BloomIntensity;
    float3 _BloomTint;
    float _Exposure, _Tonemap, _Contrast, _Saturation, _Vibrance, _Vignette, _Grain;
    float3 _WhiteBalance, _ShadowTint, _HighlightTint, _Lift;

    float3 Box4(float2 uv, float d) {
        float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d);
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb +
                tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }
    // ngưỡng mềm: vùng gần ngưỡng sáng dần lên thay vì bật/tắt cứng -> không viền răng cưa quanh đèn
    float3 Prefilter(float3 c) {
        float br = max(c.r, max(c.g, c.b));
        float soft = br - _Threshold + _Knee; soft = clamp(soft, 0, 2 * _Knee); soft = soft * soft / (4 * _Knee + 1e-5);
        float contrib = max(soft, br - _Threshold) / max(br, 1e-5);
        return c * contrib;
    }
    float4 FragPrefilter(v2f_img i) : SV_Target { return float4(Prefilter(min(Box4(i.uv, 1), 60)), 1); }
    float4 FragDown(v2f_img i) : SV_Target { return float4(Box4(i.uv, 1), 1); }
    float4 FragUp(v2f_img i) : SV_Target { return float4(Box4(i.uv, 0.5), 1); }

    // ACES xấp xỉ (Narkowicz 2015): nén vùng rất sáng mượt, giữ màu đậm ở trung tông
    float3 ACES(float3 x) { x *= 0.6; return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }
    float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

    float4 FragComposite(v2f_img i) : SV_Target {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        c += tex2D(_BloomTex, i.uv).rgb * _BloomIntensity * _BloomTint;
        c *= _Exposure * _WhiteBalance;
        c = lerp(saturate(c), ACES(c), _Tonemap);
        // tương phản quanh xám trung tính 0,18 (tuyến tính) -> không làm cháy vùng sáng như kéo quanh 0,5
        c = pow(max(c, 1e-5) / 0.18, _Contrast) * 0.18;
        float lum = dot(c, float3(0.2126, 0.7152, 0.0722));
        // vibrance: tăng bão hoà cho màu đang nhạt nhiều hơn màu đã đậm (da người không bị cam chói)
        float satNow = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
        c = lerp(lum.xxx, c, _Saturation * (1 + _Vibrance * (1 - saturate(satNow * 2))));
        // tách tông: vùng tối ngả một màu, vùng sáng ngả màu khác (kiểu phim/hoạt hình Ghibli)
        c *= lerp(_ShadowTint, _HighlightTint, smoothstep(0.05, 0.6, lum));
        c += _Lift * (1 - saturate(c));
        // vignette theo tỉ lệ màn hình
        float2 d = (i.uv - 0.5) * float2(_MainTex_TexelSize.z * _MainTex_TexelSize.y, 1);
        c *= lerp(1, 1 - _Vignette, smoothstep(0.25, 0.95, length(d) * 1.4));
        float n = Hash(i.uv * _MainTex_TexelSize.zw + frac(_Time.y * 7.1) * 117.0);
        c += (n - 0.5) * _Grain * 0.08 * (1 - saturate(lum));
        c += (Hash(i.uv * 913.7) - 0.5) / 255.0;   // dither: chống sọc màu ở trời và sương
        return float4(max(c, 0), 1);
    }
    ENDCG
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment FragPrefilter
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment FragDown
               ENDCG }
        Pass { Blend One One
               CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment FragUp
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment FragComposite
               ENDCG }
    }
    Fallback Off
}
