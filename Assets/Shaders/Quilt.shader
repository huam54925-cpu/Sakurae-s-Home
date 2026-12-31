Shader "Pink/Quilt" {
    Properties {
        [PerRendererData] _QuiltBreath ("Raised chest", Float)=0
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+8" "RenderType"="Opaque"}
        Pass {
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "RoomURP.hlsl"
            float4 _PinkLight;
            half3 _PinkTint;
            float _QuiltBreath;
            struct Varying {
                float4 pos:SV_POSITION;
                half3 normal:TEXCOORD0;
                float2 uv:TEXCOORD1;
                float3 world:TEXCOORD2;
            };
            Varying vert(appdata_full v){
                Varying o;
                float2 offset=(v.vertex.xz-float2(.29,-.08))*float2(2.45,2.65);
                float w=saturate(1-dot(offset,offset));
                v.vertex.y+=w*w*_QuiltBreath;
                o.world=TransformObjectToWorld(v.vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.uv=v.texcoord.xy;
                return o;
            }
            half4 frag(Varying i):SV_Target{
                float2 cloth=i.uv*float2(1.52,1.33);
                float2 d=min(i.uv,1-i.uv)*float2(1.52,1.33);
                float edge=min(d.x,d.y);
                float aa=clamp(fwidth(edge),.001,.013);
                float2 tiles=float2(cloth.x+cloth.y,cloth.x-cloth.y)*4.1;
                float2 diamond=abs(frac(tiles+.5)-.5);
                float seam=min(diamond.x,diamond.y);
                float stitch=1-smoothstep(.005,.016+aa*4.1,seam);
                float puff=smoothstep(0,.31,seam);
                half3 color=lerp(half3(.894,.561,.680),half3(1,.757,.826),.43+.57*puff);
                color=lerp(color,half3(1,.90,.844),.47*stitch);
                // Alternating clusters of five ivory petals at the seam crossings.
                float2 bud=frac(tiles*.5+.5)-.5;
                float r=length(bud);
                float h=atan2(bud.y,bud.x+.00001);
                float blossom=1-smoothstep(.048,.054+aa*2,r-.012*cos(5*h));
                color=lerp(color,half3(1,.965,.904),blossom);
                color=lerp(color,half3(.996,.696,.41),1-smoothstep(.011,.019+aa,r));
                // Turned-down cuff, rose piping and a running stitch on the hem.
                float cuff=1-smoothstep(.13-aa,.13+aa,1.52-cloth.x);
                color=lerp(color,half3(1,.882,.879),cuff);
                color*=1-.108*(1-smoothstep(.004,.013+aa,abs(1.385-cloth.x)));
                color=lerp(half3(.867,.434,.574),color,smoothstep(.012-aa,.023+aa,edge));
                float trim=1-smoothstep(.001,.002+aa,abs(edge-.035));
                float dash=1-smoothstep(.21,.32+aa*17,abs(frac((cloth.x+cloth.y)*45)-.5));
                color=lerp(color,half3(.85,.39,.55),.84*trim*dash);
                half3 N=normalize(i.normal);
                half diff=saturate(.55+.50*dot(N,_PinkLight.xyz));
                half rim=1-saturate(dot(N,GetWorldSpaceNormalizeViewDir(i.world)));
                color*=lerp(half3(.71,.64,.73),half3(1.065,1.03,1),diff);
                color+=half3(.084,.062,.055)*rim*rim;
                return half4(color*lerp(half3(1,1,1),_PinkTint,.56)*(.65+.35*_PinkLight.w),1);
            }
            ENDHLSL
        }
    }
}
