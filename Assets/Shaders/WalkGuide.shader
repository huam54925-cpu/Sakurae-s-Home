Shader "Pink/WalkGuide" {
 SubShader {Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10"}
 Pass {
    ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
    HLSLPROGRAM
    #pragma target 3.0
 #pragma vertex vert
    #pragma fragment frag
    #include "RoomURP.hlsl"
    struct In {float4 vertex:POSITION; half4 color:COLOR;};
    struct Out {float4 pos:SV_POSITION;half4 color:COLOR;};
    Out vert(In v){Out o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.color=v.color;return o;}
    half4 frag(Out i):SV_Target{return i.color;}
    ENDHLSL
 }
 }
}
