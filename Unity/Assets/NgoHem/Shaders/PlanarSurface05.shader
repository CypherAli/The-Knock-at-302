Shader "NgoHem/PlanarSurface05" {
 Properties{_MainTex("Real planar reflection",2D)="black"{} _Tint("Tint",Color)=(.91,.95,.96,1) _IsGlass("Glass",Float)=0}
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float4 _Tint;float _IsGlass,_CCTVView09;
 struct v2f{float4 pos:SV_POSITION;float4 screen:TEXCOORD0;float3 world:TEXCOORD1;float3 normal:TEXCOORD2;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.pos);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);return o;}
 fixed4 frag(v2f i):SV_Target{float2 uv=i.screen.xy/i.screen.w;fixed3 reflection=tex2D(_MainTex,uv).rgb*_Tint.rgb;if(_CCTVView09>.5&&_IsGlass>.5)reflection=fixed3(.035,.055,.07);float facing=abs(dot(normalize(_WorldSpaceCameraPos-i.world),normalize(i.normal)));float fresnel=.075+.72*pow(1-facing,5);return fixed4(reflection,lerp(1,saturate(fresnel),_IsGlass));}
 ENDCG}
 }
}
