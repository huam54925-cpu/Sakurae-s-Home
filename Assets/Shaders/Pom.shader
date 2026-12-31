Shader "Pink/Pom" {
    Properties { [PerRendererData] _PomMood ("Pressure, squint, sway", Vector)=(0,0,0,0)
        [PerRendererData] _PomSurface ("Contact direction, strain",Vector)=(0,0,1,0)
        [PerRendererData] _PomFlow ("Surface slip",Vector)=(0,0,0,0)
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline"  "RenderType"="Opaque" "Queue"="Geometry+3" "DisableBatching"="True" }
        Pass {
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "RoomURP.hlsl"
            float4 _PomMood, _PomSurface, _PomFlow;
            half4 _PinkLight;
            half3 _PinkTint;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Vary { float4 pos:SV_POSITION; float3 local:TEXCOORD0; half3 tint:COLOR; };
            Vary vert(Input v){
                Vary o;
                // Tip bend follows the drag. Keep the roots anchored to the ball.
                float2 sway=_PomMood.zw+v.uv.y*_PomMood.wz;
                v.vertex.xy+=v.uv.x*sway;
                v.vertex.xyz*=1-.035*_PomMood.x*v.uv.x;
                o.local=v.vertex.xyz;
                float along=dot(v.vertex.xyz,_PomSurface.xyz);
                float3 axial=_PomSurface.xyz*along;
                float depth=clamp(1-_PomSurface.w,.62,1.05);
                // Compress normally while retaining the original ellipsoid
                // volume. The unsupported side stays round as contact rolls.
                v.vertex.xyz=axial*depth+(v.vertex.xyz-axial)*rsqrt(depth);
                float rubbed=smoothstep(-.36,.91,-along)*_PomMood.x;
                // Soft surface shear at the contact rim; long tips lag further.
                v.vertex.xyz-=_PomFlow.xyz*rubbed*(.044+.116*v.uv.x);
                v.vertex.xyz+=_PomSurface.xyz*rubbed*v.uv.x*.036;
                o.pos=TransformObjectToHClip(v.vertex.xyz);
                o.tint=v.color.rgb;
                return o;
            }
            float maskShape(float d,float aa){
                return saturate(.5-d/aa);
            }
            half4 frag(Vary i):SV_Target {
                half3 col=i.tint;
                float2 p=i.local.xy;
                float aa=max(.003,abs(ddx(p.x))+abs(ddy(p.y)));
                if(i.local.z<-.46){
                    float blink=_PomMood.y;
                    float push=_PomMood.x;
                    const half3 thread=half3(.29,.085,.184);
                    float2 q=float2(abs(p.x),p.y);
                    float blush=length((q-float2(.453,-.111))*float2(1,1.62));
                    col=lerp(col,half3(1,.29,.405),(.73+.21*push)*(1-smoothstep(.062,.149,blush)));
                    float2 eye=q-float2(.299,.061);
                    float iris=length(eye*float2(1,.79))-.095;
                    float curve=.032-4.1*eye.x*eye.x;
                    float arc=length(float2(max(0,abs(eye.x)-.090),eye.y-curve))-.031;
                    float eyeShape=lerp(iris,arc,blink);
                    col=lerp(col,thread,maskShape(eyeShape,aa));
                    float2 glint=float2(p.x-(p.x<0?-.299:.299),p.y-.061)-float2(-.022,.038);
                    col=lerp(col,half3(1,.999,.955),maskShape(length(glint)-.032,aa)*(1-blink));
                    float smileY=-.134-.02*push+4.45*min(q.x*q.x,.014);
                    float smile=length(float2(max(0,q.x-.111),p.y-smileY))-.024;
                    col=lerp(col,thread,maskShape(smile,aa));
                }
                if(_PinkLight.w>0)col*=lerp(half3(1,1,1),_PinkTint,.55)*(.69+.31*_PinkLight.w);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
