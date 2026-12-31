Shader "Pink/Park Day" {
 Properties {
   [MainTexture] _BaseMap("Artwork",2D)="white"{}
   [MainColor] _BaseColor("Spring",Color)=(1,1,1,1)
   _Cull("Cull",Float)=2
 }
 SubShader {
   Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
   Pass {
     Tags{"LightMode"="UniversalForward"}
     HLSLPROGRAM
     #pragma target 3.0
     #pragma vertex vert
     #pragma fragment frag
     #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
     #pragma multi_compile_fragment _ _SHADOWS_SOFT
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
     TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
     CBUFFER_START(UnityPerMaterial)
       half4 _BaseColor;
     CBUFFER_END
     float4 _PinkWeather;
     struct V { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; float2 uv:TEXCOORD2; };
     V vert(float3 pos:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0){
        V o;
        o.world=TransformObjectToWorld(pos);
        o.clip=TransformWorldToHClip(o.world);
        o.normal=TransformObjectToWorldNormal(normal);
        o.uv=uv;
        return o;
     }
     half4 frag(V i):SV_Target {
        Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
        half3 n=normalize(i.normal);
        half lit=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
        half3 sky=lerp(half3(.63,.55,.63),half3(.83,.84,.87),saturate(.5+.5*n.y));
        half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
        half3 paint=base*(sky+.16*lit+.045*saturate(sun.color));
        paint*=1-.08*_PinkWeather.x;
        paint=lerp(paint,paint*half3(.61,.63,.77),_PinkWeather.z);
        return half4(paint,1);
     }
     ENDHLSL
   }
   UsePass "Universal Render Pipeline/Simple Lit/ShadowCaster"
   UsePass "Universal Render Pipeline/Simple Lit/DepthOnly"
 }
}