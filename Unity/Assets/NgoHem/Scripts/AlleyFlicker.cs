using UnityEngine;
public class AlleyFlicker:MonoBehaviour
{
    public bool repaired;
    Light lamp;float baseline;
    void Start(){lamp=GetComponent<Light>();baseline=lamp.intensity;}
    void Update(){float noise=Mathf.PerlinNoise(Time.time*14,7);lamp.intensity=baseline*(repaired?1:noise<.31f?.025f:.78f+noise*.3f);}
}
