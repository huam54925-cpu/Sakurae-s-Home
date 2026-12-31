#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct appdata_full {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float4 texcoord:TEXCOORD0;
    half4 color:COLOR;
};
struct appdata_base {
    float4 vertex:POSITION;
    float2 texcoord:TEXCOORD0;
};
#if defined(PINK_ROOM_RECEIVER)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
half pinkShade(float3 world){
    half s=MainLightRealtimeShadow(TransformWorldToShadowCoord(world));
    return lerp(1.0h,s,.65h*(1.0h-GetMainLightShadowFade(world)));
}
#endif
