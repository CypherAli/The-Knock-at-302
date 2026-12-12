Shader "Skybox/NgoHem/WatchingClouds"
{
    Properties{_Exposure("Eye visibility",Float)=1}
    SubShader{
        Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
        Cull Off ZWrite Off
        Pass{
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct v2f{float4 p:SV_POSITION;float3 direction:TEXCOORD0;};
            float _Exposure;
            v2f vert(float4 v:POSITION){v2f o;o.p=UnityObjectToClipPos(v);o.direction=v.xyz;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            float fbm(float2 p){float n=0,w=.5;for(int i=0;i<5;i++){n+=noise(p)*w;p=p*2.03+7.13;w*=.5;}return n;}
            float3 eye(float3 d,float3 center,float width,float seed){
                float3 up=float3(0,1,0),right=normalize(cross(up,center));up=normalize(cross(center,right));
                float x=dot(d,right)/width,y=dot(d,up)/(width*.36);
                if(dot(d,center)<.9 || abs(x)>1.08 || abs(y)>1.1)return 0;
                float blink=pow(saturate(sin(_Time.y*.23+seed)),100);
                y/=max(.018,1-blink);
                float lid=1-x*x;
                float mask=smoothstep(-.045,.035,lid-abs(y));
                float iris=length(float2(x,y*.36));
                float irisMask=1-smoothstep(.285,.31,iris);
                float angle=atan2(y*.36,x);
                float fibres=.5+.5*sin(angle*91+noise(float2(angle*12,iris*36))*5);
                float veins=pow(saturate(sin(x*32+noise(float2(x*15,y*5))*3+y*4)),32)*smoothstep(.32,.8,abs(x))*.55;
                float3 sclera=lerp(float3(.065,.083,.077),float3(.038,.018,.019),veins)*(1-.35*abs(x));
                float3 irisColor=float3(.065,.12,.095)*(.48+.52*fibres);
                float pupil=1-smoothstep(.92,1.08,length(float2(x/.064,y/.62)));
                float3 col=lerp(sclera,irisColor,irisMask);col=lerp(col,float3(.001,.004,.005),pupil);
                float eyelid=smoothstep(0,.2,lid-abs(y));col*=.3+.7*eyelid;
                float occlusion=.28+.72*smoothstep(.2,.8,fbm(float2(x*4+seed,y*5)+_Time.y*.003));
                return col*mask*occlusion*_Exposure;
            }
            fixed4 frag(v2f i):SV_Target{
                float3 d=normalize(i.direction);
                float2 uv=d.xz/max(.35,d.y+.55);
                float clouds=fbm(uv*5+float2(_Time.y*.002,d.y*1.3));
                float3 color=lerp(float3(.006,.012,.018),float3(.035,.052,.058),smoothstep(.18,.83,clouds));
                color+=eye(d,normalize(float3(-.42,.81,.20)),.25,1.4);
                color+=eye(d,normalize(float3(.4,.55,.77)),.22,3.0);
                color+=eye(d,normalize(float3(.62,.53,-.53)),.24,5.6);
                color=lerp(float3(.015,.028,.032),color,saturate((d.y+.03)*7));
                return fixed4(color,1);
            }
            ENDCG
        }
    }
}
