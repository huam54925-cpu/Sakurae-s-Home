Shader "Pink/Lake Sky" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+50" "DisableBatching"="True" }
 Pass {
 Cull Off ZWrite Off ZTest LEqual
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "RoomURP.hlsl"
 #include "LakePalette.hlsl"
 half4 _PinkLight;
 half3 _PinkTint;
 struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
 V vert(appdata_full v){
    V o;
    o.ray=v.vertex.xyz;
    o.pos=TransformWorldToHClip(_WorldSpaceCameraPos+o.ray);
    o.pos.z=UNITY_RAW_FAR_CLIP_VALUE*o.pos.w;
    return o;
 }
 half4 frag(V i):SV_Target{
    float3 ray=normalize(i.ray);
    half night=_PinkWeather.z;
    half veil=_PinkWeather.w;
    float t=_PinkSeasonTime;
    half3 color=lerp(mistTone(),zenithTone(),smoothstep(-.03,.67,ray.y));
    float2 q=ray.xz/max(.072,ray.y)+float2(.018*t,0);
    float cloud=.49*sin(1.76*q.x+sin(3.1*q.y))+.35*cos(3.45*q.y)+.21*sin(4*q.x+q.y);
    cloud+=.093*sin(q.x*9.6+sin(q.y*5.4)+q.y*7.2-.083*t);
    float cover=smoothstep(.26-.64*veil,.52-.45*veil,cloud)*smoothstep(.057,.23,ray.y);
    float sun=dot(ray,normalize(float3(-.16,.245,-1)));
    float moon=dot(ray,normalize(float3(.225,.216,-1)));
    color+=half3(.17,.135,.054)*smoothstep(.93,1,sun)*(1-night);
    color=lerp(color,half3(1,.985,.89),smoothstep(.9982,.9986,sun)*(1-night));
    if(night>.02){
        float2 stars=ray.xz/max(.12,.54+ray.y)*51;
        float rnd=mistNoise(floor(stars));
        float2 cell=frac(stars)-.24-.52*float2(rnd,frac(rnd*83));
        float star=(1-smoothstep(.009,.076,length(cell)))*step(.74,rnd)*smoothstep(.05,.30,ray.y);
        color+=night*(half3(.63,.665,.83)*star*(.76+.22*sin(t+rnd*28))+half3(.15,.187,.215)*smoothstep(.955,1,moon));
        color=lerp(color,half3(1,.982,.892),smoothstep(.9987,.99898,moon)*night);
    }
    half3 cloudTint=lerp(half3(1,.966,.935),half3(.69,.73,.81),veil);
    cloudTint=lerp(cloudTint,half3(.265,.308,.487),night);
    color=lerp(color,cloudTint,cover*(.81+.17*veil));
    if(_PinkLight.w>0)color*=lerp(half3(1,1,1),_PinkTint,.42)*(.68+.32*_PinkLight.w);
    return half4(color,1);
 }
 ENDHLSL
 }
 }
}
