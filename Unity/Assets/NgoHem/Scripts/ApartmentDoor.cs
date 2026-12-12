using UnityEngine;

public class ApartmentDoor : MonoBehaviour
{
    public string roomNumber;
    public float openAngle=95;
    public bool safePhysics,refinedHinge,sliding;public Vector3 slideTravel;public bool IsBlocked{get;private set;}
    public bool IsOpen { get; private set; }
    Quaternion closed;Vector3 closedPosition;
    void Awake(){closed=transform.rotation;closedPosition=transform.position;}
    public void Toggle(){IsOpen=!IsOpen;}
    void Update(){if(!safePhysics)transform.rotation=Quaternion.RotateTowards(transform.rotation,closed*Quaternion.Euler(0,IsOpen?openAngle:0,0),150*Time.deltaTime);}
    void FixedUpdate(){
        if(sliding){Slide();return;}
        if(!safePhysics)return;var next=Quaternion.RotateTowards(transform.rotation,closed*Quaternion.Euler(0,IsOpen?openAngle:0,0),110*Time.fixedDeltaTime);IsBlocked=false;if(Quaternion.Angle(transform.rotation,next)<.001f)return;var delta=next*Quaternion.Inverse(transform.rotation);
        foreach(var box in GetComponentsInChildren<BoxCollider>()){
            var position=transform.position+delta*(box.transform.position-transform.position);var rotation=delta*box.transform.rotation;var center=position+rotation*Vector3.Scale(box.center,box.transform.lossyScale);var half=Vector3.Scale(box.size,box.transform.lossyScale)*.49f;half=new Vector3(Mathf.Abs(half.x),Mathf.Abs(half.y),Mathf.Abs(half.z));
            foreach(var other in Physics.OverlapBox(center,half,rotation,~0,QueryTriggerInteraction.Ignore)){
                if(other.transform.IsChildOf(transform)||other==box)continue;
                if(other is CharacterController||Physics.ComputePenetration(box,position,rotation,other,other.transform.position,other.transform.rotation,out var direction,out var distance)&&distance>.008f){IsBlocked=true;return;}
            }
        }
        var body=GetComponent<Rigidbody>();if(body)body.MoveRotation(next);else transform.rotation=next;
    }
    void Slide(){
        var next=Vector3.MoveTowards(transform.position,closedPosition+(IsOpen?slideTravel:Vector3.zero),Time.fixedDeltaTime*.85f);var delta=next-transform.position;IsBlocked=false;if(delta.sqrMagnitude<.0000001f)return;
        foreach(var box in GetComponentsInChildren<BoxCollider>()){
            var position=box.transform.position+delta;var center=box.transform.TransformPoint(box.center)+delta;var scale=box.transform.lossyScale;var half=Vector3.Scale(box.size,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)))*.48f;
            foreach(var other in Physics.OverlapBox(center,half,box.transform.rotation,~0,QueryTriggerInteraction.Ignore)){
                if(other.transform.IsChildOf(transform))continue;
                if(Physics.ComputePenetration(box,position,box.transform.rotation,other,other.transform.position,other.transform.rotation,out var direction,out var distance)&&distance>.008f){IsBlocked=true;return;}
            }
        }
        var body=GetComponent<Rigidbody>();if(body)body.MovePosition(next);else transform.position=next;
    }
}
