Shader "NgoHem/NPCShadow12" {
 Properties{_Color("Soot",Color)=(.002,.002,.002,1) _Rim("Ash edge",Range(0,.1))=.012}
 SubShader{Tags{"RenderType"="Opaque"}Cull Back
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Color;float _Rim;struct v2f{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 world:TEXCOORD1;};
 v2f vert(appdata_base v){v2f o;o.p=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
 fixed4 frag(v2f i):SV_Target{float edge=pow(1-saturate(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.world))),3);float ash=.5+.5*sin(i.world.x*120+sin(i.world.z*83)+i.world.y*177);return fixed4(_Color.rgb+edge*_Rim*(.7+.3*ash),1);}
 ENDCG}
 }
}
