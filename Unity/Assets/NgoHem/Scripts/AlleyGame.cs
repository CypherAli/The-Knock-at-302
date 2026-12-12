using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class AlleyGame : MonoBehaviour
{
    public Transform view, fuse;
    public Light flashlight,streetLamp;
    public bool districtMap;
    public NightGuardGame guard;
    public string chapterTitle="NGÕ HẺM · KHU TẬP THỂ B";
    public float eyeHeight=1.64f,viewForwardOffset;public bool allowJump;
    public float walkSpeed=2.25f,runSpeed=4.1f,acceleration=10f;
    // Look & zoom: sensitivity is no longer a hard per-frame multiplier, the
    // delta is low-passed so high-FPS mice do not snap the camera around.
    public float mouseSensitivity=1.0f,lookFilter=45f; // Bản 14: 26 -> 45 (trễ chuột ~38 ms -> ~22 ms)
    public float zoomFov=44f,zoomSpeed=11f,strafeRoll=1.1f;
    float lookX,lookY,torchBaseIntensity=1f,torchLevel=1f;
    // Handheld-cam feel (Don't Scream Together style): spring-damped look
    // + low-frequency breathing sway when standing still.
    float lookXVel,lookYVel,swayT;
    public bool useAnimationSteps;
    // ---- Dáng đi thật (bản 11). Số đo theo người lớn ~1,8 m:
    // đi bộ thường 1,4-1,6 m/s, nhịp ~1,8-2 bước/s; chạy chậm 3,5-4 m/s, ~2,7 bước/s.
    public bool realisticGait=true;
    public float realWalkSpeed=1.55f,realJogSpeed=3.7f,backwardFactor=.62f,strafeFactor=.80f;
    public float walkAccel=3.4f,jogAccel=2.4f,brakeDecel=5.5f,airControl=.25f;
    public float staminaSeconds=9f,staminaRecover=.55f,sprintSpeed=5.6f,sprintAfter=1.1f;
    public bool Sprinting{get;private set;} float runHeld;
    // Bản 12b: dốc ảnh hưởng tốc độ (hàm Tobler) + camera êm khi bước lên/xuống bậc
    [Header("Bản 12b - địa hình")] public bool slopeAffectsSpeed=true;public float stepSmoothing=9f;
    public float SlopeGrade{get;private set;} float stepCam;
    public float Stamina01{get;private set;}=1f; float stairBlend;   // Bản 14: 0..1, chuyển mượt tốc độ khi vào/ra cầu thang (~0,25 s)
    public float StepCadence{get;private set;}
    public string GroundSurface{get;private set;}="Concrete";
    float gaitPhase,lastStepPhase,landDip,fallSpeed,breathLoud,exhaustedUntil;bool wasGrounded=true;
    AudioSource breath;AudioClip[] surfaceSteps;
    GuardMotion10 modernMotion;float bobWeight;
    Vector3 horizontalVelocity;
    GUIStyle label;
    CharacterController controller;
    AudioSource footsteps, atmosphere, knocks;
    AudioClip stepClip;
    float pitch,vertical,stepClock,walkClock,startTime;
    bool torchOn=true;Camera viewCamera;AudioClip clickClip;
    bool started,paused,repaired,finished,knocked;
    public bool HasStarted => started;
    public bool IsRepaired => repaired;
    public bool IsFinished => finished;
    string message="";float messageUntil;
    void Start()
    {
        Application.runInBackground=true;
        controller=GetComponent<CharacterController>();
        modernMotion=GetComponentInChildren<GuardMotion10>();
        footsteps=gameObject.AddComponent<AudioSource>();footsteps.volume=.26f;stepClip=MakeSound(.13f,1);
        atmosphere=gameObject.AddComponent<AudioSource>();atmosphere.loop=true;atmosphere.volume=.28f;atmosphere.clip=MakeSound(4,0);atmosphere.Play();
        var knockPosition=new GameObject("Knocking behind a closed door");knockPosition.transform.position=new Vector3(-.95f,1.8f,15);
        knocks=knockPosition.AddComponent<AudioSource>();knocks.volume=.5f;knocks.spatialBlend=1;knocks.minDistance=1;knocks.maxDistance=14;
        viewCamera=view?view.GetComponent<Camera>():null;
        if(viewCamera)baseFov=viewCamera.fieldOfView;
        if(flashlight){torchBaseIntensity=flashlight.intensity;torchLevel=torchOn?1:0;managedEnabled=flashlight.enabled;}
        clickClip=MakeSound(.06f,3);
        if(realisticGait){
            walkSpeed=realWalkSpeed;runSpeed=realJogSpeed;
            // Bậc cầu thang chung cư VN cao 15-18 cm; dốc ram xe máy tới ~20°.
            controller.stepOffset=Mathf.Max(controller.stepOffset,.30f);controller.slopeLimit=Mathf.Max(controller.slopeLimit,48f);
            if(modernMotion&&modernMotion.HumanReady)useAnimationSteps=true;
            surfaceSteps=new AudioClip[5];for(int i=0;i<5;i++)surfaceSteps[i]=MakeStep(i);
            breath=gameObject.AddComponent<AudioSource>();breath.loop=true;breath.volume=0;breath.clip=MakeSound(3.2f,4);breath.Play();
        }
        SetCursor(false);
    }
    float baseFov=74,baseFovRun;bool managedEnabled;
    static void SetCursor(bool locked)
    {
        if(Application.isBatchMode)return;
        Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!locked;
    }
    public void BeginGame(){if(finished)return;if(!started)startTime=Time.time;started=true;paused=false;SetCursor(true);}
    public void ResetMovementView(){horizontalVelocity=Vector3.zero;vertical=0;pitch=0;walkClock=0;view.localPosition=new Vector3(0,eyeHeight,viewForwardOffset);view.localRotation=Quaternion.identity;}
    public void LookAtMirror(Vector3 point){
        Vector3 flat=point-transform.position;flat.y=0;
        if(flat.sqrMagnitude<.0001f)return;
        transform.rotation=Quaternion.LookRotation(flat);
        Vector3 direction=point-view.position;
        pitch=Mathf.Clamp(-Mathf.Atan2(direction.y,Vector3.ProjectOnPlane(direction,Vector3.up).magnitude)*Mathf.Rad2Deg,-84,84);
        lookX=lookY=lookXVel=lookYVel=0;
        view.localRotation=Quaternion.Euler(pitch,0,0);
        if(modernMotion)modernMotion.ResetAfterTravel();
    }
    public void PlayAnimatedStep(float speed){if(!started||paused||!footsteps)return;if(realisticGait&&surfaceSteps!=null){PlayStep(speed);return;}footsteps.pitch=Random.Range(.94f,1.04f);footsteps.volume=speed>3?.30f:.22f;footsteps.PlayOneShot(stepClip);}
    // Bề mặt dưới chân: đoán từ tên vật liệu (Tile/Wood/Metal/Puddle...) để tiếng bước khác nhau.
    int SurfaceIndex(){
        if(!Physics.Raycast(transform.position+Vector3.up*.3f,Vector3.down,out RaycastHit h,1.2f,~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore))return 0;
        var r=h.collider.GetComponent<Renderer>();string n=(r&&r.sharedMaterial?r.sharedMaterial.name:h.collider.name).ToLowerInvariant();
        if(WeatherWet&&(n.Contains("road")||n.Contains("concrete")||n.Contains("lane")||n.Contains("asphalt"))){GroundSurface="Wet";return 4;}
        if(n.Contains("puddle")||n.Contains("water")){GroundSurface="Water";return 4;}
        if(n.Contains("wood")||n.Contains("walnut")||n.Contains("plank")){GroundSurface="Wood";return 2;}
        if(n.Contains("metal")||n.Contains("iron")||n.Contains("steel")||n.Contains("chrome")||n.Contains("lift")){GroundSurface="Metal";return 3;}
        if(n.Contains("tile")||n.Contains("ceramic")||n.Contains("terrazzo")){GroundSurface="Tile";return 1;}
        GroundSurface="Concrete";return 0;
    }
    public static bool WeatherWet;
    void PlayStep(float speed){
        if(!footsteps)return;int i=SurfaceIndex();var clip=surfaceSteps!=null?surfaceSteps[i]:stepClip;
        footsteps.pitch=Random.Range(.92f,1.05f)*(i==3?1.1f:1f);footsteps.volume=Mathf.Lerp(.16f,.34f,Mathf.InverseLerp(1f,4f,speed))*(i==2?1.15f:1f);
        footsteps.PlayOneShot(clip);
    }
    bool OnStairs(){
        // Hai tia trước/sau chân: chênh độ cao 10-25 cm trong 35 cm ngang = đang ở bậc thang.
        Vector3 f=transform.forward*.35f,o=transform.position+Vector3.up*.6f;
        if(Physics.Raycast(o+f,Vector3.down,out RaycastHit a,1.4f,~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore)&&Physics.Raycast(o,Vector3.down,out RaycastHit b,1.4f,~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore)){
            float d=Mathf.Abs(a.point.y-b.point.y);return d>.1f&&d<.45f&&Vector3.Angle(a.normal,Vector3.up)<10;   // Bản 14: 35 cm ngang có thể vắt qua 2 bậc (33 cm) -> nới tới 45 cm
        }
        return false;
    }
    // Tiếng bước tổng hợp: 0 bê tông, 1 gạch men, 2 sàn gỗ, 3 kim loại, 4 ướt
    static AudioClip MakeStep(int kind){
        int rate=22050;float len=kind==4?.22f:kind==3?.18f:.14f;float[] d=new float[(int)(len*rate)];var rng=new System.Random(77+kind);float lp=0,lp2=0;
        for(int i=0;i<d.Length;i++){float t=i/(float)rate,n=(float)rng.NextDouble()*2-1;lp=Mathf.Lerp(lp,n,kind==1?.35f:kind==2?.08f:.14f);lp2=Mathf.Lerp(lp2,lp,.3f);
            float heel=Mathf.Exp(-t*(kind==2?26:38)),toe=t>.045f?Mathf.Exp(-(t-.045f)*48)*.55f:0;
            float v=(lp2*1.3f)*(heel+toe);
            if(kind==1)v+=Mathf.Sin(t*2*Mathf.PI*1850)*Mathf.Exp(-t*120)*.18f;           // tiếng "cạch" gạch men
            if(kind==2)v+=Mathf.Sin(t*2*Mathf.PI*110)*Mathf.Exp(-t*30)*.35f;             // sàn gỗ cộng hưởng trầm
            if(kind==3)v+=(Mathf.Sin(t*2*Mathf.PI*620)+.6f*Mathf.Sin(t*2*Mathf.PI*1430))*Mathf.Exp(-t*22)*.16f; // tôn/thép ngân
            if(kind==4)v=v*.6f+n*Mathf.Exp(-Mathf.Abs(t-.06f)*55)*.35f;                  // bì bõm nước
            d[i]=Mathf.Clamp(v,-1,1);}
        var c=AudioClip.Create("Step11 surface "+kind,d.Length,1,rate,false);c.SetData(d,0);return c;
    }
    public bool TryRepairFuse()
    {
        if(guard || !started || paused || repaired || finished || !view || !fuse || Vector3.Distance(view.position,fuse.position)>=1.7f)return false;
        if(!Physics.Raycast(view.position,view.forward,out RaycastHit hit,1.8f,InteractionMask,QueryTriggerInteraction.Ignore) || hit.transform!=fuse)return false;
        repaired=true;streetLamp.GetComponent<AlleyFlicker>().repaired=true;Say(districtMap?"Điện đã ổn định. Rời chung cư và quay về đầu đường.":"Điện đã ổn định. Quay về đầu ngõ.",5);return true;
    }
    public const int InteractionMask=~((1<<26)|(1<<28)|(1<<29)|(1<<30));
    public float TorchPower=>torchBaseIntensity*Mathf.SmoothStep(0,1,torchLevel);
    public bool IsPaused=>paused;
    public bool TryInteract()
    {
        if(!started || paused || finished)return false;
        var physicsUse=GetComponent<PhysicsInteractor05>();if(physicsUse&&physicsUse.TryUse())return true;
        if(guard&&guard.TryInteract())return true;
        if(Physics.Raycast(view.position,view.forward,out RaycastHit hit,1.8f,InteractionMask,QueryTriggerInteraction.Ignore)){
            var warning=hit.transform.GetComponentInParent<WarningNPC12>();if(warning){warning.Speak(this);return true;}
            var lift=hit.transform.GetComponentInParent<LiftButton07>();if(lift){lift.Use(this);return true;}
            var door=hit.transform.GetComponentInParent<ApartmentDoor>();
            if(door){door.Toggle();Say((door.IsOpen?"Mở cửa căn ":"Đóng cửa căn ")+door.roomNumber,2);return true;}
        }
        return TryRepairFuse();
    }
    public void Notify(string text,float duration){Say(text,duration);}
    public void KnockAt(Vector3 p){if(knocks){knocks.transform.position=p;knocks.PlayOneShot(MakeSound(.7f,2));}}
    void Update()
    {
        if(!started || finished)return;
        if(guard&&guard.InTerminal){if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Escape))guard.LeaveTerminal();return;}
        if(Input.GetKeyDown(KeyCode.Escape)){paused=!paused;SetCursor(!paused);}
        if(paused)return;
        // Frame-rate independent mouse look: critically-damped spring, so any
        // mouse / any FPS feels identical - no snap at high polling rates.
        float dtLook=Time.deltaTime;
        if(!realisticGait){}
        float invDt=1f/Mathf.Max(dtLook,.0001f);float targetX=Input.GetAxis("Mouse X")*mouseSensitivity*1.1667f*invDt; // Bản 14: góc xoay không phụ thuộc FPS
        float targetY=Input.GetAxis("Mouse Y")*mouseSensitivity*1.1667f*invDt;
        lookXVel=Mathf.Lerp(lookXVel,targetX,1f-Mathf.Exp(-lookFilter*dtLook));
        lookYVel=Mathf.Lerp(lookYVel,targetY,1f-Mathf.Exp(-lookFilter*dtLook));
        lookX=lookXVel*dtLook;lookY=lookYVel*dtLook;
        pitch=Mathf.Clamp(pitch-lookY,-84,84);
        transform.Rotate(0,lookX,0);
        Vector2 input=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));input=Vector2.ClampMagnitude(input,1);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(B2WalkCheck.Running)input=B2WalkCheck.Axis;
#endif
        bool moving=input.sqrMagnitude>.01f;
        float dt=Time.deltaTime;
        bool grounded=controller.isGrounded;
        // --- Thể lực: chạy chậm được ~9 s rồi phải đi bộ hồi sức (người thường, đêm, mặc măng tô)
        bool sprintKey=Input.GetKey(KeyCode.LeftShift);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(B2WalkCheck.Running)sprintKey=B2WalkCheck.Shift;
#endif
        bool wantsRun=sprintKey&&input.y>.3f&&Time.time>exhaustedUntil;
        // Giữ Shift đủ lâu khi đang chạy thẳng => chạy nước rút (người thường 5,5-6,5 m/s), tốn thể lực gấp 2,4 lần
        runHeld=wantsRun&&moving?runHeld+Time.deltaTime:0;Sprinting=realisticGait&&runHeld>sprintAfter&&Stamina01>.25f&&Mathf.Abs(input.x)<.35f;
        if(realisticGait){
            float drain=wantsRun&&moving?(Sprinting?2.4f:1f)/staminaSeconds:-staminaRecover/staminaSeconds*(moving?.6f:1f);
            Stamina01=Mathf.Clamp01(Stamina01-drain*dt);
            if(Stamina01<=0.001f){exhaustedUntil=Time.time+3.5f;wantsRun=false;}
        }
        float speed=Sprinting?sprintSpeed:wantsRun?runSpeed:walkSpeed;
        if(realisticGait){
            // Người thật đi lùi / đi ngang chậm hơn hẳn đi thẳng; Stamina thấp thì chạy đuối dần.
            float dirFactor=input.y<-.1f?backwardFactor:Mathf.Lerp(1f,strafeFactor,Mathf.Abs(input.x)*(1-Mathf.Abs(input.y)));
            speed*=dirFactor;if(wantsRun)speed=Mathf.Lerp(walkSpeed*1.35f,speed,Mathf.SmoothStep(0,1,Stamina01*3f));
            stairBlend=Mathf.MoveTowards(stairBlend,OnStairs()?1f:0f,dt*4f);speed*=Mathf.Lerp(1f,.55f,stairBlend);   // Bản 14: người thật lên/xuống thang ~0,6-0,8 m/s ngang (1,8-2,2 bậc/s x 0,30 m), không phải 1,15 m/s
            // Dốc: hàm đi bộ Tobler v ∝ exp(-3,5·|độ dốc + 0,05|) — nhanh nhất khi xuống dốc nhẹ ~5%,
            // lên dốc 10% chậm ~30%, xuống dốc gắt cũng phải hãm lại. Độ dốc đo THEO HƯỚNG ĐANG ĐI.
            SlopeGrade=0;
            if(slopeAffectsSpeed&&moving&&grounded){
                Vector3 rayO=transform.TransformPoint(controller.center);
                if(Physics.Raycast(rayO,Vector3.down,out RaycastHit gh,controller.height*.5f+.45f,~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore)&&gh.normal.y>.5f){
                    Vector3 mv=transform.right*input.x+transform.forward*input.y;mv.y=0;
                    if(mv.sqrMagnitude>.001f){mv.Normalize();SlopeGrade=-(mv.x*gh.normal.x+mv.z*gh.normal.z)/gh.normal.y;
                        speed*=Mathf.Clamp(Mathf.Exp(-3.5f*(Mathf.Abs(SlopeGrade+.05f)-.05f)),.6f,1.08f);}
                }
            }
        }
        if(grounded && vertical<0)vertical=-2;
        if(allowJump&&grounded&&Input.GetKeyDown(KeyCode.Space))vertical=Mathf.Sqrt(-2*Physics.gravity.y*.35f);
        vertical+=Physics.gravity.y*dt;
        Vector3 desired=(transform.right*input.x+transform.forward*input.y)*speed;
        if(realisticGait){
            // Quán tính cơ thể: tăng tốc chậm hơn phanh; đang chạy đổi hướng mất đà.
            float accel=desired.sqrMagnitude<horizontalVelocity.sqrMagnitude?brakeDecel:(Sprinting?jogAccel*.8f:wantsRun?jogAccel:walkAccel);
            if(!grounded)accel*=airControl;
            Vector3 along=Vector3.Project(horizontalVelocity,desired.sqrMagnitude>.0001f?desired.normalized:horizontalVelocity.normalized);
            Vector3 side=horizontalVelocity-along;   // phần vận tốc lệch hướng bị ma sát giày triệt nhanh hơn
            // chạy càng nhanh càng khó đổi hướng: ma sát ngang có hạn (~0,7 g) => ôm cua rộng, trượt nhẹ như thật
            side=Vector3.MoveTowards(side,Vector3.zero,Mathf.Min(brakeDecel*1.4f,6.8f/(1f+horizontalVelocity.magnitude*.12f))*dt);
            horizontalVelocity=Vector3.MoveTowards(along+side,desired,accel*dt);
        }else{
            float accel=useAnimationSteps&&!moving?20:acceleration*(speed>runSpeed-.1f?.55f:1f);
            horizontalVelocity=Vector3.MoveTowards(horizontalVelocity,desired,accel*dt);
        }
        float yBefore=transform.position.y;bool groundedBefore=wasGrounded;
        controller.Move((horizontalVelocity+Vector3.up*vertical)*dt);
        if(realisticGait){
            // Bậc thang: CharacterController nhảy vọt lên cả bậc trong 1 khung -> mắt giật. Người thật nâng đầu
            // theo đùi trong ~0,25 s. Giữ camera đứng yên trong thế giới lúc nhảy bậc rồi trả dần về vị trí mắt.
            float dyStep=transform.position.y-yBefore;
            if(grounded&&groundedBefore&&Mathf.Abs(dyStep)>.03f&&Mathf.Abs(dyStep)<.45f){stepCam=Mathf.Clamp(stepCam-dyStep,-.4f,.4f);view.localPosition-=new Vector3(0,dyStep,0);}
            stepCam=Mathf.Lerp(stepCam,0,1f-Mathf.Exp(-stepSmoothing*dt));
        }
        // --- Tiếp đất sau khi rơi / nhảy: đầu gối hấp thụ, mắt hạ xuống một chút
        if(!grounded)fallSpeed=Mathf.Max(fallSpeed,-controller.velocity.y);
        if(grounded&&!wasGrounded&&fallSpeed>2.2f){landDip=Mathf.Clamp(fallSpeed*.012f,.02f,.07f);PlayStep(1.3f);}
        if(grounded)fallSpeed=0;wasGrounded=grounded;landDip=Mathf.MoveTowards(landDip,0,dt*.22f);
        float planar=new Vector2(controller.velocity.x,controller.velocity.z).magnitude;
        float eyeForward=Mathf.Lerp(viewForwardOffset,-.14f,Mathf.InverseLerp(45,75,pitch));
        if(!moving)swayT+=dt;
        float breathX=Mathf.PerlinNoise(swayT+1.7f,0)-.5f,breathY=Mathf.PerlinNoise(swayT*.73f,9)-.5f;
        float idleW=Mathf.InverseLerp(.6f,0f,planar);
        if(realisticGait){
            // Nhịp bước (cadence) theo tốc độ thật: 1,4 m/s ~1,8 bước/s; 3,7 m/s ~2,7 bước/s.
            StepCadence=planar<.15f?0:planar<4f?Mathf.Lerp(1.55f,2.75f,Mathf.InverseLerp(.8f,3.8f,planar)):Mathf.Lerp(2.75f,3.3f,Mathf.InverseLerp(3.8f,6f,planar));
            float phase;
            if(useAnimationSteps&&modernMotion&&modernMotion.HumanReady)phase=modernMotion.GaitPhase*2f;   // 1 chu kỳ clip = 2 bước
            else{gaitPhase+=StepCadence*dt;phase=gaitPhase;}
            float stepFrac=phase-Mathf.Floor(phase);
            float moveW=Mathf.InverseLerp(.15f,1.2f,planar);float runW=Mathf.InverseLerp(2.2f,3.6f,planar);
            // Đỉnh đầu cao nhất giữa bước, thấp nhất lúc gót chạm đất (biên độ thật 4-5 cm, game giữ ~1/3 cho đỡ say).
            float vBob=(-Mathf.Cos(stepFrac*Mathf.PI*2)*.5f+.5f)*Mathf.Lerp(.013f,.024f,runW)*moveW;
            float lat=Mathf.Sin(phase*Mathf.PI)*Mathf.Lerp(.0075f,.004f,runW)*moveW;   // lắc ngang nửa tần số
            float y=eyeHeight-Mathf.Lerp(.013f,.024f,runW)*moveW*.5f+vBob-landDip+breathY*.006f*idleW+stepCam;
            view.localPosition=Vector3.Lerp(view.localPosition,new Vector3(lat+breathX*.009f*idleW,y,eyeForward),1f-Mathf.Exp(-18f*dt));
            float nod=(Mathf.Cos(stepFrac*Mathf.PI*2))*.35f*moveW*(1+runW);   // gật nhẹ khi gót chạm
            float rollTarget=-input.x*strafeRoll+Mathf.Sin(phase*Mathf.PI)*.45f*moveW+breathX*2f*idleW;
            float roll=Mathf.Lerp(view.localEulerAngles.z>180?view.localEulerAngles.z-360:view.localEulerAngles.z,rollTarget,1f-Mathf.Exp(-9f*dt));
            view.localRotation=Quaternion.Euler(pitch+nod+landDip*60f,0,roll);
            // Tiếng bước: đúng khoảnh khắc gót chạm (khi không có chân IK báo bước)
            if(!useAnimationSteps&&grounded&&planar>.3f&&Mathf.Floor(phase)!=Mathf.Floor(lastStepPhase))PlayStep(planar);
            lastStepPhase=phase;
            // Thở dốc khi mệt
            breathLoud=Mathf.MoveTowards(breathLoud,(1-Stamina01)*(runW>.2f||Time.time<exhaustedUntil?1f:.55f),dt*.5f);
            if(breath){breath.volume=breathLoud*.22f;breath.pitch=Mathf.Lerp(.9f,1.25f,breathLoud);}
            if(viewCamera&&!Input.GetMouseButton(1))baseFovRun=Mathf.Lerp(baseFovRun,runW*3.5f+(Sprinting?3f:0),1f-Mathf.Exp(-4f*dt));
        }else{
            walkClock+=dt*(moving?speed*2.6f:1f);
            float bobScale=moving?Mathf.InverseLerp(.4f,2.6f,speed):.25f;
            float sway=Mathf.Sin(walkClock*.5f)*.004f*bobScale+(moving?0:breathX)*.011f;
            float bob=eyeHeight+(moving?Mathf.Sin(walkClock)*.0068f:Mathf.Sin(walkClock*.55f)*.0016f)+(moving?0:breathY)*.007f;
            view.localPosition=Vector3.Lerp(view.localPosition,new Vector3(sway,bob,eyeForward),1f-Mathf.Exp(-14f*dt));
            float roll=Mathf.Lerp(view.localEulerAngles.z>180?view.localEulerAngles.z-360:view.localEulerAngles.z,-input.x*strafeRoll+(moving?0:breathX)*2.4f,1f-Mathf.Exp(-9f*dt));
            view.localRotation=Quaternion.Euler(pitch,0,roll);
        }
        if(viewCamera){bool zooming=Input.GetMouseButton(1);float want=zooming?zoomFov:baseFov+baseFovRun;viewCamera.fieldOfView=Mathf.Lerp(viewCamera.fieldOfView,want,1f-Mathf.Exp(-zoomSpeed*Time.deltaTime));}
        if(!realisticGait&&useAnimationSteps&&modernMotion){float actual=new Vector2(controller.velocity.x,controller.velocity.z).magnitude;bobWeight=Mathf.MoveTowards(bobWeight,actual>.2f?1:0,Time.deltaTime*7);float phase=modernMotion.GaitPhase*Mathf.PI*2;view.localPosition=new Vector3(Mathf.Sin(phase)*.0025f*bobWeight,eyeHeight+Mathf.Sin(phase*2)*.006f*bobWeight,eyeForward);view.localRotation=Quaternion.Euler(pitch,0,0);}
        bool toggle=Input.GetKeyDown(KeyCode.F);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(B2WalkCheck.Running&&B2WalkCheck.Flash){toggle=true;B2WalkCheck.Flash=false;}
#endif
        if(toggle){torchOn=!torchOn;if(footsteps)footsteps.PlayOneShot(clickClip);}
        // Smooth on/off ramp with a short warm-up flicker instead of a hard cut.
        if(flashlight&&torchLevel!=(torchOn?1:0)){
            torchLevel=Mathf.MoveTowards(torchLevel,torchOn?1:0,Time.deltaTime/(torchOn?.14f:.20f));
            if(!torchOn&&torchLevel<=0f)flashlight.enabled=false;else flashlight.enabled=true;managedEnabled=flashlight.enabled;
            float flicker=torchOn&&torchLevel<.85f?Mathf.Lerp(.55f,1.15f,Mathf.PerlinNoise(Time.time*40,3)):1f;
            flashlight.intensity=torchBaseIntensity*Mathf.SmoothStep(0,1,torchLevel)*flicker;
        }else if(flashlight&&managedEnabled!=flashlight.enabled){
            torchOn=flashlight.enabled;torchLevel=torchOn?1:0;managedEnabled=flashlight.enabled;
            torchBaseIntensity=torchBaseIntensity<=0?flashlight.intensity:torchBaseIntensity;
        }
        if(!realisticGait&&!useAnimationSteps&&moving && controller.isGrounded){stepClock+=Time.deltaTime;if(stepClock>Mathf.Lerp(.84f,1.2f,Mathf.InverseLerp(2.6f,4.1f,speed))/speed){stepClock=0;footsteps.pitch=Random.Range(.94f,1.04f);footsteps.PlayOneShot(stepClip);}}
        if(!districtMap && !knocked && transform.position.z>17){knocked=true;knocks.PlayOneShot(MakeSound(.7f,2));Say("Có tiếng gõ từ căn hộ phía sau...",4);}
        if(Input.GetKeyDown(KeyCode.E))TryInteract();
        if(!guard&&repaired && transform.position.z<0){finished=true;SetCursor(false);}
    }
    void Say(string text,float duration){message=text;messageUntil=Time.time+duration;}
    void OnGUI()
    {
        if(label==null)label=new GUIStyle(GUI.skin.label){fontSize=18,wordWrap=true,alignment=TextAnchor.MiddleCenter};label.normal.textColor=new Color(.81f,.85f,.75f);
        if(!started || paused || finished){
            label.alignment=TextAnchor.MiddleCenter;
            GUI.color=new Color(0,0,0,.9f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;
            label.fontSize=38;GUI.Label(new Rect(0,Screen.height*.23f,Screen.width,65),finished?"BẠN ĐÃ RỜI KHỎI KHU NHÀ":districtMap?chapterTitle:"NGÕ HẺM · 00:13",label);
            label.fontSize=17;GUI.Label(new Rect(Screen.width*.22f,Screen.height*.36f,Screen.width*.56f,120),finished?"Bản thử nghiệm bối cảnh kết thúc.\nMột đêm khác vẫn đang chờ.":districtMap?"Hà Nội. Khu tập thể B. Sau nửa đêm.\nTìm cầu dao trong căn 402 ở tầng 4.\n\nWASD: di chuyển · Chuột: nhìn · F: đèn pin\nE: mở cửa / sửa cầu dao · Shift: đi nhanh · Esc: tạm dừng": "Hà Nội. Sau nửa đêm.\nĐèn đường liên tục chớp tắt. Hộp điện nằm cuối ngõ.\n\nWASD: di chuyển · Chuột: nhìn · F: đèn pin\nE: sửa hộp điện khi nhìn vào nó · Shift: đi nhanh · Esc: tạm dừng",label);
            if(guard){GUI.color=new Color(.035f,.055f,.06f);GUI.DrawTexture(new Rect(Screen.width*.18f,Screen.height*.34f,Screen.width*.64f,145),Texture2D.whiteTexture);GUI.color=Color.white;GUI.Label(new Rect(Screen.width*.22f,Screen.height*.35f,Screen.width*.56f,135),"CA TRỰC ĐÊM   /   00:13\nVào phòng bảo vệ, quan sát K04 và ghi clip bằng R.\nLên kiểm tra cửa 302, rồi trở về đối chiếu.\nWASD: đi · Chuột: nhìn · F: đèn pin · E: tương tác",label);}
            if(!finished && GUI.Button(new Rect(Screen.width/2-100,Screen.height*.62f,200,42),paused?"TIẾP TỤC":"BƯỚC VÀO NGÕ"))BeginGame();
            return;
        }
        if(guard&&guard.InTerminal){guard.DrawTerminal();return;}
        label.fontSize=14;label.alignment=TextAnchor.UpperLeft;
        float elapsed=Time.time-startTime;GUI.Label(new Rect(28,24,500,35),"● REC   "+Mathf.FloorToInt(elapsed/60).ToString("00")+":"+Mathf.FloorToInt(elapsed%60).ToString("00")+"     HÀ NỘI / TAPE 01",label);
        if(realisticGait&&Stamina01<.98f){GUI.color=new Color(1,1,1,.55f);GUI.DrawTexture(new Rect(Screen.width/2-60,Screen.height-84,120*Stamina01,3),Texture2D.whiteTexture);GUI.color=Color.white;}
        label.alignment=TextAnchor.LowerCenter;
        string objective=districtMap?(repaired?"Rời chung cư và quay về đầu đường.":"Khu tập thể B · Tìm cầu dao trong căn 402, tầng 4."):(repaired?"Quay lại đầu ngõ.":"Tìm hộp điện ở cuối ngõ.");
        if(guard)objective=guard.InTerminal?guard.TerminalHint:guard.Objective;
        GUI.Label(new Rect(0,Screen.height-78,Screen.width,32),Time.time<messageUntil?message:objective,label);
        bool clue=guard&&guard.CanPhotograph();
        if(clue) GUI.Label(new Rect(0,Screen.height*.56f,Screen.width,35),"[E]  Chụp dấu vết dưới chân cửa 302",label);
        else if(districtMap && Physics.Raycast(view.position,view.forward,out RaycastHit doorHit,1.8f,InteractionMask,QueryTriggerInteraction.Ignore)){
            if(doorHit.transform.GetComponentInParent<WarningNPC12>())GUI.Label(new Rect(0,Screen.height*.56f,Screen.width,35),"[E]  Hỏi chuyện bà cụ",label);
            var lift=doorHit.transform.GetComponentInParent<LiftButton07>();if(lift)GUI.Label(new Rect(0,Screen.height*.56f,Screen.width,35),lift.Hint,label);
            var door=doorHit.transform.GetComponentInParent<ApartmentDoor>();if(door)GUI.Label(new Rect(0,Screen.height*.56f,Screen.width,35),"[E] "+(door.IsOpen?"Đóng":"Mở")+" cửa căn "+door.roomNumber,label);
        }
        if(!guard&&!repaired && fuse&&Vector3.Distance(view.position,fuse.position)<1.7f)GUI.Label(new Rect(0,Screen.height*.60f,Screen.width,35),"Nhìn vào hộp điện · [E] Sửa cầu dao",label);
        if(guard&&!guard.InTerminal&&Vector3.Distance(view.position,guard.deskUse.position)<2.1f)GUI.Label(new Rect(0,Screen.height*.60f,Screen.width,35),"[E] Ngồi xem camera",label);
    }
    static AudioClip MakeSound(float seconds,int kind)
    {
        int rate=22050;float[] data=new float[(int)(seconds*rate)];var rng=new System.Random(431+kind);
        float filtered=0;for(int i=0;i<data.Length;i++){float t=i/(float)rate,n=(float)rng.NextDouble()*2-1;filtered=Mathf.Lerp(filtered,n,.12f);
            data[i]=kind==4?filtered*(.5f+.5f*Mathf.Sin(t*2*Mathf.PI*.62f))*Mathf.Max(0,Mathf.Sin(t*2*Mathf.PI*.62f))*.9f:kind==0?(Mathf.Sin(t*2*Mathf.PI*47)*.055f+filtered*.11f):kind==1?filtered*Mathf.Exp(-t*32)*.8f:kind==3?(Mathf.Sin(t*2*Mathf.PI*2100)*Mathf.Exp(-t*90)*.45f+filtered*Mathf.Exp(-t*160)*.5f):Mathf.Sin(t*2*Mathf.PI*85)*Mathf.Exp(-(t%.23f)*38)*.55f;
        }
        var clip=AudioClip.Create("Original procedural ambience "+kind,data.Length,1,rate,false);clip.SetData(data,0);return clip;
    }
}
