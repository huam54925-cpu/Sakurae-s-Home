Shader "Pink/Blanket" {
 Properties { _Color ("Felt",Color)=(1,.68,.79,1) }
 SubShader {Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Opaque"}
 Pass{
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "RoomURP.hlsl"
 float4 _PinkLight;
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base v){V o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.uv=v.texcoord;return o;}
 half4 frag(V i):SV_Target{
    float2 p=(i.uv-.5)*2;
    float2 q=abs(p)*float2(1.12,.645);
    float2 v=q-float2(.84,.39);
    float d=length(max(v,0))+min(max(v.x,v.y),0)-.21;
    float path=atan2(p.y,p.x);
    float edge=d-.017*cos(path*48);
    clip(.02-edge);
    half3 c=lerp(half3(.82,.375,.54),half3(1,.812,.836),smoothstep(-.01,.07,-d));
    c=lerp(c,half3(1,.944,.866),1-smoothstep(.006,.012,abs(d+.039)));
    c=lerp(c,half3(.95,.52,.67),.44*(1-smoothstep(.002,.006,abs(d+.082)))*step(.15,sin(path*104)));
    float2 f=q-float2(.81,.31);
    float flower=length(f)-.057-.011*cos(5*atan2(f.y,f.x));
    c=lerp(c,half3(1,.96,.9),1-smoothstep(0,.006,flower));
    c=lerp(c,half3(.99,.59,.26),1-smoothstep(.016,.022,length(f)));
    c*=.82+.18*smoothstep(0,.48,length(p*float2(.55,1)));
    return half4(c*(.68+.32*_PinkLight.w),1);
 }
 ENDHLSL
 }
 }
}
