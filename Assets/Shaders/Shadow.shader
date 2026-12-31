Shader "Pink/Contact" {
 Properties {_Color ("Shadow",Color)=(.26,.08,.07,.48)}
 SubShader {Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "RoomURP.hlsl"
 half4 _Color;
 struct Out {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
 Out vert(appdata_base v){ Out o;o.p=TransformObjectToHClip(v.vertex.xyz);o.uv=2*v.texcoord.xy-1;return o; }
 half4 frag(Out i):SV_Target{ half t=saturate(1-dot(i.uv,i.uv));return half4(_Color.rgb,t*t*_Color.a);}
 ENDHLSL
 }
 }
}