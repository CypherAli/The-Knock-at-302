Shader "NgoHem/GuardCloth01" {
 Properties {_Color("Fabric",Color)=(.23,.32,.44,1)}
 SubShader {Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 fixed4 _Color;
 struct Input {float3 worldPos;};
 void surf(Input IN,inout SurfaceOutputStandard o){
  float weave=sin(IN.worldPos.x*4200)*sin(IN.worldPos.y*4200);
  o.Albedo=_Color.rgb*(.985+.015*weave);o.Smoothness=.14;o.Metallic=0;o.Alpha=1;
 }
 ENDCG
 }Fallback "Standard"
}

