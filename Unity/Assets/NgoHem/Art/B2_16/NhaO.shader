Shader "NgoHem/B2/Noi that" {
 Properties {
   _Color ("Mau", Color)=(1,1,1,1)
   _Kind ("Lop vat lieu",Float)=0
   _Dust ("Son tuong",2D)="white"{}
   _Wood ("Go",2D)="white"{}
   [Normal] _Grain ("Do nham",2D)="bump"{}
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  CGPROGRAM
  #pragma surface surf Standard vertex:vert fullforwardshadows exclude_path:deferred
  #pragma target 3.0
  sampler2D _Dust,_Wood,_Grain;
  float _Kind;
  fixed4 _Color;
  struct Input { float3 worldPos; float3 basis; float4 tint:COLOR; };
  void vert(inout appdata_full v,out Input o) {
    UNITY_INITIALIZE_OUTPUT(Input,o);
    float3 n=UnityObjectToWorldNormal(v.normal);
    o.basis=n;
    float3 x=abs(n.y)>.85?float3(1,0,0):normalize(cross(float3(0,1,0),n));
    v.tangent.xyz=normalize(mul((float3x3)unity_WorldToObject,x));
    v.tangent.w=unity_WorldTransformParams.w;
  }
  float rnd(float2 p){
    float3 r=frac(p.xyx*float3(.1031,.103,.0973));
    r+=dot(r,r.yzx+33.33);
    return frac((r.x+r.y)*r.z);
  }
  float bloom(float2 d,float petals) {
    float r=length(d);
    return 1-smoothstep(.131,.146,r+.025*cos(petals*atan2(d.x+.0001,d.y)));
  }
  void surf(Input IN, inout SurfaceOutputStandard o) {
    float3 p=IN.worldPos,n=normalize(IN.basis);
    float y=p.y-.14,f=floor((y+.10)/3.35),h=y-3.35*f;
    float x=abs(p.x+16),z=p.z+(p.z<35.46?8.3:0);
    float2 uv=abs(n.y)>.72?p.xz:float2(abs(n.x)>.67?p.z:p.x,p.y);
    float2 st=uv*.41+float2(f*.37,f*.13);
    float a=tex2D(_Dust,st).g,b=tex2D(_Dust,st*3.7).r;
    float3 bump=UnpackNormal(tex2D(_Grain,st*1.37));bump.xy*=.32;
    float k=_Kind==0?round(IN.tint.a*10):_Kind;
    float3 col=_Kind==0?IN.tint.rgb:_Color.rgb;
    float gloss=.23,ao=1;
    if(k==1){
        // Grain follows the board, including the vertical wardrobe doors.
        float v=dot(tex2D(_Wood,uv.yx*float2(.83,1.76)).rgb,float3(.31,.61,.08));
        col*=clamp(.51+v*2.7,.53,1.46);
        gloss=.32;
    }else if(k==2||k==3||k==4){
        float2 q=uv;
        if(k==3){
            q=float2(p.x,p.z+.23*(p.y-6.84));
            float2 cell=q*4.3;
            cell.x+=.5*floor(cell.y);
            float2 d=frac(cell)-.5;
            float2 leaf=d+float2(.13,.15);
            float rose=bloom(d,7);
            float l=length(float2(leaf.x+leaf.y,(leaf.x-leaf.y)*2.8));
            float petal=bloom((d-float2(.22,.2))*1.8,5);
            float3 print=lerp(col,float3(.28,.37,.19),1-smoothstep(.16,.19,l));
            print=lerp(print,float3(.94,.54,.38),rose*.79+petal*.64);
            print=lerp(print,float3(.97,.81,.48),1-smoothstep(.036,.045,length(d)));
            float stitch=abs(frac((q.x+q.y)*3.6)-.5);
            float seam=min(stitch,abs(frac((q.x-q.y)*3.6)-.5));
            col=lerp(print,col*1.38,saturate(length(fwidth(q))*7))*(.79+.21*smoothstep(0,.05,seam));
        }
        if(k==4)col*=.73+.27*smoothstep(.023,.04,abs(frac(q.x*12)-.5));
        col*=.87+.42*b;
        gloss=.09;bump.xy*=1.6;
    }else if(k==5){
        gloss=.49;
    }else if(k==6){
        // Aged paint with a washable dado. Cool tiles continue behind the sink.
        float edge=1.01+(b-.25)*.017;
        float top=smoothstep(edge-.004,edge+.004,h);
        float band=1-smoothstep(.008,.012,abs(h-edge-.035));
        col*=lerp(float3(.52,.67,.64),float3(1,1,1),top)*(1-.44*band);
        col*=clamp(.64+1.13*a+.23*b,.58,1.32);
        float damp=1-smoothstep(.06,.64,h+(a-.22)*1.45);
        col*=1-.32*damp-.19*smoothstep(2.61,3.18,h);
        ao*=.58+.42*smoothstep(0,.32,h);
        if(x>7.07&&z>41.39&&h<2.18) {k=8;col=float3(.48,.59,.53)*(.84+a*.6);}
        else if(x<1.24&&z>41.18&&h<1.74){k=8;col=float3(.54,.49,.37);}
        gloss=.14;bump.xy*=1.65;
    }else if(k==9) {
        if(x>7.05&&z>41.35)col=float3(.22,.32,.295);
    }
    if(k==8||k==9){
        float2 tile=(k==8?uv:float2(x,z))*(k==8?6.0:3.32);
        float2 e=abs(frac(tile)-.5);
        float grout=smoothstep(.475,.50,max(e.x,e.y));
        float rand=rnd(floor(tile));
        col*=.78+.31*a+.22*rand;
        col*=1-.66*grout;
        if(k==8&&h>1.65&&h<1.814)col*=float3(.27,.56,.56)*(.67+.33*step(.32,e.x+e.y));
        if(k==9){
            float2 c=abs(frac(tile*2)-.5);
            float diamond=1-smoothstep(.135,.161,abs(c.x+c.y-.45));
            col*=1-.105*diamond;
            float wall=min(min(abs(x-1.1),abs(x-5.8)),min(abs(z-35.5),abs(z-43.62)));
            ao*=.65+.35*smoothstep(0,.27,wall);
        }
        gloss=.37-.21*grout;
        bump.xy*=.54;
    }
    float3 bounce=float3(.072,.067,.057)+float3(.044,.042,.038)*smoothstep(0,1.7,h);
    float3 d=float3(x-9.0,h-1.02,z-38.64);
    bounce+=float3(.43,.236,.082)*exp(-dot(d,d)*1.25);
    d=float3(x-1.62,h-1.64,z-42.03);
    bounce+=float3(.27,.256,.197)*exp(-dot(d,d)*1.02);
    o.Albedo=col*ao;o.Smoothness=gloss;o.Occlusion=ao;
    o.Emission=col*ao*(k==7?float3(1.25,1.03,.85):bounce);
    o.Normal=normalize(bump);o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
