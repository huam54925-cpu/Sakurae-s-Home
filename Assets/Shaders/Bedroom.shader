Shader "Pink/Bedroom" {
 Properties {
    _MainTex ("Paint",2D)="white" {}
    _Color ("Base",Color)=(1,1,1,1)
    _Cutout ("Foliage",Float)=0
    _Glow ("Glow",Float)=0
    _Prop ("Foreground prop",Float)=0
 }
 SubShader {Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1"}
 Pass {
 Cull Off
 AlphaToMask On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #define PINK_ROOM_RECEIVER
 #include "RoomURP.hlsl"
 #include "EveningLight.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 half4 _Color;half _Glow,_Cutout,_Prop;float _PinkClear,_PinkMap;
 half4 _PinkLight;half3 _PinkTint;float4 _PinkReadingLamp;
 struct Out {float4 pos:SV_POSITION;float3 world:TEXCOORD3;float2 uv:TEXCOORD0;half3 shade:TEXCOORD1;float2 depth:TEXCOORD2;};
 Out vert(appdata_full v){
    Out o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.uv=v.texcoord.xy;
    half3 n=TransformObjectToWorldNormal(v.normal);
    float3 world=TransformObjectToWorld(v.vertex.xyz);o.world=world;
    half3 dir=_PinkLight.w>0?_PinkLight.xyz:half3(-.3,.6,.72);
    half ndl=saturate(.5+.5*dot(n,dir));
    half window=saturate(.47+.53*dot(n,half3(.39,.44,-.80)));
    half3 lit=half3(.57,.53,.63)+half3(.32,.29,.255)*ndl+half3(.22,.211,.18)*window;
    half3 warm=half3(.25,.141,.084);
    float3 toBulb=world-float3(.45,1.33,-3.02);
    float3 toBed=world-float3(1.22,.88,-2.89);
    lit+=warm*(1/(1+dot(toBulb,toBulb)*2)+1/(1+dot(toBed,toBed)*2));
    lit*=v.color.r;
    lit=lerp(lit,half3(1.26,1.19,1.16),_Glow);
    if(_PinkLight.w>0)lit*=lerp(half3(1,1,1),_PinkTint,.74)*(.56+.44*_PinkLight.w);
    float3 delta=world-_PinkReadingLamp.xyz;
    lit+=half3(.84,.49,.22)*(_PinkReadingLamp.w/(1+dot(delta,delta)*7));
    lit+=pinkDisplayBounce(world,n);
    o.depth=float2(o.pos.w,world.y);o.shade=lit;return o;
 }
 half4 frag(Out i):SV_Target {
    if(_PinkMap>.5)clip(1.95-i.depth.y);
    else if(_Prop>.5 || i.depth.y>.05)clip(i.depth.x-_PinkClear);
    half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    half a=1;
    if(_Cutout>.5){
        a=saturate((c.a-.42)/max(fwidth(c.a),.04)+.5);
        clip(a-.01);
    }
    if(_Glow>.85)c.rgb=lerp(half3(1,.93,.96),c.rgb,.73624);
    return half4(c.rgb*_Color.rgb*i.shade*lerp(pinkShade(i.world),1,_Glow),a);
 }
 ENDHLSL
 }
 }
}
