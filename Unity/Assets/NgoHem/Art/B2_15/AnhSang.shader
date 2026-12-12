Shader "Hidden/NgoHem/B2/Anh sang" {
 Properties { _MainTex ("Camera",2D)="white"{} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  CGINCLUDE
  #include "UnityCG.cginc"
  UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
  sampler2D _MainTex,_NearAO,_Soft;
  float4 _MainTex_TexelSize,_NearAO_TexelSize;
  float2 _Lens;
  float Eye(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));}
  float3 P(float2 uv){
    float z=Eye(uv);
    return float3((uv*2-1)*_Lens*z,z);
  }
  float3 D(float3 a,float3 b){ return abs(a.z)<abs(b.z)?a:b; }
  half2 occlusion(v2f_img i) : SV_Target{
    float2 uv=i.uv;
    float3 p=P(uv);
    if(p.z>18 || p.z<.06)return half2(1,p.z);
    float2 w=abs(_MainTex_TexelSize.xy);
    float3 x=D(P(uv+float2(w.x,0))-p,p-P(uv-float2(w.x,0)));
    float3 y=D(P(uv+float2(0,w.y))-p,p-P(uv-float2(0,w.y)));
    float3 n=-normalize(cross(x,y)+float3(0,0,1e-11));
    float radius=clamp(.172/p.z,.005,.215);
    float angle=frac(dot(floor(uv*_ScreenParams.xy*.5),float2(.754877,.56984)))*6.283;
    float2 v=float2(cos(angle),sin(angle));
    float o=0;
    [unroll] for(int k=0;k<14;k++){
        float2 offset=(v*radius/_Lens)*(.087+k*.064);
        float3 delta=P(uv+offset)-p;
        float inv=rsqrt(dot(delta,delta)+.000019);
        float amount=saturate((dot(n,delta)-.0032)*inv-.072);
        o+=amount*saturate(1-dot(delta,delta)*5.25);
        v=float2(-.73737*v.x+.67549*v.y,-.67549*v.x-.73737*v.y);
    }
    float fade=1-smoothstep(10,18,p.z);
    return half2(max(.38,1-o*.168*fade),p.z);
  }
  half4 glow(v2f_img i):SV_Target{
    float2 t=abs(_MainTex_TexelSize.xy)*1.5;
    half3 c=(tex2D(_MainTex,i.uv+t).rgb+tex2D(_MainTex,i.uv-t).rgb+
        tex2D(_MainTex,i.uv+float2(-t.x,t.y)).rgb+tex2D(_MainTex,i.uv+float2(t.x,-t.y)).rgb)*.25;
    return half4(max(0,c-.715),1);
  }
  half4 finish(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float2 depthUV=uv;
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)depthUV.y=1-depthUV.y;
    #endif
    float z=Eye(depthUV);
    half3 c=tex2D(_MainTex,uv).rgb;
    float ao=.023,total=.023;
    [unroll] for(int x=-1;x<=1;x++) [unroll] for(int y=-1;y<=1;y++){
       float2 tap=tex2D(_NearAO,depthUV+float2(x,y)*_NearAO_TexelSize.xy).rg;
       float w=rcp(1+65*abs(tap.y-z));
       ao+=w*tap.x;total+=w;
    }
    float2 t=abs(_MainTex_TexelSize.xy)*8;
    half3 g=tex2D(_Soft,uv).rgb*.20;
    [unroll] for(int k=0;k<8;k++){
       float2 unit=float2(cos(k*2.39996),sin(k*2.39996));
       g+=tex2D(_Soft,uv+t*unit*(.6+.29*k)).rgb*.1;
    }
    c*=pow(saturate(ao/total),1.54);
    c+=g*.115;
    // Gently roll off the highlights on the whitewashed walls.
    c=min(c,.36)+.6*(1-exp(-max(0,c-.36)*1.667));
    float l=dot(c,float3(.24,.68,.08));
    c=lerp(l.xxx,c,.955);
    c*=1-.139*dot(uv-.5,uv-.5);
    return half4(c,1);
  }
  ENDCG
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert_img
   #pragma fragment occlusion
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert_img
   #pragma fragment glow
   ENDCG
  }
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert_img
   #pragma fragment finish
   ENDCG
  }
 }
 Fallback Off
}
