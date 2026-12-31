Shader "Pink/Apartment" {
 Properties {
    _MainTex ("Surface",2D)="white" {}
    _Color ("Base",Color)=(1,1,1,1)
    _Blush ("Pink wash",Float)=.3
    _Mask ("Foliage",Float)=0
    _Day ("Window",Float)=0
 }
 SubShader {Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1"}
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
 #include "LakePalette.hlsl"
 #include "EveningLight.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 half4 _Color;half _Blush,_Mask,_Day;float _PinkClear,_PinkMap;
 half4 _PinkLight;half3 _PinkTint;
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD3;float2 uv:TEXCOORD0;half3 light:TEXCOORD1;float2 depth:TEXCOORD2;};
 V vert(appdata_full v){
    V o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.uv=v.texcoord.xy;
    half3 n=TransformObjectToWorldNormal(v.normal);
    float3 world=TransformObjectToWorld(v.vertex.xyz);o.world=world;
    half ndl=saturate(.5+.5*dot(n,_PinkLight.xyz));
    half sky=saturate(.5+.5*dot(n,half3(.2,.76,-.61)));
    half3 lit=half3(.62,.54,.61)+half3(.32,.28,.235)*ndl+half3(.22,.212,.188)*sky;
    if(_PinkLight.w>0)lit*=lerp(half3(1,1,1),_PinkTint,.70)*(.54+.46*_PinkLight.w);
    lit+=pinkDisplayBounce(world,n);
    o.depth=float2(o.pos.w,world.y);o.light=lit;return o;
 }
 // Paint138 uses the original exterior window cards in the kitchen and lounge.
 // Draw the soft landscape on those cards only. Glass droplets stay fixed to
 // the pane while the clouds, trees and distant flakes sit behind it.
 half paneFlakes(float2 uv,float t,float scale){
    float2 q=uv*scale+float2(-.2,.74)*t;
    float seed=mistNoise(floor(q));
    float2 delta=frac(q)-.5+.26*float2(sin(seed*30+.8*t),cos(seed*37));
    return (1-smoothstep(.012,.088,length(delta)))*smoothstep(.46,.82,seed);
 }
 half3 outsideView(float2 uv,float3 world){
    float t=_PinkSeasonTime;
    float3 gaze=normalize(world-_WorldSpaceCameraPos);
    float2 view=uv+.13*float2(gaze.x+gaze.z,gaze.y);
    float x=view.x+.27*(world.x+world.z);
    float y=view.y;
    half3 sky=lerp(mistTone(),zenithTone(),smoothstep(.18,1.17,y));
    float veil=sin(5*x+.078*t)+.75*cos(17*y+5*x+.075*t)+.44*sin(34*y-11*x-.19*t);
    sky=lerp(sky,half3(.997,.954,.952),.58*smoothstep(.68,1.73,veil)*(1-_PinkWeather.z));
    float ridge=.38+.097*sin(x*4.8)+.029*sin(x*13.8);
    half3 hills=lerp(mistTone(),half3(.382,.53,.703),.43);
    sky=lerp(sky,hills,1-smoothstep(ridge-.026,ridge+.026,y));
    half3 leaves=seasonalTone(half3(.988,.692,.761),half3(.497,.755,.535),half3(.921,.51,.237),half3(.828,.901,.956));
    half3 shade=seasonalTone(half3(.755,.537,.662),half3(.29,.56,.469),half3(.758,.341,.208),half3(.569,.699,.828));
    float sway=x+.003*sin(t*1.22+x*4);
    float crown=.26+.116*sin(sway*6.9)+.044*sin(sway*19.8)+.017*cos(57*sway);
    float leafEdge=crown-y+.016*sin(116*sway+28*y);
    half3 trees=lerp(leaves,shade,smoothstep(.04,.22,leafEdge));
    trees=lerp(trees,mistTone(),.18+.43*_PinkWeather.w);
    trees*=1-.49*_PinkWeather.z;
    sky=lerp(sky,trees,smoothstep(-.014,.014,leafEdge));
    if(_PinkWeather.y>.005){
        half flakes=.81*paneFlakes(view,t,12)+.62*paneFlakes(view+float2(.11,.8),t*.89,19);
        sky=lerp(sky,half3(1,1,1),saturate(flakes*_PinkWeather.y));
    }
    if(_PinkWeather.x>.005){
        float2 cell=uv*float2(40,4);
        float seed=mistNoise(floor(cell));
        float age=frac(.23*t+seed*8);
        float life=smoothstep(.015,.17,age)*(1-smoothstep(.8,.98,age));
        float2 d=frac(cell)-float2(.22+.56*seed,.8-.69*age*age);
        d.x+=.058*sin(seed*27+uv.y*64);
        float drop=length(d*float2(1,7));
        half streak=1-smoothstep(.009,.054,abs(d.x));
        half bead=1-smoothstep(.036,.158,drop);
        half highlight=bead*saturate(d.y*77+.35);
        sky+=_PinkWeather.x*life*step(.41,seed)*(.31*highlight-.123*bead+.13*streak*smoothstep(.0,.06,d.y)*(1-smoothstep(.68,.95,frac(cell.y))));
    }
    return sky;
 }
 half4 frag(V i):SV_Target{
    if(_PinkMap>.5)clip(1.95-i.depth.y);
    else if(i.depth.y>.05)clip(i.depth.x-_PinkClear);
    if(_Day>.5)return half4(outsideView(i.uv,i.world),1);
    half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    if(_Mask>.5)clip(c.a-.42);
    half3 base=c.rgb*_Color.rgb;
    half lum=dot(base,half3(.299,.587,.114));
    half3 rose=lerp(half3(.15,.066,.125),half3(1.23,.88,1),lum);
    half3 color=lerp(base,rose,_Blush)*i.light;
    color+=half3(.068,.044,.049);
    return half4(color*pinkShade(i.world),1);
 }
 ENDHLSL
 }
 }
}
