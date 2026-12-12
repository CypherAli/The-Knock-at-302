#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Optional integration check. The regular launcher never enters this branch.
public sealed class B2WalkCheck : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CheckCommand(){
        if(Application.isBatchMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkB2")>=0)
            new GameObject("B2 walk test").AddComponent<B2WalkCheck>();
    }
    public static bool Running,Shift,Flash;
    public static Vector2 Axis;
    AlleyGame game;Camera eye;string dir;
    void Travel(Vector3 feet,Vector3 target){
        var controller=game.GetComponent<CharacterController>();
        controller.enabled=false;game.transform.position=feet;controller.enabled=true;
        game.ResetMovementView();game.LookAtMirror(target);Physics.SyncTransforms();
    }
    void Frame(string name){
        var prior=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        eye.targetTexture=rt;eye.Render();RenderTexture.active=rt;
        var pixels=new Texture2D(1600,900,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,1600,900),0,0);pixels.Apply();
        File.WriteAllBytes(Path.Combine(dir,name+".png"),pixels.EncodeToPNG());
        eye.targetTexture=null;RenderTexture.active=prior;RenderTexture.ReleaseTemporary(rt);Destroy(pixels);
        Debug.Log("B2 CHECK "+name+" at "+eye.transform.position+" flash "+game.flashlight.enabled);
    }
    void Note(string s){Debug.Log("ROOM_QA "+s);}
    IEnumerator Wait(int n){for(int i=0;i<n;i++)yield return null;}
    IEnumerator Go(Vector2 axis,int ticks,bool shift,string name){
        var m=FindAnyObjectByType<GuardMotion10>();var start=game.transform.position;
        var anim=m.GetComponent<Animator>();var leg=anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        int steps=m.StepCount;float vmax=0,swing=0;
        var initial=leg.localRotation;
        Axis=axis;Shift=shift;
        for(int i=0;i<ticks;i++){
            yield return null;vmax=Mathf.Max(vmax,m.Speed);swing=Mathf.Max(swing,Quaternion.Angle(initial,leg.localRotation));
        }
        Note(name+" from="+start+" to="+game.transform.position+" steps="+(m.StepCount-steps)+" peak="+vmax+" legSwing="+swing+" aimDot="+m.AimDot+" sprint="+game.Sprinting);
        Axis=Vector2.zero;Shift=false;yield return Wait(16);
    }
    IEnumerator Start(){
        Application.logMessageReceived+=(message,trace,type)=>{if(type==LogType.Exception)Application.Quit(2);};
        Running=true;dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/B2_16"));
        Directory.CreateDirectory(dir);
        Time.captureDeltaTime=.04f;
        yield return Wait(10);
        game=FindAnyObjectByType<AlleyGame>();eye=game.view.GetComponent<Camera>();
        game.BeginGame();
        var shortcuts=game.GetComponent<PlaytestShortcuts05>();
        var motion=FindAnyObjectByType<GuardMotion10>();var director=FindAnyObjectByType<NPCDirector12>();var story=game.guard;
        Note("human="+motion.HumanReady+" step="+game.useAnimationSteps+" jump="+game.allowJump+" guard="+story+" spiders="+director.spider.activeSelf+" burned="+director.burned.activeSelf);
        var houses=FindObjectsByType<MeshRenderer>().Where(m=>m.name.StartsWith("Nha ")&&m.name.Length==7).ToArray();
        var trays=FindObjectsByType<MeshRenderer>().Where(m=>m.name.StartsWith("B2 tea ")).ToArray();
        Note("apartments="+houses.Length+" tea="+trays.Length+" tray errors="+trays.Count(m=>Mathf.Abs(m.bounds.min.y-m.transform.parent.GetComponent<MeshRenderer>().bounds.max.y)>.012f));
        var doors=FindObjectsByType<ApartmentDoor>();
        var init=doors.ToDictionary(d=>d,d=>d.transform.rotation);
        var closed=doors.ToDictionary(d=>d,d=>d.transform.position);
        foreach(var d in doors)d.Toggle();
        yield return Wait(48);
        foreach(string kind in new[]{"Bedroom","Bathroom","Entry"}){
            var group=doors.Where(d=>kind=="Entry"?d.roomNumber.Length==3:d.roomNumber.StartsWith(kind)).ToArray();
            var fail=group.Where(d=>d.sliding?Vector3.Distance(d.transform.position,closed[d]+d.slideTravel)>.015f:Mathf.Abs(Quaternion.Angle(init[d],d.transform.rotation)-Mathf.Abs(d.openAngle))>1).ToArray();
            Note(kind+" opened "+(group.Length-fail.Length)+"/"+group.Length+" fail="+string.Join(",",fail.Select(d=>d.roomNumber+" "+d.IsBlocked+" "+Quaternion.Angle(init[d],d.transform.rotation))));
        }
        foreach(var d in doors)d.Toggle();yield return Wait(48);
        Note("closed "+doors.Count(d=>Vector3.Distance(closed[d],d.transform.position)<.02f&&Quaternion.Angle(init[d],d.transform.rotation)<1)+"/"+doors.Length);
        shortcuts.Travel(shortcuts.apartment);game.LookAtMirror(new Vector3(-11.3f,1.25f,30.42f));yield return Wait(16);
        Frame("01_101");
        Travel(new Vector3(-16.32f,6.94f,39.54f),new Vector3(-14.92f,8.04f,39.54f));yield return Wait(13);
        Note("Use 302 "+game.TryInteract());yield return Wait(32);
        yield return Go(Vector2.up,60,false,"Walk through 302");Frame("02_302");
        game.LookAtMirror(new Vector3(-13.3f,7.88f,42.31f));yield return Wait(8);Frame("03_kitchen");
        foreach(var d in doors.Where(d=>d.roomNumber.EndsWith(" 302"))){
          var pos=d.GetComponentInChildren<BoxCollider>().bounds.center;
          Note(d.roomNumber+" @ "+pos+" slide="+d.sliding);
          Travel(d.sliding?new Vector3(-7.75f,6.937f,40.87f):new Vector3(pos.x,6.935f,pos.z-1.4f),d.sliding?pos+Vector3.up*.6f:pos);yield return Wait(14);
          bool ok=game.TryInteract();yield return Wait(38);
          Note("Interact "+d.roomNumber+" "+ok+" isOpen="+d.IsOpen+" blocked="+d.IsBlocked);
          Frame(d.sliding?"05_bathroom":"04_bedroom");
          if(d.IsOpen)yield return Go(Vector2.up,d.sliding?25:43,false,d.roomNumber);
          if(d.sliding){game.LookAtMirror(new Vector3(-6.18f,8f,43.23f));yield return Wait(10);Frame("14_bath");}
        }
        Travel(new Vector3(-10.05f,6.93f,38.74f),new Vector3(-7.55f,7.81f,37.8f));yield return Wait(14);Frame("06_bedroom");
        Travel(new Vector3(-12.15f,6.93f,39.22f),new Vector3(-13.44f,7.91f,36.61f));yield return Wait(15);Frame("15_tea");
        Travel(new Vector3(-12.62f,6.93f,37.93f),new Vector3(-10.22f,8.1f,38.35f));yield return Wait(15);Frame("16_wall");
        foreach(int id in new[]{101,204,403,804}){
            int unit=id%100;bool left=unit>2,near=unit%2==1;
            Vector3 Local(float x,float y,float z)=>new Vector3(left?-32-x:x,(id/100-1)*3.35f+.14f+y,z-(near?8.3f:0));
            Travel(Local(-10.05f,.09f,38.74f),Local(-7.46f,1.01f,37.79f));yield return Wait(14);
            Frame("20_bed"+id);
        }
        Travel(new Vector3(-12.4f,6.93f,39.66f),new Vector3(-14.05f,8.13f,42.24f));yield return Wait(18);Frame("21_bep");
        Travel(new Vector3(-9.58f,6.93f,39.44f),new Vector3(-7.55f,7.71f,37.68f));yield return Wait(20);Frame("22_ngu");
        Flash=true;yield return Wait(15);Frame("23_den");Flash=true;yield return Wait(10);
        Travel(new Vector3(-12.78f,6.93f,39.4f),new Vector3(-13.4f,7.91f,42.65f));yield return Wait(20);Frame("24_bep");
        var interactor=game.GetComponent<PhysicsInteractor05>();
        var items=FindObjectsByType<PhysicsProp05>().Where(x=>x.name.Contains("302")&&x.canCarry).ToArray();
        Note("props "+string.Join(" / ",items.Select(x=>x.name+" "+x.transform.position)));
        foreach(var item in items){
          var pt=item.GetComponent<Rigidbody>().worldCenterOfMass;
          Travel(new Vector3(pt.x-.91f,6.94f,pt.z),pt);yield return Wait(9);game.LookAtMirror(pt);
          bool ok=game.TryInteract();yield return Wait(12);
          if(interactor.Held){Note("Pickup "+interactor.Held.name+" displacement="+Vector3.Distance(pt,interactor.Held.worldCenterOfMass));game.TryInteract();Note("drop="+(!interactor.Held));break;}
          Note("pickup missed "+item.name+" action="+ok);
        }
        Note("mirror "+shortcuts.mirrorSurface.name+" "+shortcuts.mirrorSurface.bounds.center+" marker "+shortcuts.mirror.position);
        foreach(var r in motion.GetComponentsInChildren<SkinnedMeshRenderer>())Note("skin "+r.name+" "+string.Join(",",r.sharedMaterials.Select(m=>m?m.name+"/"+m.shader.name:"NULL")));
        shortcuts.VisitMirror();yield return Wait(28);Frame("07_mirror");
        var refl=FindAnyObjectByType<ReflectionManager05>();Note("mirror rendered planes="+refl.TotalPlaneRenders);
        Flash=true;yield return Wait(13);Note("flash off="+!game.flashlight.enabled+" aim="+motion.AimWeight);Frame("08_mirror_notorch");
        yield return Go(Vector2.right,11,false,"Strafe");
        Flash=true;yield return Wait(10);Note("flash on="+game.flashlight.enabled+" aim="+motion.AimWeight);
        Travel(new Vector3(-16,3.61f,28.9f),new Vector3(-16,5f,42));yield return Wait(11);
        yield return Go(Vector2.up,49,true,"Run");
        var old=FindAnyObjectByType<WarningNPC12>();
        if(old){
          var pt=old.transform.position;Travel(pt+new Vector3(.76f,.08f,-.94f),pt+Vector3.up*1.17f);yield return Wait(12);
          Note("old woman interact "+game.TryInteract());Frame("09_woman");
        }
        foreach(var d in doors.Where(d=>d.IsOpen))d.Toggle();
        shortcuts.Travel(shortcuts.desk);yield return Wait(35);
        Note("desk entered="+game.TryInteract()+" terminal="+story.InTerminal);
        story.Select(2);Note("ignore wrong feed="+!story.Record());
        story.Select(3);yield return Wait(42);
        Note("cctv K04 frames="+story.CaptureCounts[3]+" total="+story.RenderedFrames+" seated="+motion.GetComponent<Animator>().GetBool("Seated"));
        var feed=(RenderTexture)story.ActiveFeed;var orig=RenderTexture.active;RenderTexture.active=feed;
        var tex=new Texture2D(feed.width,feed.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,feed.width,feed.height),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(dir,"K04.png"),tex.EncodeToPNG());Destroy(tex);RenderTexture.active=orig;
        Note("record="+story.Record()+" frames="+story.FramesOnTape);story.LeaveTerminal();yield return Wait(4);
        Note("after clip girl="+director.girl.activeInHierarchy+" watchers="+director.watchers.activeInHierarchy);
        Travel(new Vector3(-16f,6.93f,32.64f),director.girl.transform.position+Vector3.up*1.11f);yield return Wait(7);Frame("10_girl");yield return Wait(18);Note("Retreat "+director.girl.transform.position);
        yield return Wait(35);
        Vector3 ev=story.evidence.position;Travel(new Vector3(-16.31f,6.94f,ev.z),ev);yield return Wait(12);game.LookAtMirror(ev);yield return Wait(3);
        Frame("17_clue");Note("aim exact="+story.CanPhotograph());
        game.view.LookAt(ev+Vector3.up*1.35f);Note("aim away rejected="+!story.CanPhotograph());
        var obstruction=new GameObject("QA occluder").AddComponent<BoxCollider>();
        obstruction.transform.position=(ev+game.view.position)*.5f;obstruction.size=Vector3.one*.20f;Physics.SyncTransforms();
        Note("blocked="+!story.CanPhotograph());obstruction.enabled=false;Destroy(obstruction.gameObject);Physics.SyncTransforms();
        game.view.LookAt(ev+Vector3.forward*.1f);
        Note("clue "+ev+" action="+game.TryInteract()+" collected="+story.Collected);yield return Wait(5);
        Note("after clue girl="+director.girl.activeInHierarchy+" watchers="+director.watchers.activeInHierarchy+" spider="+director.spider.activeInHierarchy+" burned="+director.burned.activeInHierarchy);
        game.LookAtMirror(new Vector3(-16,7.64f,33));yield return Wait(26);Frame("18_return");
        Note("encounter "+director.spider.activeInHierarchy+" "+director.burned.activeInHierarchy+" spider pos="+director.spider.transform.position);
        yield return Wait(14);Frame("19_spider");yield return Wait(62);
        Note("cleared="+(!director.spider.activeInHierarchy&&!director.burned.activeInHierarchy));
        shortcuts.Travel(shortcuts.desk);yield return Wait(8);Note("desk again="+game.TryInteract()+" complete="+story.Complete+" replay="+story.Reviewing);story.LeaveTerminal();
        var cast=FindAnyObjectByType<CastGallery12>();cast.Toggle();game.LookAtMirror(new Vector3(105,1.05f,107.5f));yield return Wait(15);
        Frame("11_cast");
        for(int row=0;row<2;row++){
           if(row==1){Travel(new Vector3(105,.08f,107.96f),new Vector3(105,.97f,111f));yield return Wait(14);Frame("12_cast");}
           var actors=cast.room.GetComponentsInChildren<NPCActor12>().Where(a=>(a.transform.position.z>109)==(row==1)).ToArray();
           foreach(var actor in actors){
               game.LookAtMirror(actor.transform.position+Vector3.up);eye.Render();yield return Wait(3);
               var joints=actor.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith("Head")||t.name.Contains("Spider12_Leg")||t.name.EndsWith("Spine2")).ToArray();
               var rotations=joints.Select(t=>t.localRotation).ToArray();var initial=actor.transform.position;
               float max=0;for(int k=0;k<19;k++){
                   if(k%4==0)eye.Render();yield return null;
                   for(int j=0;j<joints.Length;j++)max=Mathf.Max(max,Quaternion.Angle(rotations[j],joints[j].localRotation));
               }
               Note("npc="+actor.role+" rig="+actor.AliveRig+" joints="+joints.Length+" change="+max+" move="+Vector3.Distance(initial,actor.transform.position));
           }
        }
        cast.Toggle();Note("gallery return="+!cast.IsOpen+" done");Application.Quit(story.Complete?0:1);
    }
}
#endif
