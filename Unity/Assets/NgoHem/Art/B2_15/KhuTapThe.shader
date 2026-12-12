Shader "NgoHem/B2/Be mat cu" {
 Properties {
   _Color ("Son",Color)=(1,1,1,1)
   _MainTex ("Be mat",2D)="white"{}
   [Normal] _BumpMap ("Do san",2D)="bump"{}
   _Wear ("Vua cu",2D)="white"{}
   [Normal] _WearNormal ("Lop vo",2D)="bump"{}
   _Dust ("Xi mang",2D)="white"{}
   _Kind ("0 Wall 1 Tile 2 Slab 3 Steel 4 Door 5 Stone 6 Joinery",Float)=0
   _Seed ("Bien the",Float)=0
   _Glossiness ("Do bong",Range(0,1))=0.21
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  LOD 260
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows vertex:vert exclude_path:deferred keepalpha
  #pragma target 3.0
  #include "UnityStandardUtils.cginc"
  sampler2D _MainTex,_BumpMap,_Wear,_WearNormal,_Dust;
  fixed4 _Color;
  float _Kind,_Seed,_Glossiness;
  struct Input {
    float3 worldPos;
    float3 basis;
    float3 rel;
    float4 tint : COLOR;
  };
  void vert(inout appdata_full v, out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    float3 n = UnityObjectToWorldNormal(v.normal);
    o.basis=n;
    o.rel=v.vertex.xyz*float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
    float3 ax=abs(n.y)>.76 ? float3(1,0,0) : normalize(cross(float3(0,1,0),n)+.00001);
    v.tangent.xyz=normalize(mul((float3x3)unity_WorldToObject,ax));
    v.tangent.w=unity_WorldTransformParams.w;
  }
  float hash21(float2 p){
    float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
  }
  float grey(float3 c){return dot(c,float3(.255,.655,.09));}
  void surf(Input IN,inout SurfaceOutputStandard o){
    float3 p=IN.worldPos, n=normalize(IN.basis);
    float f=floor((p.y+.02)/3.35);
    float h=p.y-.14-f*3.35;
    float dx=abs(p.x+16);
    float edge=max(0,.907-dx);
    float door=min(abs(p.z-31.30),abs(p.z-39.55));
    float corridor=(1-smoothstep(1.02,1.31,dx))*smoothstep(25.8,27.25,p.z)*(1-smoothstep(43.95,44.3,p.z));
    float side=step(0,p.x+16);
    float2 offset=float2(.213*f+.37*side,.618*f+.263*side)+_Seed;
    float2 uv=abs(n.y)>.76 ? float2(p.x,-p.z*sign(n.y)) : float2(abs(n.x)>.63?-p.z*sign(n.x):p.x*sign(n.z),p.y);
    float2 a=uv*.446+offset;
    float2 w=uv*float2(.318,.344)+offset*.687+float2(.054,.13);
    float2 d=uv*.249+offset*.43;
    if(_Kind==4){
      a=IN.rel.xy*float2(1.18,.46)+_Seed;
      w=IN.rel.xy*float2(.847,.69)+_Seed;
      d=IN.rel.xy*float2(2.8,.57)+_Seed;
    }
    float3 base=tex2D(_MainTex,a).rgb;
    float3 wear=tex2D(_Wear,w).rgb;
    float dust=grey(tex2D(_Dust,d).rgb);
    float grain=grey(tex2D(_Dust,uv*.837+offset.yx).rgb);
    float pat=grey(wear);
    float3 bump=UnpackNormal(tex2D(_BumpMap,a));
    float3 bn=UnpackNormal(tex2D(_WearNormal,w));
    float3 col=_Color.rgb;
    float ao=1,gloss=_Glossiness,metal=0;
    float3 indirect=0;
    float damp=1-smoothstep(.025,.93,h+(dust-.22)*2.8+(grain-.235)*.94);
    float crown=smoothstep(2.46,3.23,h-(dust-.22)*1.95);
    if(_Kind==0 || _Kind==2) {
      float panel=hash21(float2(f+side*9,floor((p.z-27.19)/8.25)));
      float stress=.018+damp*.60+crown*.35+(1-smoothstep(.07,.195,dust))*.20;
      if(_Kind==2) stress=.115+.25*saturate((.23-dust)*7);
      float defect=(1-smoothstep(.06,.18,pat+(grain-.24)*.53))*saturate(stress*1.5);
      float flake=smoothstep(.46,.64,defect);
      float3 plaster=col*(.46+1.38*grey(base)+.44*dust);
      plaster*=1+(.11*(panel-.5))*corridor;
      float stains=lerp(1,clamp(.4+pat*2.54+dust*.35,.42,1.13),saturate(.125+stress));
      col=lerp(plaster*stains,wear*1.15+float3(.08,.071,.06),flake);
      col*=1-.23*damp-.11*crown;
      col*=1-.13*smoothstep(.16,.35,defect)*(1-flake);
      bump=normalize(lerp(bump,bn,saturate(.026+stress*.55+flake)));
      bump.xy*=.71;
      gloss=.115+.05*damp;
      ao=lerp(1,(.56+.44*smoothstep(.00,.28,h))*(.7+.3*smoothstep(.0,.22,3.13-h)),corridor);
      if(_Kind==2)ao=lerp(1,.52+.48*smoothstep(.0,.32,edge),corridor);
      else {
        float jamb=max(0,max(door-.65,h-2.34));
        ao*=1-.51*exp(-jamb*23)*corridor;
        float beam=min(min(abs(p.z-27.35),abs(p.z-35.44)),abs(p.z-43.54));
        ao*=1-.23*(1-smoothstep(.08,.24,beam))*corridor;
      }
    }
    if(_Kind==1) {
      float2 g=(p.xz+float2(16, .05))/.30;
      float2 q=frac(g)-.5;
      float2 r=.5-abs(q);
      float jitter=hash21(floor(g)+f);
      float seam=min(r.x,r.y);
      float aa=min(.13,.37*max(fwidth(g.x),fwidth(g.y)));
      float grout=1-smoothstep(.007-aa,.011+aa,seam);
      float stripe=(1-smoothstep(.59,.61,abs(p.x+16)))*corridor;
      float3 stone=lerp(float3(.217,.185,.154),float3(.388,.354,.289),stripe);
      if(p.z<27.23 || p.z>43.68)stone=float3(.304,.28,.235);
      if(abs(p.z-35.45)<.15 || abs(p.z-27.35)<.15)stone*=.65;
      col=stone*(.83+.305*jitter)*clamp(.055+grey(base)*2.12+grain*1.82,.39,1.405);
      col*=1-.23*saturate((.214-dust)*11)*saturate((.263-grain)*9);
      col*=lerp(1,float3(.46,.36,.266),saturate((.20-pat)*3.6)*.53);
      col=lerp(col,float3(.062,.052,.042)*(grain*2+.5),grout*.89);
      float2 bevel=smoothstep(.008,.017,r)*(1-smoothstep(.018,.04,r));
      bump.xy=bump.xy*.37+float2(1,-1)*sign(q)*bevel*.105*(1-saturate(aa*13));
      gloss=clamp(.53+(jitter-.5)*.083+(dust-.24)*.46-grout*.33,.12,.64);
      ao=lerp(1,.34+.66*smoothstep(.0,.36,edge),corridor);
    }
    if(_Kind==3 || _Kind==4 || _Kind==6) {
      float spot=1-smoothstep(.046,.075,pat+.18*(grain-.22));
      if(_Kind==6) col*=IN.tint.rgb;
      float distress=_Kind==4 ? saturate(.075+damp*.85+smoothstep(.415,.544,abs(IN.rel.x))*.42):.27;
      float chip=smoothstep(.32,.66,spot*distress+max(0,.21-dust)*1.91);
      col*=clamp(.19+grey(base)*1.56+dust*.78+pat*.73,.38,1.39);
      if(_Kind==4){
          float fine=grey(tex2D(_Dust,IN.rel.xy*float2(7.3,1.24)+_Seed).rgb);
          col*=clamp(.62+fine*1.71,.57,1.22);
          col*=.87+.13*smoothstep(.02,.92,h);
      }
      col=lerp(col,float3(.148,.078,.039)*(grain*3+.42),chip*.86);
      bump.xy*=.37+chip*.49;
      gloss=gloss+(pat-.20)*.21-chip*.17;
      metal=_Kind==3?.24:.025;
      ao=.61+.39*smoothstep(.0,.18,h);
      if(_Kind==4)ao*=.74+.26*smoothstep(.0,.066,.54-abs(IN.rel.x));
    }
    if(_Kind==7) {
      col*=.76+grain;
      bump.xy*=.071;
      gloss=.846 + saturate(pat)*.13;
    }
    if(_Kind==5) {
      col*=clamp(.19+grey(base)*3.3+dust*1.7,.45,1.31);
      bump.xy*=.72;
      if(abs(p.y)<.045) {
        // Broken finish of the rain-soaked lane. Thin water fills the low spots.
        float wet=smoothstep(.106,.245,pat*.61+dust*.87-grain*.38);
        float fine=grey(tex2D(_MainTex,uv*1.39).rgb);
        col*=clamp(.36+fine*4.3,.49,1.37)*lerp(1.16,.62,wet);
        gloss=.26+wet*.42+(fine-.13)*.4;
        bump.xy*=1.28-.91*wet;
      }
    }
    // Low frequency reflected light stays visible when a distant lamp is culled.
    float warm=exp(-.131*(p.z-32.96)*(p.z-32.96));
    float cool=exp(-.153*(p.z-41.03)*(p.z-41.03));
    float stair=exp(-.23*(p.z-24.85)*(p.z-24.85));
    float3 bounce=float3(.026,.032,.037)+warm*float3(.14,.109,.078)+cool*float3(.092,.126,.153)+stair*float3(.12,.127,.114);
    indirect=lerp(float3(.015,.014,.012),bounce,max(corridor,stair*smoothstep(-26,-22,p.x)*(1-smoothstep(-8,-5,p.x))));
    if(_Kind==1)indirect*=.73;
    o.Albedo=col*ao;
    o.Emission=col*ao*indirect;
    o.Occlusion=ao;
    o.Smoothness=saturate(gloss);
    o.Metallic=metal;
    o.Normal=normalize(bump);
    o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}

