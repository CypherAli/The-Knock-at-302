using UnityEngine;
using System.Text.RegularExpressions;
using System;
public class Game06ViewPolicy:MonoBehaviour {
 static Game06ViewPolicy instance;AlleyGame game;float[] distances=new float[32];Light bounce;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("HanoiMap06")||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("HanoiMap07")||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("HanoiMap08")||Array.IndexOf(Environment.GetCommandLineArgs(),"--game09-candidate")>=0)Install();}
 public static void Install(){if(instance)return;new GameObject("Map06 view and lighting policy").AddComponent<Game06ViewPolicy>();}
 void Awake(){
  instance=this;game=FindAnyObjectByType<AlleyGame>();if(!game)return;bool enhanced=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("HanoiMap07")||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("HanoiMap08");
  foreach(var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   if(r.name.StartsWith("Tree04_")||r.name.StartsWith("Shrub04_")||r.name.StartsWith("WindCloth04"))r.gameObject.layer=18;
   if(r is SkinnedMeshRenderer)continue;if(r.gameObject.layer==27)continue;var door=r.GetComponentInParent<ApartmentDoor>();if(door){var dm=Regex.Match(door.roomNumber,@"\d{3}");if(dm.Success)r.gameObject.layer=8+Mathf.Clamp(int.Parse(dm.Value)/100-1,0,7);}var m=Regex.Match(r.name,@"(?:B2_|Kitchen06_)(\d{3})__|InteriorDoor05_\w+_(\d{3})|DoorLeaf_(\d{3})");
   if(m.Success){string value=m.Groups[1].Success?m.Groups[1].Value:m.Groups[2].Success?m.Groups[2].Value:m.Groups[3].Value;r.gameObject.layer=8+Mathf.Clamp(int.Parse(value)/100-1,0,7);}
  }
  foreach(var p in FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))p.enabled=false;
  foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))if(l!=game.flashlight)l.shadows=LightShadows.None;
  game.flashlight.shadows=LightShadows.Hard;game.flashlight.shadowCustomResolution=512;game.flashlight.intensity=enhanced?2.7f:2;game.flashlight.cullingMask&=~((1<<26)|(1<<28)|(1<<29)|(1<<30));
  QualitySettings.pixelLightCount=2;QualitySettings.shadowDistance=20;QualitySettings.shadowResolution=ShadowResolution.Medium;QualitySettings.antiAliasing=2;
  var refl=FindAnyObjectByType<ReflectionManager05>();if(refl){refl.maxPlanesPerFrame=2;refl.mirrorResolution=enhanced?1024:640;refl.glassResolution=256;}
  var actor=game.GetComponentInChildren<GuardCharacter01>();if(!game.useAnimationSteps&&actor&&!actor.GetComponent<GuardMotion09>())actor.gameObject.AddComponent<GuardMotion09>();
  game.walkSpeed=2.25f;game.runSpeed=4.1f;game.acceleration=enhanced?14:10;game.viewForwardOffset=.14f;
  for(int i=8;i<16;i++)distances[i]=55;
  if(!enhanced){var b=new GameObject("Single mirror flashlight bounce");bounce=b.AddComponent<Light>();bounce.type=LightType.Spot;bounce.range=5;bounce.spotAngle=45;bounce.innerSpotAngle=25;bounce.color=game.flashlight.color;bounce.shadows=LightShadows.None;bounce.enabled=false;}
  Camera.onPreCull+=Prepare;
 }
 public static void Prepare(Camera camera){if(!instance||!camera||camera.name.StartsWith("Pooled"))return;bool main=camera==instance.game.view.GetComponent<Camera>();if(!main&&!camera.name.StartsWith("CCTV "))return;if(main&&instance.game.guard&&instance.game.guard.InTerminal){if(!instance.game.guard.DeskMode){camera.cullingMask=0;return;}camera.cullingMask=~((1<<26)|(1<<28)|(1<<29)|(1<<30));}var p=camera.transform.position;int floors=0;for(int i=8;i<16;i++)floors|=1<<i;
  bool inside=p.x>-27&&p.x<-5&&p.z>21&&p.z<45&&p.y>=0&&p.y<28;int mask=camera.cullingMask|floors;if(inside){int floor=Mathf.Clamp(Mathf.FloorToInt((p.y-.14f)/3.35f),0,7);mask&=~floors;mask|=1<<(8+floor);}
  bool security=camera.name.StartsWith("CCTV ");if(security&&!inside)mask&=~floors;instance.distances[18]=security?20:50;camera.cullingMask=mask;camera.layerCullDistances=instance.distances;camera.farClipPlane=security?42:100;
 }
 void LateUpdate(){if(!game||!bounce)return;bounce.enabled=false;if(!game.flashlight.enabled||game.guard&&game.guard.InTerminal)return;var cam=game.view;
  if(Physics.Raycast(cam.position,cam.forward,out var hit,5,~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore)){var mirror=hit.collider.GetComponent<ReflectiveSurface05>();if(mirror&&!mirror.glass){var n=mirror.PlaneNormal(cam.GetComponent<Camera>());var dir=Vector3.Reflect(cam.forward,n);bounce.transform.SetPositionAndRotation(hit.point+n*.035f,Quaternion.LookRotation(dir));bounce.intensity=game.flashlight.intensity*.55f/Mathf.Max(1,hit.distance);bounce.enabled=true;}}
 }
 void OnDestroy(){Camera.onPreCull-=Prepare;if(bounce)Destroy(bounce.gameObject);if(instance==this)instance=null;}
}

