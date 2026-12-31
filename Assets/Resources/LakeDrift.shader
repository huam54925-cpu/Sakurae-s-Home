Shader "Pink/Lake Drift" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+18" "DisableBatching"="True" }
  Pass {
   ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "../Shaders/RoomURP.hlsl"
   #include "../Shaders/LakePalette.hlsl"
   float _PinkMap, _ParkRoof;
   struct DriftSeed { float4 origin:POSITION; float2 corner:TEXCOORD0; half4 seed:COLOR; };
   struct V { float4 pos:SV_POSITION; half3 uvk:TEXCOORD0; half4 tint:TEXCOORD1; };
   V vert(DriftSeed v){
       V o;
       o.uvk=half3(v.corner,v.seed.x*3.0h);
       o.tint=0;
       o.pos=float4(2,2,2,1);
       if(_PinkMap>.5)return o;
       float kind=o.uvk.z;
       float t=_PinkSeasonTime;
       float4 rnd=v.seed;
       float a=rnd.y, b=rnd.z, c=rnd.w;
       float phase=6.28318*b;
       float breeze=.11+.08*sin(.56*t)+.04*cos(t*.18);
       float2 jitter=0;
       float2 size=0;
       float turn=0;
       float speed=0;
       float bounds=22;
       half4 tint=0;
       if(kind<.5 && a>_PinkWeather.x+.06){
           kind=1;
           o.uvk.z=1;
           a=1-a;
       }
       if(kind<.5){
           if(_PinkWeather.x<.005 || a>_PinkWeather.x+.06)return o;
           speed=7.8+3.0*b;
           jitter=float2(.64*t+breeze,-.21*t);
           size=float2(.004+.003*b,.085+.052*c);
           tint=half4(.78,.89,1,.34);
           tint.a*=smoothstep(a-.06,a+.04,_PinkWeather.x);
       }else if(kind<1.5){
           if(_PinkWeather.y<.005 || a>_PinkWeather.y+.08)return o;
           speed=.49+.56*c;
           jitter=float2(.23*t+.45*sin(.89*t+phase),-.13*t+.25*sin(.37*t+phase));
           size=(.012+.022*b).xx;
           tint=half4(.97,.995,1,.88);
           tint.a*=smoothstep(a-.08,a+.035,_PinkWeather.y);
       }else if(kind<2.5){
           float foliage=_PinkSeason.x+_PinkSeason.z;
           if(foliage<.001)return o;
           speed=.34+.4*c;
           jitter=float2(.21*t+.37*sin(1.63*t+phase)+breeze,.085*t+.41*sin(.93*t+phase));
           turn=phase+sin(1.8*t+phase)+t*(.39+1.34*c);
           size=float2(.019+.015*b,.026+.02*c);
           size.x*=.39+.61*abs(cos(t*(1.7+a)+phase));
           half3 blossom=lerp(half3(.99,.47,.67),half3(1,.87,.88),a);
           half3 maple=lerp(half3(.87,.25,.1),half3(1,.8,.14),a);
           tint=half4(lerp(blossom,maple,_PinkSeason.z),.94*foliage*(1-.63*_PinkWeather.x));
           size*=1+.41*_PinkSeason.z;
       }else{
           if(_PinkSeason.y<.001)return o;
           jitter=float2(.50*sin(.83*t+phase),.39*sin(1.13*t+phase));
           size=(.035+.065*b).xx;
           float glint=.48+.52*sin(phase+t*(1.6+1.43*c));
           tint=half4(1,.98,.46,_PinkSeason.y*(.14+.86*_PinkWeather.z)*(.27+.73*glint)*(1-_PinkWeather.x));
       }
       // Each particle retains its own world origin. Move the far edges of
       // the lattice with the lens, fading out before they wrap back around.
       float2 eye=_WorldSpaceCameraPos.xz;
       float2 delta=frac(v.origin.xz+(jitter-eye)/bounds+.5)-.5;
       float2 p=eye+delta*bounds;
       bool deck=(abs(p.x)<3.34 && p.y>-2.58 && p.y<2.8) ||
                 (abs(p.x)<1.1 && abs(p.y+4.77)<2.84);
       bool cabin=(p.x>-3.04 && p.x<.42 && p.y>2.81 && p.y<6.32);
       float ground=_ParkRoof>.5?0:(cabin?2.68:(deck?0:-1.57));
       float low=max(-1.58,_WorldSpaceCameraPos.y-6.0);
       float h=low+12*frac(v.origin.y-(speed*t+low)/12);
       if(kind>2.5)h=-.7+3.7*v.origin.y+.39*sin(t*1.68+phase);
       float3 center=float3(p.x,h,p.y);
       if(_ParkRoof>.5 && h<2.80 && abs(p.x)<2.04 && abs(p.y+6.50)<2.04)return o;
       float range=length(center-_WorldSpaceCameraPos);
       size*=1+.35*smoothstep(5,10,range);
       tint.a*=smoothstep(.8,2,range)*(1-smoothstep(.36,.5,length(delta)));
       tint.a*=smoothstep(ground,ground+.14,h)*(1-smoothstep(low+11,low+12,h));
       if(kind<2.5)tint.rgb*=1-_PinkWeather.z*.23;
       if(kind>2.5)tint.a*=1-smoothstep(7,11,range);
       o.tint=tint;
       float2 corner=v.corner*size;
       float3 east=UNITY_MATRIX_V[0].xyz;
       float3 up=UNITY_MATRIX_V[1].xyz;
       if(kind<.5){
           center+=east*corner.x+float3(-.114-breeze*.22,1,.034)*corner.y;
       }else{
           float s=sin(turn),cs=cos(turn);
           corner=mul(float2x2(cs,s,-s,cs),corner);
           center+=east*corner.x+up*corner.y;
       }
       o.pos=TransformWorldToHClip(center);
       return o;
   }
   half4 frag(V i):SV_Target{
       half2 uv=i.uvk.xy;
       half k=i.uvk.z;
       half4 tint=i.tint;
       half r2=dot(uv,uv);
       if(k<.5)tint.a*=saturate(1-abs(uv.x))*saturate(1-abs(uv.y));
       else if(k<1.5)tint.a*=1-smoothstep(.12,.95,r2);
       else if(k<2.5){
           half u=uv.x+.13*(1-uv.y*uv.y);
           half width=(1-uv.y*uv.y)*(.65+.25*uv.y);
           half border=width-abs(u);
           half alpha=smoothstep(-.09,.1,border);
           tint.a*=alpha;
           tint.rgb*=.85+.17*smoothstep(-.1,.12,u);
           tint.rgb+=half3(.14,.16,.095)*(1-smoothstep(.02,.075,abs(u)))*_PinkSeason.z;
       }else{
           half core=1-smoothstep(.008,.055,r2);
           tint.a*=saturate(core+.52*pow(saturate(1-r2),4));
           tint.rgb=lerp(tint.rgb,half3(1,1,.94),core);
       }
       return tint;
   }
   ENDHLSL
  }
 }
}
