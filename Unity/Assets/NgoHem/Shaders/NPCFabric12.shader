Shader "NgoHem/NPCFabric12" {
 Properties{[HideInInspector]_MainTex("UV",2D)="white"{} _Color("Fabric",Color)=(.3,.03,.03,1) _Pattern("Floral print",Range(0,1))=0 _Glossiness("Smoothness",Range(0,1))=.15}
 SubShader{Tags{"RenderType"="Opaque"}Cull Off
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 fixed4 _Color;float _Pattern,_Glossiness;struct Input{float2 uv_MainTex;};sampler2D _MainTex;
 void surf(Input i,inout SurfaceOutputStandard o){float2 uv=i.uv_MainTex;float weave=.96+.04*sin(uv.x*1600)*sin(uv.y*1500);float2 cell=frac(uv*36)-.5;float a=atan2(cell.y,cell.x),r=length(cell);float flower=1-smoothstep(.16+.05*cos(a*5),.20+.05*cos(a*5),r);float center=1-smoothstep(.025,.045,r);fixed3 print=lerp(_Color.rgb*1.8,fixed3(.19,.16,.09),center);o.Albedo=lerp(_Color.rgb,print,flower*_Pattern*.65)*weave;o.Metallic=0;o.Smoothness=_Glossiness;}
 ENDCG
 }Fallback "Standard"
}
