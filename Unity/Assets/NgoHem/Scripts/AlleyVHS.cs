using UnityEngine;
[RequireComponent(typeof(Camera))]
public class AlleyVHS:MonoBehaviour
{
    public Shader vhsShader;
    [Range(0,1)] public float tracking=1,grain=1;
    Material effect;
    void OnEnable(){var shader=vhsShader?vhsShader:Shader.Find("Hidden/NgoHem/VHS");if(shader)effect=new Material(shader);}
    void OnRenderImage(RenderTexture src,RenderTexture dst){if(effect){effect.SetFloat("_Clock",Time.time);effect.SetFloat("_Tracking",tracking);effect.SetFloat("_Grain",grain);Graphics.Blit(src,dst,effect);}else Graphics.Blit(src,dst);}
    void OnDisable(){if(effect)Destroy(effect);}
}
