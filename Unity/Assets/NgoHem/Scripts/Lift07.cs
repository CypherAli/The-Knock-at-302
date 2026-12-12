using UnityEngine;
using System.Collections.Generic;
public class Lift07:MonoBehaviour {
 public Rigidbody cabin;public Rigidbody[] cabinDoors,landingDoors;public TextMesh[] indicators;public float[] floorY;public Vector3 center=new Vector3(-13.55f,0,24.5f);public AlleyGame player;
 public int CurrentFloor{get;private set;}public int TargetFloor{get;private set;}public bool IsMoving=>state==3;public float DoorOpen=>opening;public int SafetyBlocks{get;private set;}
 readonly Queue<int> requests=new Queue<int>();Vector3[] cabinClosed,landingClosed;float opening=1,speed,dwell,lastY;int state=1;CharacterController controller;Collider[] overlaps=new Collider[48];
 void Awake(){controller=player?player.GetComponent<CharacterController>():null;cabinClosed=new Vector3[cabinDoors.Length];for(int i=0;i<cabinDoors.Length;i++)cabinClosed[i]=cabinDoors[i].transform.localPosition;landingClosed=new Vector3[landingDoors.Length];for(int i=0;i<landingDoors.Length;i++)landingClosed[i]=landingDoors[i].position;lastY=cabin.position.y;ApplyDoors(true);}
 public void Request(int floor){floor=Mathf.Clamp(floor,0,floorY.Length-1);if(floor==CurrentFloor&&state!=3){state=1;dwell=0;return;}if(!requests.Contains(floor))requests.Enqueue(floor);if(state==0)state=2;}
 bool Blocked(){var p=new Vector3(center.x-1.09f,floorY[CurrentFloor]+1.0f,center.z);int count=Physics.OverlapBoxNonAlloc(p,new Vector3(.20f,.92f,.60f),overlaps,Quaternion.identity,~((1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore);for(int i=0;i<count;i++){var c=overlaps[i];if(c.transform.IsChildOf(transform))continue;if(c is CharacterController||c.attachedRigidbody&&!c.attachedRigidbody.isKinematic)return true;}return false;}
 void FixedUpdate(){
  float actual=cabin.position.y-lastY;lastY=cabin.position.y;if(controller&&controller.enabled&&Mathf.Abs(actual)>.00001f){var p=player.transform.position;if(Mathf.Abs(p.x-center.x)<.99f&&Mathf.Abs(p.z-center.z)<.98f&&p.y-(cabin.position.y-actual)>-.08f&&p.y-(cabin.position.y-actual)<.28f)controller.Move(Vector3.up*actual);}
  float dt=Time.fixedDeltaTime;
  if(state==1){opening=Mathf.MoveTowards(opening,1,dt*1.25f);if(opening>.999f){dwell+=dt;if(dwell>4||requests.Count>0&&dwell>1.3f)state=2;}}
  else if(state==2){if(Blocked()){SafetyBlocks++;state=1;dwell=0;}else{opening=Mathf.MoveTowards(opening,0,dt*1.25f);if(opening<.001f){if(requests.Count>0){TargetFloor=requests.Dequeue();state=3;speed=0;}else state=0;}}}
  else if(state==3){float distance=floorY[TargetFloor]-cabin.position.y;float desired=Mathf.Min(1.7f,Mathf.Sqrt(2*1.2f*Mathf.Abs(distance)));speed=Mathf.MoveTowards(speed,desired,1.2f*dt);float y=Mathf.MoveTowards(cabin.position.y,floorY[TargetFloor],Mathf.Max(.025f,speed)*dt);cabin.MovePosition(new Vector3(center.x,y,center.z));if(Mathf.Abs(y-floorY[TargetFloor])<.001f){CurrentFloor=TargetFloor;state=1;dwell=0;speed=0;}}
  ApplyDoors(false);foreach(var text in indicators)if(text)text.text=(state==3?(floorY[TargetFloor]>cabin.position.y?"▲ ":"▼ "):"")+(state==3?Mathf.Clamp(Mathf.RoundToInt((cabin.position.y-.14f)/3.35f)+1,1,9):CurrentFloor+1).ToString();
 }
 void ApplyDoors(bool immediate){for(int i=0;i<cabinDoors.Length;i++){var pos=cabin.transform.TransformPoint(cabinClosed[i]+Vector3.forward*(i==0?-.60f:.60f)*opening);if(immediate)cabinDoors[i].position=pos;else cabinDoors[i].MovePosition(pos);}for(int i=0;i<landingDoors.Length;i++){float open=i/2==CurrentFloor?opening:0;var pos=landingClosed[i]+Vector3.forward*(i%2==0?-.60f:.60f)*open;if(immediate)landingDoors[i].position=pos;else landingDoors[i].MovePosition(pos);}}
}
