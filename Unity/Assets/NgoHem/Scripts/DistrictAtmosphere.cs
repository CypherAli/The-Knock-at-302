using UnityEngine;

// Keep corridor lights local to the player. Geometry remains visible on all floors.
public class DistrictAtmosphere : MonoBehaviour
{
    public AlleyGame player;
    public Light[] corridorLights;
    public int eventsTriggered {get;private set;}
    bool courtyard,secondFloor,fourthFloor;
    float nextUpdate;
    void Update()
    {
        if(!player)return;
        if(Time.time>nextUpdate){
            nextUpdate=Time.time+.3f;
            foreach(var l in corridorLights)if(l)l.enabled=Vector3.Distance(l.transform.position,player.transform.position)<19 && Mathf.Abs(l.transform.position.y-player.transform.position.y)<6;
        }
        if(!player.HasStarted)return;
        var p=player.transform.position;
        if(!courtyard && p.z>68){courtyard=true;eventsTriggered++;player.Notify("Khu tập thể B. Cầu dao dự phòng ở căn 402.",6);}
        if(!secondFloor && p.y>3.3f){secondFloor=true;eventsTriggered++;player.KnockAt(new Vector3(-9,4.5f,91.2f));player.Notify("Tiếng gõ vang lên từ hành lang...",4);}
        if(!fourthFloor && p.y>10){fourthFloor=true;eventsTriggered++;player.KnockAt(new Vector3(1,11.5f,91.2f));}
    }
}
