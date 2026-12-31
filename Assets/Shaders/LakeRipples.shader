Shader "Pink/Lake Ripples" {
 Properties {
    [HideInInspector] _WaveLeft ("Left stroke",Vector)=(0,0,0,0)
    [HideInInspector] _WaveRight ("Right stroke",Vector)=(0,0,0,0)
    [HideInInspector] _Wake ("Wake",Vector)=(0,0,0,0)
    [HideInInspector] _TapA ("Touch A",Vector)=(0,0,0,0)
    [HideInInspector] _TapB ("Touch B",Vector)=(0,0,0,0)
    [HideInInspector] _Bow ("Waterline",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100" }
 Pass {
 Cull Off
 ZWrite On
 Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "RoomURP.hlsl"
 #include "LakePalette.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _WaveLeft, _WaveRight, _Wake, _TapA, _TapB, _Bow;
 CBUFFER_END
 half4 _PinkLight;
 half3 _PinkTint;
 float4 _PinkGateLights;
 struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 color:TEXCOORD1; half crest:TEXCOORD2; };
 // xz origin, emission time and amplitude. A short travelling pulse with
 // trailing troughs keeps the undisturbed water level on either side.
 float pulse(float2 q,float4 source){
    float age=_Time.y-source.z;
    if(source.w<=0.0 || age>1.87 || age<0.0)return 0;
    float2 delta=q-source.xy;
    float d2=dot(delta,delta);
    if(d2>5.0)return 0;
    float dr=sqrt(d2)-.085-age*1.1;
    float fade=(1-smoothstep(.05,1.87,age))*(1-smoothstep(.064,.43,abs(dr)));
    return source.w*fade*cos(20*dr);
 }
 V vert(appdata_full v){
    V o;
    float3 p=TransformObjectToWorld(v.vertex.xyz);
    float t=_Time.y;
    float swell=sin(1.9*p.x+1.47*p.z+.65*t)+.74*cos(3.1*p.z-.67*t);
    float touch=pulse(p.xz,_TapA)+pulse(p.xz,_TapB);
    float stroke=pulse(p.xz,_WaveLeft)+pulse(p.xz,_WaveRight)+pulse(p.xz,_Wake);
    o.crest=stroke;
    p.y+=.019*swell+clamp(.032*(touch+stroke),-.049,.049);
    o.world=p;
    o.pos=TransformWorldToHClip(p);
    float range=distance(p,_WorldSpaceCameraPos);
    half3 shallow=seasonalTone(half3(.42,.766,.779),half3(.211,.677,.797),
                               half3(.53,.662,.677),half3(.405,.646,.807));
    shallow=lerp(shallow,half3(.37,.555,.656),_PinkWeather.w*.73);
    shallow=lerp(shallow,half3(.146,.241,.403),_PinkWeather.z);
    shallow+=half3(.048,.045,.05)*swell;
    o.color=lerp(shallow,mistTone(),.86*smoothstep(3,24,range));
    return o;
 }
 // Staggered drops have a moving bright edge followed by a fainter ring.
 // Keep them analytic, independent of the two touch slots and swim wake.
 half showerRing(float2 q,float t,half amount){
    float h=mistNoise(floor(q));
    float2 center=.32+.36*float2(frac(h*78),frac(h*31));
    float age=frac(t*(1.07+h*.58)+h*33);
    float d=length(frac(q)-center);
    float dr=d-age*.288;
    half rim=1-smoothstep(.002,.023,abs(dr));
    rim+=.51*(1-smoothstep(.003,.017,abs(dr+.069)));
    return rim*(1-age)*smoothstep(h-.12,h+.04,amount);
 }
 half lamplight(float2 p,float2 lightPos,half gloss){
    float r2=dot(p-lightPos,p-lightPos);
    return (1+gloss*2)/(1+9*r2);
 }
 half4 frag(V i):SV_Target{
    float3 p=i.world;
    float t=_Time.y;
    float2 q=p.xz;
    // Break the reflected light into short, tapering strokes.
    float a=sin(q.x*5.7+q.y*3.2+.94*t);
    float b=sin(q.y*19+1.9*a+.56*t);
    float c=sin(q.x*2.6-q.y*9.8-.74*t);
    float stripe=smoothstep(1.67,1.94,b+c);
    float range=distance(p,_WorldSpaceCameraPos);
    half3 color=i.color;
    float3 eye=_WorldSpaceCameraPos-p;
    half horizon=1-saturate(eye.y/max(.01,range));
    half3 bank=seasonalTone(half3(.97,.632,.704),half3(.36,.68,.476),
                            half3(.955,.537,.286),half3(.88,.919,.984));
    float depth=length(q);
    half reflected=smoothstep(7,17,depth+.29*b)*horizon;
    color=lerp(color,bank,.53*reflected*(1-.83*_PinkWeather.z)*(1-.62*_PinkWeather.w));
    half wave=abs(normalize(cross(ddx(p),ddy(p))).z);
    color+=half3(.38,.38,.31)*wave;
    float2 edge=abs(q-float2(0,-4.77))-float2(1.1,2.66);
    float dock=min(max(edge.x,edge.y),max(abs(q.x)-3.34,-q.y-2.58));
    color*=lerp(half3(.69,.71,.84),half3(1,1,1),smoothstep(-.25,1.15,dock));
    float2 wake=q-float2(-.7+.94*sin(.21*t),-10.26+.45*sin(.34*t));
    float r=length(wake*float2(.88,1));
    float ring=smoothstep(.73,.98,cos(14*r-t*3))*smoothstep(.38,.71,r)*(1-smoothstep(.8,1.82,r));
    color=lerp(color,half3(1,.978,.88),(.6*stripe+.45*ring)*(1-smoothstep(10,22,range))*(1-.61*_PinkWeather.w));
    if(_PinkWeather.x>.01 && range<14){
        float2 cell=q*1.53;
        half rainRings=showerRing(cell,_PinkSeasonTime,_PinkWeather.x);
        rainRings+=.71*showerRing(cell*1.24+float2(1.5,.3),_PinkSeasonTime+.36,_PinkWeather.x*.78);
        color+=half3(.38,.417,.425)*rainRings*(1-smoothstep(6,14,range))*smoothstep(.009,.27,_PinkWeather.x);
    }
    if(_PinkLight.w>0)color*=lerp(half3(1,1,1),_PinkTint,.52)*(.59+.41*_PinkLight.w);
    if(_PinkWeather.z>.01 && _PinkGateLights.y<-.5){
        // Intersect the reflected sightline with the height of the lanterns.
        float2 mirror=q-eye.xz*(2.66/max(.17,eye.y))+float2(.18*b,.44*c);
        half gloss=smoothstep(.15,1,b+.33*c);
        half lantern=lamplight(mirror,_PinkGateLights.xy,gloss)+lamplight(mirror,_PinkGateLights.zw,gloss);
        color+=half3(.47,.23,.072)*lantern*_PinkWeather.z;
    }
    // Analytic tap crests stay sharp even on the coarse far-water mesh.
    float rings=pulse(q,_TapA)+pulse(q,_TapB);
    float bow=length(q-_Bow.xy);
    float foam=_Bow.z*(1-smoothstep(.025,.111,abs(bow-.27+.031*a)));
    color=lerp(color,half3(.94,1.0,1.0),saturate(.42*foam+.73*max(0,i.crest+rings)));
    color*=1-.106*saturate(-i.crest-rings);
    float nearSwimmer=_Bow.z*(1-smoothstep(.72,1.46,bow));
    return half4(color,1-.34*nearSwimmer);
 }
 ENDHLSL
 }
 }
}
