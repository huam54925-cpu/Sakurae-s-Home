Shader "Pink/Travel Backdrop" {
 Properties { _MainTex ("Photograph",2D)="white"{} }
 SubShader {
  Tags { "Queue"="Background" "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass {
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   V vert(float3 position:POSITION,float2 uv:TEXCOORD0){
    V o;o.pos=TransformObjectToHClip(position);o.uv=TRANSFORM_TEX(uv,_MainTex);return o;
   }
   half4 frag(V i):SV_Target{return half4(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb,1);}
   ENDHLSL
  }
 }
}
