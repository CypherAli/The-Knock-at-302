Shader "Hidden/NgoHem/VHS"
{
 Properties { _MainTex("Frame",2D)="white"{} _Tracking("Tracking",Float)=1 _Grain("Grain",Float)=1 }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass { CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float _Clock,_Tracking,_Grain;
 float hash(float2 p){return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);}
 fixed4 frag(v2f_img i):SV_Target
 {
   float2 uv=i.uv;float tick=floor(_Clock*24);
   uv.x+=sin(uv.y*460+_Clock*7)*.00045*_Tracking;
   float2 d=uv-.5;uv+=d*dot(d,d)*.035;
   float3 c=tex2D(_MainTex,uv).rgb;
   c.r=tex2D(_MainTex,uv+float2(.0009*_Tracking,0)).r;c.b=tex2D(_MainTex,uv-float2(.0009*_Tracking,0)).b;
   c*=.99+.01*sin(uv.y*900*3.14159);
   c+=(hash(uv*float2(1440,900)+tick)-.5)*.012*_Grain;
   c*=1-smoothstep(.18,.71,length(d))*.78;
   c=lerp(dot(c,float3(.299,.587,.114)).xxx,c,.76);
   return float4(max(c,0),1);
 }
 ENDCG }
 }
 Fallback Off
}
