Shader "Pink/Household Item" {
    Properties {
        _MainTex("Paint",2D)="white" {}
        [PerRendererData] _TouchPosRadius ("Contact point",Vector)=(0,0,0,0)
        [PerRendererData] _TouchNormal ("Contact normal",Vector)=(0,0,0,0)
        [PerRendererData] _TouchDrag ("Surface slip",Vector)=(0,0,0,0)
        [PerRendererData] _TouchState ("Contact pressure",Vector)=(0,0,0,0)
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+3"}
        Pass {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "EveningLight.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            half4 _PinkLight;
            half3 _PinkTint;
            float _PinkMap;
            float4 _TouchPosRadius,_TouchNormal,_TouchDrag,_TouchState;
            struct In { float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0; };
            struct Out {float4 p:SV_POSITION;half3 n:TEXCOORD1;float2 uv:TEXCOORD0;float3 world:TEXCOORD2;half pressure:TEXCOORD3;};
            Out vert(In v){
                Out o;o.world=TransformObjectToWorld(v.p.xyz);
                o.uv=v.uv;o.n=TransformObjectToWorldNormal(v.n);o.pressure=0;
                // The wearable blanket shares this atlas with the shelves.
                // Only that renderer receives a textile contact block.
                if(_TouchState.z==7 && _TouchState.x>0){
                    float3 q=(o.world-_TouchPosRadius.xyz)*_TouchPosRadius.w;
                    float falloff=saturate(1-dot(q,q));
                    o.pressure=falloff*falloff*_TouchState.x;
                    o.world+=o.pressure*_TouchState.w*(_TouchDrag.xyz*.62-_TouchNormal.xyz);
                    float3 gradient=q-o.n*dot(q,o.n);
                    o.n-=gradient*(falloff*_TouchState.x*.35);
                }
                o.p=TransformWorldToHClip(o.world);
                return o;
            }
            half4 frag(Out i):SV_Target {
                half4 color=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                clip(color.a-.36);
                half3 n=normalize(i.n);
                half3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                half diff=saturate(.48+.55*dot(n,_PinkLight.xyz));
                half rim=pow(1-saturate(dot(eye,n)),3);
                half shine=pow(saturate(dot(n,normalize(_PinkLight.xyz+eye))),24);
                color.rgb*=lerp(half3(.72,.65,.73),half3(1.07,1.036,1),diff);
                color.rgb+=half3(1,.8,.75)*(.045*rim+.096*shine+.014);
                color.rgb*=1-.10*i.pressure;
                half3 light=lerp(half3(1,1,1),_PinkTint,.52)*(.62+.38*_PinkLight.w);
                return half4(color.rgb*(light+pinkIndoorBounce(i.world,n)),1);
            }
            ENDHLSL
        }
    }
}
