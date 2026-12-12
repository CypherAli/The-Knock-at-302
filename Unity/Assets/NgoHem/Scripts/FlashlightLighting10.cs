using UnityEngine;
// One real spotlight plus one bounded, wall-mounted-surface reflection light.
[DefaultExecutionOrder(200)]public class FlashlightLighting10:MonoBehaviour {
 AlleyGame game;GuardMotion10 motion;GuardMotion09 stableMotion;Light reflected;ReflectiveSurface05[] surfaces;
 public bool HasBounce=>reflected&&reflected.enabled;public float BounceIntensity=>reflected?reflected.intensity:0;
 void Awake(){game=GetComponent<AlleyGame>();motion=game.GetComponentInChildren<GuardMotion10>();stableMotion=game.GetComponentInChildren<GuardMotion09>();surfaces=FindObjectsByType<ReflectiveSurface05>();game.flashlight.renderMode=LightRenderMode.ForcePixel;game.flashlight.intensity=2.7f;game.flashlight.range=14;game.flashlight.spotAngle=63;game.flashlight.innerSpotAngle=19;game.flashlight.color=new Color(1,.965f,.90f);game.flashlight.shadows=LightShadows.Hard;game.flashlight.shadowCustomResolution=512;game.flashlight.cullingMask&=~((1<<26)|(1<<28)|(1<<29)|(1<<30));var o=new GameObject("LGT_MirrorBounce10");o.transform.SetParent(transform,false);reflected=o.AddComponent<Light>();reflected.type=LightType.Spot;reflected.range=7;reflected.renderMode=LightRenderMode.ForcePixel;reflected.shadows=LightShadows.None;reflected.cullingMask=~((1<<26)|(1<<30));reflected.color=game.flashlight.color;reflected.enabled=false;}
 float focus=1;
 void LateUpdate(){if(!game)return;var origin=motion?motion.BeamOrigin:stableMotion?stableMotion.BeamOrigin:null;if(!origin)return;game.flashlight.transform.SetPositionAndRotation(origin.position,origin.rotation);reflected.enabled=false;if(!game.flashlight.enabled||game.guard&&game.guard.InTerminal)return;Vector3 p=origin.position,direction=origin.forward;ReflectiveSurface05 best=null;Vector3 normal=default,point=default;float nearest=6;
  float distance=Physics.Raycast(game.view.position,game.view.forward,out var hitNear,6,AlleyGame.InteractionMask,QueryTriggerInteraction.Ignore)?hitNear.distance:6;
  float target=Mathf.Lerp(.255f,.78f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.1f,5.8f,distance)));
  focus=Mathf.Lerp(focus,target,1-Mathf.Exp(-(target<focus?15:5)*Time.deltaTime));
  game.flashlight.intensity=game.TorchPower*focus;
  foreach(var s in surfaces){if(!s||!s.isActiveAndEnabled||!s.surface||!s.surface.enabled)continue;Vector3 n=s.PlaneNormal(game.view.GetComponent<Camera>()),surface=s.PlanePoint(n);float dot=Vector3.Dot(direction,n);if(dot>=-.01f)continue;float t=Vector3.Dot(surface-p,n)/dot;if(t<.03f||t>nearest)continue;Vector3 hit=p+direction*t;if((s.surface.bounds.ClosestPoint(hit)-hit).sqrMagnitude>.0016f)continue;
   if(Physics.Raycast(p,direction,out var obstacle,Mathf.Max(0,t-.10f),~((1<<26)|(1<<28)|(1<<29)|(1<<30)),QueryTriggerInteraction.Ignore)&&obstacle.collider.GetComponent<ReflectiveSurface05>()!=s)continue;
   best=s;nearest=t;normal=n;point=hit;
  }
  if(!best)return;Vector3 bounce=Vector3.Reflect(direction,normal);Vector3 virtualEmitter=p-2*normal*Vector3.Dot(p-point,normal);reflected.transform.SetPositionAndRotation(virtualEmitter,Quaternion.LookRotation(bounce));reflected.spotAngle=game.flashlight.spotAngle;reflected.innerSpotAngle=game.flashlight.innerSpotAngle;float reflectance=best.glass?Mathf.Lerp(.04f,.35f,Mathf.Pow(1-Mathf.Abs(Vector3.Dot(direction,normal)),5)):.82f;reflected.intensity=game.flashlight.intensity*reflectance*.45f;reflected.enabled=true;
 }
}
