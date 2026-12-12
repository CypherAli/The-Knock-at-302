Shader "NgoHem/GuardHair01" {
 Properties {_MainTex("Flow coordinates",2D)="white"{} _Color("Silver tone",Color)=(.6,.63,.67,1) _Glossiness("Smoothness",Range(0,1))=.28}
 SubShader {Tags {"RenderType"="Opaque"} Cull Off
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.0
 fixed4 _Color;half _Glossiness;
 struct Input {float2 uv_MainTex;float3 worldPos;};
 void surf(Input IN,inout SurfaceOutputStandard o){
  float strand=.985+.015*sin(IN.uv_MainTex.x*95+sin(IN.uv_MainTex.y*25)*.8);
  float root=lerp(.85,1,smoothstep(0,.38,IN.uv_MainTex.y));
  o.Albedo=_Color.rgb*strand*root;o.Metallic=0;o.Smoothness=_Glossiness;o.Alpha=1;
 }
 ENDCG
 }Fallback "Standard"
}

