Shader "Pink/HomeScreen" {
    Properties {
        _Mode("Device",Float)=0
        _Age("Animation age",Float)=0
        _Wallpaper("Lock screen",2D)="white"{}
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Wallpaper);
            SAMPLER(sampler_Wallpaper);
            CBUFFER_START(UnityPerMaterial)
                float _Mode;
                float _Age;
            CBUFFER_END
            struct Input {float3 p:POSITION;float2 uv:TEXCOORD0;};
            struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            Output vert(Input v){
                Output o;o.pos=TransformObjectToHClip(v.p);o.uv=v.uv;return o;
            }
            float maskShape(float distanceToEdge){
                float width=max(.001,fwidth(distanceToEdge)*.57);
                return 1-smoothstep(-width,width,distanceToEdge);
            }
            float disk(float2 p,float radius){return maskShape(length(p)-radius);}
            float rect(float2 p,float2 extent){
                float2 d=abs(p)-extent;
                return maskShape(max(d.x,d.y));
            }
            float cloud(float2 p){
                return maskShape(min(length(p*float2(.74,1))-.092,
                    min(length(p+float2(.129,.024))-.059,length(p+float2(-.111,.029))-.057)));
            }
            half3 hop(float2 uv,float t){
                float2 p=uv*float2(2,1);
                half3 sky=lerp(half3(1,.78,.78),half3(.38,.69,.94),p.y);
                float k=(t-1)*1.45;
                float rise=4*frac(k)*(1-frac(k));
                float2 q=p-float2(.66,.338+.34*rise);
                for(int i=0;i<4;i++){
                    float x=frac((i-k)*.25)*2.44+.05;
                    sky=lerp(sky,half3(.99,.98,.96),cloud(p-float2(x,.17)));
                    float2 reward=abs(p-float2(x+.305,.663));
                    sky=lerp(sky,half3(1,.83,.24),maskShape(reward.x+.76*reward.y-.067)*step(.67,x+.305));
                }
                // A tiny rabbit led by its springing ears.
                float2 f=float2(abs(q.x),q.y);
                float ears=disk((f-float2(.057,.133))*float2(1,.37),.043);
                sky=lerp(sky,half3(.99,.93,.87),max(ears,disk(q,.13)));
                sky=lerp(sky,half3(.38,.23,.32),disk(f-float2(.053,.02),.017));
                sky=lerp(sky,half3(.99,.44,.57),disk(f-float2(.086,-.024),.023));
                sky=lerp(sky,half3(.31,.28,.52),rect(p-float2(1,.932),float2(.87,.035)));
                sky=lerp(sky,half3(1,.85,.38),rect(p-float2(1,.932),float2(.85,.018))*step(p.x,.15+1.7*saturate(t*.112)));
                half3 lockImage=SAMPLE_TEXTURE2D(_Wallpaper,sampler_Wallpaper,float2(1-uv.y,uv.x)).rgb;
                return lerp(lockImage,sky,smoothstep(.61,1.04,t)*smoothstep(0,.42,9.69-t));
            }
            half3 paint(float2 uv,float t){
                float2 p=uv*float2(1.78,1);
                half3 bg=half3(.24,.21,.35);
                bg=lerp(bg,half3(.45,.39,.54),rect(p-float2(.89,.947),float2(.89,.053)));
                for(int i=0;i<4;i++)bg=lerp(bg,half3(1,.56+.11*i,.69+.07*i),disk(p-float2(.095,.74-.145*i),.042));
                float2 q=p-float2(.956,.453);
                half3 scene=lerp(half3(1,.9,.79),half3(.49,.81,.91),saturate(q.y*2.2));
                scene=lerp(scene,half3(.34,.67,.64),maskShape(q.y-.018-.05*sin(q.x*11)));
                scene=lerp(scene,half3(.43,.76,.85),maskShape(q.y+.056))+.022*sin(155*q.y);
                scene=lerp(scene,half3(1,.94,.77),disk(q-float2(.38,.205),.083));
                float progress=saturate((t-.66)/7.77);
                float angle=progress*6.283185;
                float2 center=float2(-.107,-.013);
                float2 brush=center;
                for(int j=0;j<5;j++){
                    float a=j*1.256637;
                    float2 axis=float2(cos(a),sin(a));
                    float weight=saturate(progress*5-j);
                    float2 d=q-center-axis*(.145*weight);
                    float2 ellipse=float2(dot(d,axis)*.73,dot(d,float2(axis.y,-axis.x)));
                    scene=lerp(scene,half3(1,.69,.8),disk(ellipse,.105*weight)*step(.01,weight));
                    brush=lerp(brush,center+axis*sin(weight*3.14159)*.25,step(.01,weight));
                }
                scene=lerp(scene,half3(1,.85,.32),disk(q-center,.069));
                scene=lerp(scene,half3(1,.98,.96),disk(q-brush,.032));
                return lerp(bg,scene,rect(q,float2(.651,.368)));
            }
            // A matching pair of illustrated tickets on the drawing board.
            half3 ticket(float2 uv,float t) {
                float2 p=uv*float2(1.78,1);
                half3 bg=lerp(half3(.24,.21,.35),half3(.47,.38,.58),step(.905,p.y));
                for(int k=0;k<4;k++)bg=lerp(bg,half3(1,.55+.12*k,.68+.08*k),disk(p-float2(.087,.75-.15*k),.04));
                float2 q=p-float2(.971,.47);
                q.y+=q.y<0?.209:-.209;
                float2 b=q-float2(.427,0);
                float paper=rect(q,float2(.698,.183))*(1-disk(float2(b.x,abs(q.y)-.18),.042));
                half3 ink=half3(.37,.22,.40);
                half3 card=half3(1,.944,.81);
                float home=step(8.5,_Mode);
                half3 sky=lerp(half3(.45,.81,.94),half3(.35,.32,.66),home);
                sky=lerp(sky,half3(1,.67,.58),saturate(.39-q.y*3));
                sky=lerp(sky,half3(1,.93,.57),disk(q-float2(.208,.074),.053));
                sky=lerp(sky,half3(.27,.61,.63),maskShape(q.y+.025-.041*sin(q.x*12)));
                sky=lerp(sky,half3(.265,.50,.73)+.029*sin(186*q.y+2*t),maskShape(q.y+.066));
                float2 h=q+float2(.31,.031);
                sky=lerp(sky,half3(1,.88,.77),rect(h,float2(.121,.082))*home);
                sky=lerp(sky,half3(.84,.32,.41),maskShape(max(.055-h.y,abs(h.x)*.61+h.y-.153))*home);
                sky=lerp(sky,half3(1,.71,.16),rect(h+float2(.012,.01),float2(.047,.04))*home);
                card=lerp(card,sky,rect(q+float2(.133,0),float2(.52,.15)));
                card=lerp(card,ink,rect(float2(b.x,frac(b.y*18)-.5),float2(.006,.27)));
                float2 s=b-float2(.135,0);
                float stamp=fmod(_Mode-6,3);
                float scallop=cos(5*atan2(s.x,s.y+.00001));
                float radius=lerp(.084+.018*scallop,.068+.033*scallop,step(1.5,stamp));
                card=lerp(card,half3(.92,.27,.44),disk(s,radius)*step(.5,stamp));
                card=lerp(card,half3(1,.82,.31),disk(s,.039)*step(.5,stamp));
                return lerp(bg,card,paper);
            }
            half4 frag(Output i):SV_Target {
                float2 uv=i.uv;
                if(_Mode>5.5)return half4(ticket(uv,_Age),1);
                if(_Mode>4.5)return half4(hop(uv,1.1+fmod(_Age,7.85)),1);
                if(_Mode>3.5)return half4(paint(uv,_Age),1);
                if(_Mode<.5)return half4(hop(uv,_Age),1);
                if(_Mode<1.5)return half4(paint(uv,_Age),1);
                if(_Mode<2.5){
                    float2 key=frac(uv*float2(13,5))-.5;
                    return half4(lerp(half3(.59,.34,.45),half3(1,.85,.85),rect(key,float2(.39,.38))),1);
                }
                // The line, row and wave curves match HomeMotion.Nib().
                float x=(uv.x-.5)*.126/.104+.5;
                float z=(uv.y-.5)*.072;
                float row=clamp(floor((.023-z)/.015+.5),0,3);
                float wave=sin(81*x)*.0025+sin(131*x)*.0011;
                float reveal=saturate(((_Age-1)*.48-row)/.79);
                float edge=abs(.023-row*.015+wave-z);
                clip(min(min(x,reveal-x),.00076-edge));
                return half4(.42,.29,.42,1);
            }
            ENDHLSL
        }
    }
}
