Shader "NgoHem/WorldText07" {
 Properties{_MainTex("Font atlas",2D)="white"{} _Color("Color",Color)=(1,1,1,1)}
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"}Lighting Off ZTest LEqual ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;fixed4 _Color;
 struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct v2f{float4 position:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 v2f vert(appdata v){v2f o;o.position=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
 fixed4 frag(v2f i):SV_Target{return fixed4(i.color.rgb,i.color.a*tex2D(_MainTex,i.uv).a);}
 ENDCG}
 }
}
