using UnityEngine;

// Encounters use the clear centre of the third-floor landing. They never take
// camera control, lock a door or require the player to wait for an animation.
public class NPCDirector12:MonoBehaviour {
    public NightGuardGame story;
    public GameObject girl,spider,burned,watchers;
    bool seen,leaving,gone,returned,scuttled;
    float retreat,elapsed;
    NPCActor12 child,crawler,shadow;
    void Start(){
        if(!story||!girl||!spider||!burned||!watchers){enabled=false;return;}
        shadow=burned.GetComponent<NPCActor12>();crawler=spider.GetComponent<NPCActor12>();child=girl.GetComponent<NPCActor12>();
        spider.transform.localScale*=.56f;
        foreach(var obj in new[]{spider,burned,girl}){
            foreach(var c in obj.GetComponentsInChildren<Collider>(true)) c.enabled=false;
            foreach(var tr in obj.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=10;
        }
    }
    void Update(){
        if(!story||!story.Recorded||story.player.IsPaused)return;
        Vector3 p=story.player.transform.position;
        bool landing=Mathf.Abs(p.y-6.87f)<1.45f&&Mathf.Abs(p.x+16)<1.2f&&p.z>27&&p.z<43.8f;
        if(!seen){
            seen=true;girl.SetActive(true);
            girl.transform.position=new Vector3(-16,6.88f,35.5f);
        }
        if(story.Collected&&!returned){
            returned=true;girl.SetActive(false);watchers.SetActive(true);
        }
        if(story.Complete){spider.SetActive(false);burned.SetActive(false);return;}
        if(!returned){
            if(!landing||gone)return;
            float d=Vector3.Distance(p,girl.transform.position);
            if(d<3.7f||child&&child.Dazzled&&d<5)leaving=true;
            if(leaving){
                retreat=Mathf.MoveTowards(retreat,1,Time.deltaTime*(child&&child.Dazzled?.65f:.44f));
                var q=Mathf.SmoothStep(0,1,retreat);
                girl.transform.position=new Vector3(-16+.4f*q,6.88f+.065f*q+.018f*Mathf.Sin(Time.time*4),35.5f+3.62f*q);
                girl.transform.rotation=Quaternion.Euler(0,180-85*q*q,0);
                if(retreat>=1||d<.91f){
                    gone=true;girl.SetActive(false);story.player.KnockAt(story.door302.position);
                }
            }
            return;
        }
        if(scuttled)return;
        if(!landing){spider.SetActive(false);burned.SetActive(false);return;}
        // Wait until the guard looks back toward the stairwell.
        if(elapsed==0&&story.player.view.forward.z>-.55f&&p.z>36.5f)return;
        elapsed+=Time.deltaTime;
        float t=Mathf.Clamp01(elapsed/3.75f);
        burned.SetActive(t<.73f);if(shadow)shadow.Scuttle=elapsed;
        burned.transform.SetPositionAndRotation(new Vector3(-16.21f,6.88f,32.1f-3.92f*t),Quaternion.Euler(0,Mathf.SmoothStep(0,165,t*1.6f),0));
        spider.SetActive(t>.08f&&t<1);
        if(crawler)crawler.Scuttle=1;
        float z=t<.53f?Mathf.SmoothStep(32.6f,37.32f,t/.53f):Mathf.SmoothStep(37.32f,28.26f,(t-.53f)/.47f);
        z=Mathf.Min(z,p.z-1.05f);
        spider.transform.SetPositionAndRotation(new Vector3(-16+.19f*Mathf.Sin(t*10),6.89f+.019f*Mathf.Sin(t*82),z),
            Quaternion.Euler(0,180*Mathf.SmoothStep(0,1,(t-.45f)/.13f)+7*Mathf.Sin(11*t),0));
        if(t>=1||p.z<29.6f){scuttled=true;spider.SetActive(false);burned.SetActive(false);}
    }
}
