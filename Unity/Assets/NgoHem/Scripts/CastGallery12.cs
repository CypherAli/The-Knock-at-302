using UnityEngine;
public class CastGallery12:MonoBehaviour {
 public GameObject room;public AlleyGame game;public Transform viewingPoint;public bool IsOpen{get;private set;}Vector3 saved;Quaternion rotation;
 void Update(){if(Input.GetKeyDown(KeyCode.F5)&&game.HasStarted)Toggle();}
 public void Toggle(){if(game.guard.InTerminal)game.guard.LeaveTerminal();var cc=game.GetComponent<CharacterController>();cc.enabled=false;if(!IsOpen){saved=game.transform.position;rotation=game.transform.rotation;room.SetActive(true);game.transform.SetPositionAndRotation(viewingPoint.position,viewingPoint.rotation);IsOpen=true;game.Notify("Khu xem model / F5: quay về map · WASD để xem gần từng nhân vật",5);}else{game.transform.SetPositionAndRotation(saved,rotation);room.SetActive(false);IsOpen=false;}cc.enabled=true;game.ResetMovementView();Physics.SyncTransforms();}
}
