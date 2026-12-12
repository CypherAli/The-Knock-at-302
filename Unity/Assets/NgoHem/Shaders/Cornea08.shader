Shader "NgoHem/Cornea08" {
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"} ZWrite Off
 CGPROGRAM
 #pragma surface surf StandardSpecular alpha:premul
 #pragma target 3.0
 struct Input{float2 uv_MainTex;};
 void surf(Input i,inout SurfaceOutputStandardSpecular o){o.Albedo=0;o.Specular=.028;o.Smoothness=.96;o.Alpha=.025;}
 ENDCG
 }Fallback Off
}
