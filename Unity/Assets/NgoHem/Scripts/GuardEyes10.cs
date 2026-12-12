using System;
using UnityEngine;

[DefaultExecutionOrder(150)]
public class GuardEyes10 : MonoBehaviour
{
    GuardCharacter01 face;
    Renderer[] legacyEyes, irises;
    MaterialPropertyBlock block;
    Vector2 gaze, target;
    float nextGlance;
    static readonly int MainST = Shader.PropertyToID("_MainTex_ST");
    static readonly int BumpST = Shader.PropertyToID("_BumpMap_ST");
    public float Blink { get; private set; }

    void Awake()
    {
        face = GetComponent<GuardCharacter01>();
        var renderers = GetComponentsInChildren<Renderer>();
        irises = Array.FindAll(renderers, r => r.name.StartsWith("Guard12_EyeBall"));
        legacyEyes = irises.Length > 0 ? Array.Empty<Renderer>() :
            Array.FindAll(renderers, r => r.name.StartsWith("Guard10_Eye_") || r.name.StartsWith("Guard06_Eye_"));
        block = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        Blink = face ? face.BlinkWeight * .01f : 0;
        if (Time.time >= nextGlance)
        {
            target = new Vector2(Mathf.Sin(Time.time * 1.7f) * .018f, Mathf.Sin(Time.time * .83f) * .008f);
            nextGlance = Time.time + 1.4f + .8f * Mathf.Abs(Mathf.Sin(Time.time));
        }
        gaze = Vector2.Lerp(gaze, target, 1f - Mathf.Exp(-24f * Time.deltaTime));
        foreach (var eye in irises)
        {
            if (!eye.isVisible) continue;
            // Right iris UVs are mirrored. Both pupils move in the same world direction.
            float x = eye.name.EndsWith("_R") ? -gaze.x : gaze.x;
            var st = new Vector4(1, 1, x, gaze.y);
            eye.GetPropertyBlock(block);
            block.SetVector(MainST, st);
            block.SetVector(BumpST, st);
            eye.SetPropertyBlock(block);
        }
        foreach (var eye in legacyEyes)
        {
            if (!eye.isVisible) continue;
            eye.GetPropertyBlock(block);
            block.SetFloat("_Blink", Blink);
            block.SetVector("_Gaze", new Vector4(gaze.x * .3f, 0, 0, 0));
            eye.SetPropertyBlock(block);
        }
    }
}
