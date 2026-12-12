using UnityEngine;
using System.Collections.Generic;

public class NPCActor12 : MonoBehaviour {
    public string role;
    public bool headBang;
    public int TriangleBudget;
    public bool AliveRig=>rest.Count>0;
    public float Scuttle {get; set;}
    public float Attention {get; private set;}
    public bool Dazzled=>glare>.35f;
    readonly Dictionary<Transform,Quaternion> rest=new Dictionary<Transform,Quaternion>();
    readonly Dictionary<string,Transform> joints=new Dictionary<string,Transform>();
    AlleyGame guest;
    float talkUntil,look,tilt,glare,phase;

    void Awake(){
        if(rest.Count!=0)return;
        guest=FindAnyObjectByType<AlleyGame>();
        phase=transform.position.x*.97f+transform.position.z*.71f;
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            string n=t.name.Substring(t.name.LastIndexOf(':')+1);
            if(n=="Spine"||n=="Spine2"||n=="Head"||n=="Neck"||n.EndsWith("Arm")||n.EndsWith("Leg")||n.StartsWith("Spider12_Leg")){
                joints[n]=t; rest[t]=t.localRotation;
            }
        }
    }
    public void Speak(){talkUntil=Time.time+3.8f;}
    void LateUpdate(){
        if(!guest||guest.IsPaused||guest.guard&&guest.guard.InTerminal)return;
        if((guest.transform.position-transform.position).sqrMagnitude<45*45)Pose(Time.time);
    }
    // Use the character's anatomical axes even for FBX hierarchies with rolled bones.
    void Turn(string n,float pitch,float yaw=0,float roll=0){
        if(!joints.TryGetValue(n,out var t))return;
        var basis=transform.rotation;
        t.rotation=basis*Quaternion.Euler(pitch,yaw,roll)*Quaternion.Inverse(basis)*t.rotation;
    }
    public void Pose(float time){
        if(!AliveRig)Awake();
        foreach(var bind in rest)bind.Key.localRotation=bind.Value;
        float t=time+phase;
        if(role=="Spider"){
            float speed=Scuttle>.1f?16:3.2f;
            for(int i=0;i<8;i++){
                string n="Spider12_Leg"+i;
                float cycle=t*speed+((i%4+i/4)%2)*Mathf.PI+(i%4)*.28f;
                float s=i<4?1:-1,weight=.35f+.65f*Scuttle;
                float bend=Mathf.Max(0,Mathf.Sin(cycle))*weight;
                Turn(n+"_Upper",0,s*Mathf.Cos(cycle)*13*weight,s*(bend*12+Mathf.Sin(t*2+i)));
                Turn(n+"_Lower",0,0,-s*bend*17);
                Turn(n+"_Tip",0,0,s*bend*8);
            }
            return;
        }
        float breath=Mathf.Sin(t*2.14f),sway=Mathf.Sin(t*1.08f);
        if(headBang||role=="FemaleGhost"){
            float impact=Mathf.Pow(.5f+.5f*Mathf.Cos(time*Mathf.PI*2/.78f),3);
            Turn("Spine",6+impact*7);
            Turn("Spine2",3+impact*9,2*sway);
            Turn("Head",impact*17-6,3*breath,3*sway);
            Turn("RightArm",-39+impact*10,0,7);Turn("RightForeArm",-49-impact*10);
            Turn("LeftArm",-30+impact*8,0,-8);Turn("LeftForeArm",-60);
            return;
        }
        float yaw=0,pitch=0,react=0,lit=0;
        if(guest&&joints.TryGetValue("Head",out var head)){
            var toward=guest.view.position-head.position;
            var local=transform.InverseTransformDirection(toward);
            float angle=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
            bool watcher=role=="Watcher";
            if(Mathf.Abs(angle)<115&&toward.magnitude<(watcher?40:7)&&
               (watcher||!Physics.Linecast(head.position+toward.normalized*.26f,guest.view.position,AlleyGame.InteractionMask,QueryTriggerInteraction.Ignore))){
                react=1;
                yaw=Mathf.Clamp(angle,-58,58);
                pitch=Mathf.Clamp(-Mathf.Atan2(local.y,new Vector2(local.x,local.z).magnitude)*Mathf.Rad2Deg,-21,18);
                if(guest.flashlight.enabled&&Vector3.Dot(guest.view.forward,-toward.normalized)>.94f)lit=1;
            }
        }
        float a=1-Mathf.Exp(-Time.deltaTime*4);
        Attention=Mathf.Lerp(Attention,react,a);look=Mathf.Lerp(look,yaw,a);
        tilt=Mathf.Lerp(tilt,pitch,a);glare=Mathf.Lerp(glare,lit,a);
        float talk=Mathf.Clamp01(Mathf.Min(talkUntil-time,3.8f-talkUntil+time)*3);
        bool girl=role=="GirlGhost",old=role=="OldWoman",burn=role=="BurnedShadow";
        Turn("Spine",(old?4:burn?8:1)+breath*1.6f,look*.16f,sway*1.4f);
        Turn("Spine2",breath*1.45f+talk*3,look*.2f+3*sway);
        Turn("Neck",tilt*.29f,look*.22f);
        Turn("Head",tilt*.71f+3*breath+(girl?8:0)+glare*6+talk*Mathf.Sin(t*8)*5,
             look*.42f+5*sway+(old?glare*10:0),girl?-13*Attention-6*sway:3*sway);
        if(burn&&Scuttle>0){
            float step=Mathf.Sin(Scuttle*9.4f);
            Turn("LeftUpLeg",step*22);Turn("RightUpLeg",-step*22);
            Turn("LeftLeg",Mathf.Max(0,-Mathf.Cos(Scuttle*9.4f))*24);
            Turn("RightLeg",Mathf.Max(0,Mathf.Cos(Scuttle*9.4f))*24);
            Turn("LeftArm",-17*step);Turn("RightArm",17*step);
        }
        Turn("LeftArm",3*sway-6*glare,0,-4-5*talk);
        Turn("LeftForeArm",-5-12*talk-4*breath);
        Turn("RightArm",-3*sway-talk*26-glare*(girl?35:7),0,3+talk*10);
        Turn("RightForeArm",-7-talk*(35+10*breath)-glare*(girl?85:15));
    }
}
