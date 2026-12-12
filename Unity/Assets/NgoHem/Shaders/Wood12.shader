Shader "NgoHem/Wood12" {
 Properties{_MainTex("UV",2D)="white"{} _Color("Wood",Color)=(.24,.13,.065,1) _Glossiness("Smoothness",Range(0,1))=.30}
 SubShader{Tags{"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard
 #pragma target 3.0
 fixed4 _Color;float _Glossiness;struct Input{float2 uv_MainTex;};
 void surf(Input i,inout SurfaceOutputStandard o){float2 uv=i.uv_MainTex;float grain=sin(uv.x*480+sin(uv.y*5)*1.1+sin(uv.x*61)*.7);float pores=sin(uv.x*1900)*sin(uv.y*130);o.Albedo=_Color.rgb*(.97+.035*grain+.01*pores);o.Smoothness=_Glossiness;o.Metallic=0;}
 ENDCG
 }Fallback "Standard"
}
