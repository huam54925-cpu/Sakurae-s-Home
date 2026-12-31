Shader "Pink/PomContact" {
    Properties { _Touch ("Contact", Vector) = (0,0,0,1) _Press ("Force", Float) = 0 }
    SubShader {
        Pass {
            ZWrite Off ZTest LEqual Cull Back
            Offset -1,-1
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Touch;
            float _Press;
            struct Sample {float4 pos:SV_POSITION; float3 relative:TEXCOORD0;};
            Sample vert(float4 pos:POSITION){
                Sample o;
                o.pos=UnityObjectToClipPos(pos);
                o.relative=(mul(unity_ObjectToWorld,pos).xyz-_Touch.xyz)*_Touch.w;
                return o;
            }
            fixed4 frag(Sample i):SV_Target{
                // A small contact shadow follows the real eroded cheek / sleeve surface.
                float d=dot(i.relative,i.relative);
                half rim=1-smoothstep(.28,2.28,d);
                half core=1-smoothstep(.12,1.43,d);
                return half4(lerp(half3(.98,.42,.43),half3(.46,.20,.29),core),_Press*(.25*rim+.26*core));
            }
            ENDCG
        }
    }
}
