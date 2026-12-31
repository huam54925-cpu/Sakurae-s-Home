Shader "Pink/Travel Drift" {
 Properties { _Petal ("Petal",Color)=(1,.72,.78,.84) _Kind ("Kind",Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent+2" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _Petal; float _Kind;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float alpha:TEXCOORD1;};
   V vert(float3 position:POSITION,float2 uv:TEXCOORD0,float4 seed:TEXCOORD1){
    V o;float t=_Time.y;float a=seed.x*31.4+t*(.65+seed.w);
    float2 q=uv*2-1;
    float2 d=float2(q.x*cos(a)-q.y*sin(a),q.x*sin(a)+q.y*cos(a));
    float f=frac(seed.y+t*(.027+.063*seed.z));
    position.xy+=float2(.5-seed.x+.085*sin(a*.7),.5-f);
    position.xy+=d*(.002+.006*seed.w)*(_Kind==3?1.54:1);
    o.pos=TransformObjectToHClip(position);o.uv=q;
    o.alpha=saturate(min(f,1-f)*12)*(.41+.59*seed.z);return o;
   }
   half4 frag(V i):SV_Target {
    float2 p=i.uv;
    float r=length(p);
    float edge=1-smoothstep(.18,.82,r);
    if(_Kind==0)edge=1-smoothstep(.75,.94,length(p*float2(1.45,1))+.28*saturate(p.y*2)*(1-saturate(abs(p.x)*5)));
    if(_Kind==3)edge=1-smoothstep(.52,.65,r-.28*cos(5*atan2(p.y,p.x)));
    if(_Kind==4)edge=1-smoothstep(.37,.7,r);
    return half4(_Petal.rgb,_Petal.a*i.alpha*edge);
   }
   ENDHLSL
  }
 }
}
