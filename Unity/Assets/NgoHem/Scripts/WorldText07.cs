using UnityEngine;
// Depth-tested world labels; the built-in GUI font material can draw through walls.
[RequireComponent(typeof(TextMesh))]public class WorldText07:MonoBehaviour {
 TextMesh text;Renderer surface;MaterialPropertyBlock block;
 void Awake(){text=GetComponent<TextMesh>();text.characterSize*=.2f;surface=GetComponent<Renderer>();block=new MaterialPropertyBlock();Refresh(text.font);Font.textureRebuilt+=Refresh;}
 void Refresh(Font font){if(!text||!font||font!=text.font||!font.material)return;surface.GetPropertyBlock(block);block.SetTexture("_MainTex",font.material.mainTexture);surface.SetPropertyBlock(block);}
 void OnDestroy(){Font.textureRebuilt-=Refresh;}
}
