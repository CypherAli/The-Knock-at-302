using UnityEngine;
[RequireComponent(typeof(Rigidbody))]
public class PhysicsProp05:MonoBehaviour {public bool canCarry=true;public float mass=.25f;void Awake(){var b=GetComponent<Rigidbody>();b.mass=mass;b.useGravity=true;b.interpolation=RigidbodyInterpolation.Interpolate;b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;b.maxDepenetrationVelocity=3;}}
