Shader "NgoHem/GuardEye10" {
 Properties{[HideInInspector]_MainTex("UV",2D)="white"{} _IrisColor("Ocean blue iris",Color)=(.035,.20,.40,1) _LidColor("Eyelid skin",Color)=(.43,.32,.27,1) _Blink("Blink",Range(0,1))=0 _Gaze("Gaze",Vector)=(0,0,0,0)}
 SubShader{Tags{"RenderType"="Opaque"} Cull Off
 CGPROGRAM
 #pragma surface surf StandardSpecular fullforwardshadows
 #pragma target 3.0
 struct Input{float2 uv_MainTex;};
 fixed4 _IrisColor,_LidColor;float _Blink;float4 _Gaze;
 void surf(Input i,inout SurfaceOutputStandardSpecular o){
  float2 uv=i.uv_MainTex-.5;float2 eye=uv-_Gaze.xy;float r=length(eye)/.405;float a=atan2(eye.y,eye.x);
  float fibers=.5+.22*sin(a*117+sin(a*17)*2+r*13)+.18*sin(a*61-r*19);float ring=.5+.5*sin(r*29+sin(a*37));
  fixed3 iris=_IrisColor.rgb*(.55+.65*fibers+.12*ring);iris=lerp(iris,iris*.14,smoothstep(.88,1,r));
  iris=lerp(fixed3(.0015,.0012,.001),iris,smoothstep(.37,.42,r));fixed3 sclera=fixed3(.40,.39,.36);sclera*=.94+.06*saturate(1-abs(uv.x));
  float mask=1-smoothstep(.99,1.04,r);fixed3 color=lerp(sclera,iris,mask);float lid=smoothstep(.395*(1-_Blink)-.015,.395*(1-_Blink)+.015,abs(uv.y));
  fixed3 skin=_LidColor.rgb*(.94+.06*saturate(abs(uv.y)*4));skin*=1-.28*(1-smoothstep(0,.018,abs(uv.y)))*step(.95,_Blink);
  o.Albedo=lerp(color,skin,lid);o.Specular=lerp(.028,.022,lid);o.Smoothness=lerp(.94,.35,lid);o.Occlusion=1-.44*saturate(uv.y*2);
 }
 ENDCG
 }Fallback "Standard"
}

