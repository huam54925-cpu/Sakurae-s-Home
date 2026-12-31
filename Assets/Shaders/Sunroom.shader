Shader "Pink/Home" {
 Properties { _MainTex ("Baked daylight", 2D) = "white" {} }
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+1"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct Out {float4 pos:SV_POSITION; float3 clip:TEXCOORD0;};
 Out vert(float4 vertex:POSITION) {
    Out o; o.pos=UnityObjectToClipPos(vertex);
    float3 p=mul(unity_ObjectToWorld,vertex).xyz;
    float d=4.4-p.z, h=p.y-1.36;
    float2 t=normalize(float2(4.4,0.79));
    o.clip=float3(-p.x/0.504,(d*t.y+h*t.x)/0.72,d*t.x-h*t.y);
    return o;
 }
 fixed4 frag(Out i):SV_Target {
    return tex2D(_MainTex,0.5+i.clip.xy/max(0.0001,i.clip.z));
 }
 ENDCG
 }
 }
}