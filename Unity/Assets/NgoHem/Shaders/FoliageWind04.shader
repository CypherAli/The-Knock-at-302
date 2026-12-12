Shader "NgoHem/FoliageWind04" {
 Properties {
  _MainTex("Albedo + cutout",2D)="white"{}
  _BumpMap("Normal",2D)="bump"{}
  _Color("Tint",Color)=(1,1,1,1)
  _Cutoff("Leaf cutout",Range(0,1))=0.45
  _Glossiness("Smoothness",Range(0,1))=0.18
  _Amplitude("Branch displacement metres",Float)=0.5
  _Flutter("Leaf flutter metres",Float)=0.035
 }
 SubShader {
  Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True"}
  Cull Off
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows vertex:vert addshadow alphatest:_Cutoff
  sampler2D _MainTex,_BumpMap;
  fixed4 _Color;half _Glossiness;float _Amplitude,_Flutter;
  float4 _HanoiWind04;float _HanoiWindTime04;
  struct Input {float2 uv_MainTex;float2 uv_BumpMap;float facing:VFACE;};
  void vert(inout appdata_full v) {
   float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
   float phase=v.color.b*6.2831853;
   float sway=sin(_HanoiWindTime04*.83+phase)*.75+sin(_HanoiWindTime04*1.37+phase*.7)*.25;
   float bend=v.color.r*_Amplitude*_HanoiWind04.w;
   p.xz+=_HanoiWind04.xz*(sway*bend);
   float flutter=sin(_HanoiWindTime04*5.1+phase)*v.color.g*_Flutter*_HanoiWind04.w;
   p.y+=flutter;p.xz+=float2(.45,-.3)*flutter;
   v.vertex=mul(unity_WorldToObject,float4(p,1));
  }
  void surf(Input IN,inout SurfaceOutputStandard o) {
   fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color;
   o.Albedo=c.rgb;o.Alpha=c.a;o.Metallic=0;o.Smoothness=_Glossiness;
   o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_BumpMap));
   o.Normal.z*=IN.facing>=0?1:-1;
   // Small leaf transmission preserves shape against a dim sky, without glowing foliage.
   o.Emission=c.rgb*.012;
  }
  ENDCG
 }
 FallBack "Transparent/Cutout/Diffuse"
}
