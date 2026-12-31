Shader "Pink/DayScreen" {
    Properties { _Film ("TV",2D)="white" {} _Color ("Tint", Color)=(1,1,1,1) _Programme ("Screen",Float)=0 }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "EveningLight.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Programme;
            CBUFFER_END
            TEXTURE2D(_Film); SAMPLER(sampler_Film);
            float4 _PinkLight;
            half4 _PinkWeather;
            struct A {float3 pos:POSITION;float3 norm:NORMAL;float2 uv:TEXCOORD0;};
            struct V {float4 pos:SV_POSITION;float3 n:TEXCOORD1;float2 uv:TEXCOORD0;float3 world:TEXCOORD2;};
            V vert(A v){
                V o;o.world=TransformObjectToWorld(v.pos);o.pos=TransformWorldToHClip(o.world);o.n=TransformObjectToWorldNormal(v.norm);o.uv=v.uv;return o;
            }
            float edge(float d){return 1-smoothstep(-.003,.003,d);}
            float cloud(float2 p){
                return edge(min(length(p)-.063,min(length(p+float2(.065,.019))-.045,length(p+float2(-.058,.02))-.042)));
            }
            half4 frag(V i):SV_Target {
                if(_Programme>1.5)return half4(SAMPLE_TEXTURE2D(_Film,sampler_Film,i.uv).rgb*.94,1);
                if(_Programme<.5){
                    float3 n=normalize(i.n);
                    half l=saturate(dot(n,_PinkLight.xyz)*.54+.54);
                    half3 light=(.68+l*.38)*lerp(half3(1,1,1),half3(.68,.73,.84),_PinkWeather.z);
                    return half4(_Color.rgb*(light+pinkIndoorBounce(i.world,n))+pow(l,26)*.085,1);
                }
                float t=_Time.y;
                float2 p=i.uv*float2(1.76,1);
                float glow=.5+.5*sin(.28*t);
                half3 sky=lerp(half3(1,.79,.62),half3(.22,.54,.82),p.y);
                sky=lerp(sky,half3(.95,.64,.74),.26*glow);
                // Warm sunset on the ferry channel. Keep the original film
                // untouched when the hardware video decoder is active.
                half dusk=_PinkScreenTint.w;
                float2 sun=float2(1.29+.075*sin(t*.067),.69-.128*dusk);
                float sunDist=length(p-sun);
                half3 horizon=lerp(half3(1,.65,.47),half3(.29,.28,.63),smoothstep(.36,1.0,p.y));
                sky=lerp(sky,horizon+.16*saturate(1-2.7*sunDist),dusk);
                sky=lerp(sky,half3(1,.97,.71),edge(sunDist-.118));
                for(int j=0;j<3;j++){
                    float x=frac(t*.018+j*.34)*2.27-.23;
                    sky=lerp(sky,half3(1,.94,.90),.89*cloud(p-float2(x,.77+.1*sin(j*4.25))));
                }
                float far=.39+.041*sin(p.x*14)+.079*cos(p.x*8);
                sky=lerp(sky,lerp(half3(.4,.48,.62),half3(.28,.22,.43),dusk),edge(p.y-far));
                float y=.337+.009*sin(25*p.x+2*t);
                half3 sea=lerp(half3(.11,.41,.59),half3(.4,.799,.78),saturate(3*p.y));
                half shimmer=pow(saturate(sin(p.y*135+3*sin(p.x*23+t)+2*t)),12);
                sea+=.17*shimmer;
                half reflection=saturate(1-abs(p.x-sun.x+.034*sin(p.y*82+t))*3.75);
                sea=lerp(sea,sea*half3(.98,.62,.87)+half3(.64,.28,.14)*reflection*(.49+shimmer),dusk);
                half3 col=lerp(sky,sea,edge(p.y-y));
                float2 q=p-float2(1.02+.47*sin(.24*t),.217+.014*sin(2*t));
                col=lerp(col,half3(.61,.2,.24),edge(max(abs(q.x)-.138-.61*q.y,abs(q.y)-.027)));
                col=lerp(col,half3(1,.985,.91),edge(max(abs(q.y-.148)-.108,abs(q.x)-.137+.49*q.y)));
                col=lerp(col,half3(.75,.26,.24),edge(max(abs(q.y-.139)-.126,abs(q.x)-.006)));
                return half4(col*.92,1);
            }
            ENDHLSL
        }
    }
}
