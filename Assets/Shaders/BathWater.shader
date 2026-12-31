Shader "Pink/BathWater" {
    Properties {
        _Color ("Tint",Color)=(1,1,1,1)
        _Bubble ("Bubble",Float)=1
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass {
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _Bubble;
            CBUFFER_END
            struct Varyings {
                float4 positionCS:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
            };
            Varyings vert(float3 p:POSITION,float3 n:NORMAL){
                Varyings o;
                o.world=TransformObjectToWorld(p);
                o.positionCS=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                return o;
            }
            half4 frag(Varyings i):SV_Target {
                float3 n=normalize(i.normal);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float3 h=normalize(v+float3(-.43,.74,-.18));
                float rim=1-saturate(dot(n,v));
                float glint=pow(saturate(dot(n,h)),55);
                float pearl=sin(10*rim+n.y*4+_Time.y);
                float mist=saturate(.46+.5*pearl);
                float3 rgb=lerp(_Color.rgb,float3(1,.81,.91),mist*.47);
                float opacity=.23+rim*rim*.75;
                if(_Bubble<.5){
                    float ripple=sin(i.world.y*132+_Time.y*19);
                    rgb=lerp(_Color.rgb,1,.19+.13*ripple);
                    opacity=.58+.24*rim+.077*ripple;
                }
                rgb=lerp(rgb,1,saturate(glint*2.5+rim*rim*.51));
                return half4(rgb,saturate(opacity+glint)*_Color.a);
            }
            ENDHLSL
        }
    }
}
