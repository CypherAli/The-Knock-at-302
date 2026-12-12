using UnityEngine;
public class ReflectiveSurface05:MonoBehaviour {
 public Renderer surface;public bool glass;public float maxDistance=14;
 public Vector3 PlaneNormal(Camera camera){var b=surface.bounds;var s=b.size;Vector3 n=s.x<s.y&&s.x<s.z?Vector3.right:s.y<s.z?Vector3.up:Vector3.forward;return Vector3.Dot(camera.transform.position-b.center,n)>=0?n:-n;}
 public Vector3 PlanePoint(Vector3 normal){var b=surface.bounds;return b.center+Vector3.Scale(b.extents,normal);}
 void OnEnable(){ReflectionManager05.Register(this);}void OnDisable(){ReflectionManager05.Unregister(this);}
}
