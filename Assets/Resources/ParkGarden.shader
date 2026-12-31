Shader "Pink/Park Garden" {
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+30" }
  Pass {
   Cull Off
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "../Shaders/LakePalette.hlsl"
   struct V { float4 pos:SV_POSITION; half3 tint:TEXCOORD0; };
   V vert(float3 p:POSITION, half4 tint:COLOR, float2 extra:TEXCOORD0) {
       V o;
       // Shade and depth are baked into each facet. Only young stems sway.
       float3 w=TransformObjectToWorld(p);
       if(extra.y>0){
          float wind=sin(w.z*2+w.x*.9+_PinkSeasonTime*1.62);
          w.x+=extra.y*(.013+.010*_PinkWeather.x)*wind;
          w.y-=extra.y*.125*_PinkSeason.w;
       }
       o.pos=TransformWorldToHClip(w);
       half3 leaf=seasonalTone(half3(.48,.72,.615),half3(.34,.66,.52),half3(.898,.542,.281),half3(.693,.80,.875));
       half3 bloom=seasonalTone(half3(.995,.70,.797),half3(.62,.82,.51),half3(.921,.405,.282),half3(.907,.949,1));
       half3 violet=seasonalTone(half3(1,.628,.773),half3(.66,.646,.969),half3(1,.732,.291),half3(.95,.98,1));
       half3 ridge=seasonalTone(half3(.536,.693,.782),half3(.373,.675,.717),half3(.674,.541,.57),half3(.576,.709,.843));
       half3 tint3=leaf*tint.r+bloom*tint.g+violet*tint.b+ridge*tint.a;
       if(extra.x<0) tint3=-extra.x*seasonalTone(half3(1,.95,.835),half3(.991,.986,1),half3(1,.934,.707),half3(.974,.988,1));
       half haze=saturate(extra.x+_PinkWeather.w*.34*saturate(extra.x*4));
       tint3*=1-.145*_PinkWeather.w;
       tint3*=lerp(half3(1,1,1),half3(.54,.56,.75),_PinkWeather.z);
       o.tint=lerp(tint3,mistTone(),haze);
       return o;
   }
   half4 frag(V i):SV_Target { return half4(i.tint,1); }
   ENDHLSL
  }
 }
}
