Shader "NgoHem/HairCutout12" {
 Properties{_Color("Tint",Color)=(.1,.1,.1,1) _MainTex("Hair alpha",2D)="white"{} _Cutoff("Cutout",Range(0,1))=.3 _Glossiness("Smoothness",Range(0,1))=.1}
 SubShader{Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"}Cull Off
 CGPROGRAM
 #pragma surface surf Standard alphatest:_Cutoff addshadow
 #pragma target 3.0
 sampler2D _MainTex;fixed4 _Color;float _Glossiness;struct Input{float2 uv_MainTex;};
 void surf(Input i,inout SurfaceOutputStandard o){fixed4 c=tex2D(_MainTex,i.uv_MainTex)*_Color;o.Albedo=c.rgb;o.Alpha=c.a;o.Smoothness=_Glossiness;o.Metallic=0;}
 ENDCG
 }Fallback "Transparent/Cutout/Diffuse"
}
