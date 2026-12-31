Shader "Pink/Lake Shore" {
 Properties {
    _Drift ("Floating wildlife", Float) = 0
    [HideInInspector] _ShoreZone ("Shore zone", Float) = 0
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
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
 CBUFFER_START(UnityPerMaterial)
 float _Drift,_ShoreZone;
 CBUFFER_END
 half4 _PinkLight;
 half3 _PinkTint;
 float _PinkClear, _PinkMap;
 struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 paint:TEXCOORD1; float depth:TEXCOORD2; half flatness:TEXCOORD3; };
 half3 shoreTint(float3 p,half3 n,half3 color){
    // The supplied GLB has baked swatches. Only the vegetation batches use
    // these colours to distinguish leaves from trunks and wildlife.
    half powder=smoothstep(.11,.85,n.y);
    if(_ShoreZone>.5 && _ShoreZone<1.5){
        bool foliage=(color.r>.91 && color.g<.835) || color.g>color.r+.055;
        if(foliage){
            half green=step(color.r,color.g);
            half group=.5+.5*sin(.98*p.x+.55*p.z);
            half accent=saturate(.15+.56*group+.25*green+.20*(color.g-.63));
            half3 summer=lerp(half3(.24,.565,.39),half3(.71,.86,.45),accent);
            half3 autumn=lerp(half3(.85,.20,.13),half3(1,.835,.24),accent);
            half3 winter=lerp(half3(.385,.51,.564),half3(.81,.893,.95),.37+.42*n.y+.16*accent);
            color=seasonalTone(color,summer,autumn,winter);
            powder=smoothstep(-.27,.56,n.y);
        }else powder*=.59;
    }else if(_ShoreZone>2.5 && _ShoreZone<3.5){
        // Cooler on the distant layers, snow caps first along the ridgeline.
        half band=saturate((length(p.xz)-17)*.066);
        half3 summer=lerp(half3(.25,.608,.54),half3(.558,.658,.82),band);
        half3 autumn=lerp(half3(.8,.454,.328),half3(.61,.562,.683),band);
        color=seasonalTone(color,summer,autumn,half3(.492,.648,.743)+.115*band);
        powder=smoothstep(.03,.76,p.y-.27*band+.4*n.y);
    }else if(_ShoreZone>3.5){
        // Keep the cabin's sheltered interior dry.
        powder*=smoothstep(2.38,2.94,p.y);
    }else if(_ShoreZone>1.5){
        // Snow collects around the edges of the boards and near the railings.
        float edge=p.z<-2.56?abs(p.x):max(abs(p.x)-2.18,abs(p.z)-1.68);
        powder*=lerp(.18,.88,smoothstep(.23,1.06,edge+.12*sin(p.z*4)));
    }
    powder*=1-step(.5,_Drift);
    half3 ice=lerp(half3(.75,.822,.925),half3(1,1,.997),saturate(.55+.48*n.y));
    color=lerp(color,ice,powder*_PinkSeason.w);
    return color*(1-.095*_PinkWeather.x);
 }
 V vert(appdata_full v){
    V o;
    float3 p=TransformObjectToWorld(v.vertex.xyz);
    if(_Drift>.5){
        float t=_Time.y;
        p+=float3(.94*sin(.21*t),.022*sin(1.67*t+p.x*2.4),.45*sin(.34*t));
    }
    o.pos=TransformWorldToHClip(p);
    o.depth=o.pos.w;
    o.world=p;
    half3 n=TransformObjectToWorldNormal(v.normal);
    half lit=saturate(.51+.49*dot(n,_PinkLight.xyz));
    half up=saturate(.5+.5*n.y);
    half3 light=half3(.62,.56,.66)+half3(.32,.31,.25)*lit+half3(.18,.20,.16)*up;
    o.flatness=saturate(n.y);
    half3 color=light*shoreTint(p,n,v.color.rgb)+half3(.05,.036,.039);
    // A little reflected warmth under the railing and haze on the far hills.
    color*=lerp(half3(.86,.79,.84),half3(1,1,1),smoothstep(-1.45,.1,p.y));
    float distanceToEye=distance(p,_WorldSpaceCameraPos);
    half mist=smoothstep(5,35,distanceToEye)*.60;
    mist+=_PinkWeather.w*smoothstep(2,26,distanceToEye)*.39;
    color=lerp(color,mistTone(),saturate(mist));
    if(_PinkLight.w>0)color*=lerp(half3(1,1,1),_PinkTint,.56)*(.58+.42*_PinkLight.w);
    // Alpha is an emissive mask for the gateway lanterns. All baked scenery
    // has opaque vertex colours, so the mask cannot affect the shore palette.
    half lamp=(1-v.color.a)*(.24+.76*_PinkWeather.z);
    color=lerp(color,half3(1,.79,.39)+.16*v.color.rgb,lamp);
    o.paint=color;
    return o;
 }
 half4 frag(V i):SV_Target{
    if(_PinkMap>.5)clip(1.95-i.world.y);
    else if(i.world.y>.05)clip(i.depth-_PinkClear);
    half shade=1;
    if(i.world.y>-.12&&i.world.y<.1){
        shade=pinkShade(i.world);
        float x=abs(i.world.x),z=i.world.z;
        float rail=abs(z+2.37);
        if(x>1.01)shade*=.91h+.09h*smoothstep(0,.58,rail);
        if(z>1.1)shade*=1-.14*smoothstep(1.1,2.9,z);
    }
    if(_PinkWeather.x>.01 && _ShoreZone>1.5 && _ShoreZone<2.5 && i.flatness>.85){
        half gleam=.5+.5*sin(4*i.world.x+1.9*sin(5*i.world.z));
        half grazing=1-saturate(normalize(_WorldSpaceCameraPos-i.world).y);
        i.paint=lerp(i.paint,mistTone(),.36*gleam*grazing*_PinkWeather.x);
    }
    return half4(i.paint*shade,1);
 }
 ENDHLSL
 }
 }
}
