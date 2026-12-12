using UnityEngine;
public class PhysicsInteractor05:MonoBehaviour {
 public Camera view;public Rigidbody Held{get;private set;}public float reach=1.65f;
 Collider playerCollider;Collider[] heldColliders;Rigidbody lastPushed;float nextPush;
 void Awake(){playerCollider=GetComponent<CharacterController>();}
 public bool TryUse(){
  if(Held){Drop();return true;}
  if(!view||!Physics.Raycast(view.transform.position,view.transform.forward,out var hit,reach,~((1<<28)|(1<<29)|(1<<26)),QueryTriggerInteraction.Ignore))return false;
  var prop=hit.collider.GetComponentInParent<PhysicsProp05>();if(!prop||!prop.canCarry)return false;var body=prop.GetComponent<Rigidbody>();if(body.mass>4)return false;
  Held=body;Held.WakeUp();Held.useGravity=false;heldColliders=Held.GetComponentsInChildren<Collider>();if(playerCollider)foreach(var c in heldColliders)Physics.IgnoreCollision(c,playerCollider,true);return true;
 }
 public void Drop(){if(!Held)return;Held.useGravity=true;Held.WakeUp();if(playerCollider&&heldColliders!=null)foreach(var c in heldColliders)if(c)Physics.IgnoreCollision(c,playerCollider,false);Held=null;heldColliders=null;}
 void FixedUpdate(){
  if(!Held||!view)return;Vector3 target=view.transform.position+view.transform.forward*.95f-view.transform.up*.16f;
  if(Physics.SphereCast(view.transform.position,.10f,(target-view.transform.position).normalized,out var hit,1.0f,~((1<<26)|(1<<28)|(1<<29)),QueryTriggerInteraction.Ignore)&&hit.rigidbody!=Held)target=hit.point+hit.normal*.13f;
  Vector3 error=target-Held.worldCenterOfMass;Held.AddForce(Vector3.ClampMagnitude(error*65-Held.linearVelocity*12,65),ForceMode.Acceleration);
  if(error.magnitude>2)Drop();
 }
 void OnControllerColliderHit(ControllerColliderHit hit){var body=hit.collider.attachedRigidbody;if(!body||body.isKinematic||body==Held||hit.normal.y>.55f||body.mass>45)return;if(body==lastPushed&&Time.time<nextPush)return;var controller=playerCollider as CharacterController;Vector3 direction=new Vector3(hit.moveDirection.x,0,hit.moveDirection.z).normalized;float speed=controller?new Vector2(controller.velocity.x,controller.velocity.z).magnitude:1;float along=Vector3.Dot(body.linearVelocity,direction);float change=Mathf.Clamp(Mathf.Min(1.1f,Mathf.Max(.5f,speed*.7f))-along,0,.28f);if(change<=0)return;body.WakeUp();Vector3 point=hit.point;point.y=Mathf.Min(point.y,body.worldCenterOfMass.y+.10f);body.AddForceAtPosition(direction*Mathf.Min(5.5f,body.mass*change),point,ForceMode.Impulse);lastPushed=body;nextPush=Time.time+.06f;}
 void OnDisable(){Drop();}
}
