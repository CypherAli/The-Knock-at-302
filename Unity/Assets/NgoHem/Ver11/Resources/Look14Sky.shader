// Bản 14 — bầu trời ban ngày kiểu tranh (giống Sunwind): dải màu xanh đậm -> xanh nhạt ở chân trời,
// mặt trời có quầng, mây bông vẽ bằng nhiễu fbm chiếu lên một "trần mây" phẳng, đổ bóng 2 tông (sáng/xám xanh)
// cho cảm giác vẽ tay thay vì mây thật. Không dùng texture -> không tốn bộ nhớ, không vỡ hạt ở góc nào.
Shader "NgoHem/Look14Sky" {
    Properties {
        _Zenith ("Đỉnh trời", Color) = (0.04, 0.22, 0.72, 1)
        _Horizon ("Chân trời", Color) = (0.50, 0.72, 0.95, 1)
        _Ground ("Dưới chân trời", Color) = (0.55, 0.62, 0.62, 1)
        _SunColor ("Mặt trời", Color) = (1.0, 0.93, 0.78, 1)
        _CloudLit ("Mây sáng", Color) = (1.0, 0.99, 0.96, 1)
        _CloudShade ("Mây tối", Color) = (0.62, 0.70, 0.84, 1)
        _CloudCover ("Độ phủ mây", Range(0,1)) = 0.46
        _CloudSpeed ("Tốc độ mây", Float) = 0.004
        _SunDir ("Hướng mặt trời", Vector) = (0.3, 0.6, -0.7, 0)
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Zenith, _Horizon, _Ground, _SunColor, _CloudLit, _CloudShade, _SunDir;
            float _CloudCover, _CloudSpeed;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
            float Fbm(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * N(p); p = p * 2.03 + 17.1; a *= 0.5; } return s; }
            float4 frag(v2f i) : SV_Target {
                float3 d = normalize(i.dir); float3 sun = normalize(_SunDir.xyz);
                float up = d.y;
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(up), 0.55));
                sky = lerp(sky, _Ground.rgb, saturate(-up * 4));
                float sd = dot(d, sun);
                sky += _SunColor.rgb * (pow(saturate(sd), 600) * 18 + pow(saturate(sd), 12) * 0.35);   // đĩa + quầng
                if (up > 0.02) {
                    // chiếu tia nhìn lên trần mây phẳng: mây gần đầu to, xa chân trời nhỏ dần như thật
                    float2 p = d.xz / (up + 0.12) * 0.75 + _Time.y * _CloudSpeed * float2(1, 0.35);
                    float n = Fbm(p);
                    float cover = smoothstep(1 - _CloudCover, 1 - _CloudCover + 0.07, n);
                    // bóng mây 2 tông: lấy mẫu dịch về phía mặt trời, chỗ dày hơn -> tối (kiểu cel)
                    float n2 = Fbm(p + sun.xz * 0.12);
                    float shade = smoothstep(0.0, 0.035, n2 - n + 0.015);
                    float3 cloud = lerp(_CloudShade.rgb, _CloudLit.rgb, shade) * (1 + pow(saturate(sd), 6) * 0.25);
                    cover *= smoothstep(0.02, 0.18, up);   // mây tan dần sát chân trời -> không cắt cứng
                    sky = lerp(sky, cloud, cover);
                }
                return float4(sky, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
