Shader "NgoHem/FlashlightLens10" {
 Properties{_Glow("Intensity",Float)=3 _Color("Warm neutral LED",Color)=(1,.96,.88,1)}
 SubShader{Tags{"Queue"="Transparent+10" "RenderType"="Transparent"} Cull Off ZWrite Off Blend One One
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Glow;fixed4 _Color;
 struct v2f{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;float3 forward:TEXCOORD2;};
 v2f vert(appdata_base v){v2f o;o.p=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.forward=UnityObjectToWorldDir(float3(0,0,1));o.uv=v.texcoord;return o;}
 fixed4 frag(v2f i):SV_Target{float r=length(i.uv-.5)*2;float front=saturate(dot(normalize(_WorldSpaceCameraPos-i.world),normalize(i.forward)));float core=pow(saturate(1-r),5);float halo=pow(saturate(1-r),2)*.10;float glow=(core+halo)*pow(front,6)*_Glow;return fixed4(_Color.rgb*glow,1);}
 ENDCG}
 }
}
