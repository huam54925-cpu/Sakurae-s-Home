Shader "Pink/Sunroom360" {
 Properties { _MainTex ("Front lighting", 2D) = "white" {} }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1"}
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #define PINK_ROOM_RECEIVER
 #include "RoomURP.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 half4 _PinkLight;
 half3 _PinkTint;
 float _PinkFree,_PinkClear,_PinkMap;
 struct Out {float4 pos:SV_POSITION;float3 world:TEXCOORD3; float3 clip:TEXCOORD0;half4 paint:COLOR;float2 nearInfo:TEXCOORD1;};
 Out vert(appdata_full v) {
    Out o;o.pos=TransformObjectToHClip(v.vertex.xyz);
    float3 p=TransformObjectToWorld(v.vertex.xyz);o.world=p;
    float d=4.4-p.z, h=p.y-1.36;
    float2 t=normalize(float2(4.4,0.79));
    o.clip=float3(-p.x/0.504,(d*t.y+h*t.x)/0.72,d*t.x-h*t.y);
    float3 n=TransformObjectToWorldNormal(v.normal);
    half3 dir=_PinkLight.w>0?_PinkLight.xyz:half3(-.35,.6,.72);
    float amount=saturate(dot(n,dir)*.39+.58);
    float window=saturate(dot(n,float3(-.59,.528,-.61))*.5+.5);
    half3 tint=half3(.72,.632,.61)+half3(.235,.239,.254)*amount+half3(.18,.171,.168)*window;
    o.paint=half4(v.color.rgb*lerp(tint,half3(1.12,1.10,1.04),v.color.a),1);
    o.nearInfo=float2(o.pos.w,p.y);
    return o;
 }
 half4 frag(Out i):SV_Target {
    if(_PinkMap>.5)clip(1.95-i.nearInfo.y);
    if(_PinkFree>.5 && i.nearInfo.y>.026)clip(i.nearInfo.x-_PinkClear);
    half3 col=i.paint.rgb;
    if(_PinkFree<.5)col=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,0.5+i.clip.xy/max(0.0001,i.clip.z)).rgb;
    if(_PinkLight.w>0)col*=lerp(half3(1,1,1),_PinkTint,.62)*(.63+.37*_PinkLight.w);
    return half4(col*pinkShade(i.world),1);
 }
 ENDHLSL
 }
 }
}