using UnityEngine;
public class WatchingLaneAtmosphere:MonoBehaviour
{
    public AlleyGame player;
    public Light[] floorLights;
    public Vector3 firstKnock,secondKnock;
    public int EventsTriggered {get;private set;}
    bool junction,upstairs,fourth;float next;
    void Update(){
        if(!player)return;
        if(Time.time>next){next=Time.time+.25f;foreach(var l in floorLights)if(l)l.enabled=Vector3.Distance(l.transform.position,player.transform.position)<14 && Mathf.Abs(l.transform.position.y-player.transform.position.y)<5;}
        if(!player.HasStarted)return;
        var p=player.transform.position;
        if(!junction && p.z>8){junction=true;EventsTriggered++;player.Notify("Ngõ 13. Nhà B2 nằm bên trái đường. Cầu dao ở căn 402.",6);}
        if(p.x<-6 && p.z>25 && p.z<47){
            if(!upstairs && p.y>3.3f){upstairs=true;EventsTriggered++;player.KnockAt(firstKnock);player.Notify("Có ai đó đang gõ ở phía bên kia tường...",4);}
            if(!fourth && p.y>10){fourth=true;EventsTriggered++;player.KnockAt(secondKnock);}
        }
    }
}
