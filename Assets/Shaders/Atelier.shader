Shader "Pink/Atelier" {
 Properties {
    _MainTex("Yarn height",2D)="gray" {}
    _Surface("Surface group",Float)=0
    _Gloss("Gloss",Range(0,1))=0.05
 }
 SubShader { Tags {"RenderType"="Opaque"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_ST;
 half _Surface, _Gloss;
 float4 _PinkLight; half3 _PinkTint, _PinkHair;
 struct In {float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float2 sew:TEXCOORD1; fixed4 paint:COLOR;};
 struct Out {float4 p:SV_POSITION;half3 n:TEXCOORD0;float3 view:TEXCOORD1;float4 uv:TEXCOORD2;fixed4 paint:COLOR;};
 Out vert(In v){
    Out o;o.p=UnityObjectToClipPos(v.p);o.n=UnityObjectToWorldNormal(v.n);
    o.view=WorldSpaceViewDir(v.p);o.paint=v.paint;
    o.uv=float4(TRANSFORM_TEX(v.uv,_MainTex),v.sew);
    return o;
 }
 fixed4 frag(Out i):SV_Target {
    half3 n=normalize(i.n),v=normalize(i.view);
    half3 light=_PinkLight.w>0?_PinkLight.xyz:half3(-.35,.60,.72);
    half energy=_PinkLight.w>0?_PinkLight.w:1;
    half3 tint=_PinkLight.w>0?_PinkTint:1;
    half facing=saturate(abs(dot(n,v)));
    half fill=saturate(dot(n,light)*.5+.5);
    half key=smoothstep(.16,.94,fill);
    half3 shade=lerp(half3(.727,.619,.693),half3(1.083,1.039,1.02),key);
    half3 base=i.paint.rgb;
    half3 reflected=normalize(v+light+half3(0,.0001,0));
    half spec=pow(saturate(dot(n,reflected)),52)*_Gloss;
    half rim=pow(1-facing,3)*.087;
    if(_Surface==1 || _Surface==2){
        // Blush and lip colours come from the same continuously interpolated
        // portrait layer as the eyes, independent of UV padding or compression.
        half3 warm=lerp(half3(.812,.658,.626),half3(1.02,.99,.97),smoothstep(.12,.82,fill));
        shade=_Surface==1?lerp(warm,half3(1.00,.944,.922),.61):warm;
        rim*=.42;
    }else if(_Surface==3){
        base*=_PinkLight.w>0?_PinkHair:half3(1,1,1);
        shade=lerp(half3(.659,.554,.602),half3(.963,.943,.946),smoothstep(.105,.973,fill));
        half silk=smoothstep(.904,.963,dot(n,reflected));
        spec=.043*silk+.05*spec;
        rim=.056*(1-smoothstep(.12,.55,facing));
    }else if(_Surface==4){
        shade=lerp(half3(.91,.86,.89),half3(1,1,1),fill);
        rim=0;
    }else if(_Surface>=5){
        float yarn=tex2D(_MainTex,i.uv.xy).r;
        half edge=1-smoothstep(.025,.32,facing);
        shade+=.047*(1-facing);
        base*=1+(yarn-.524)*.35;
        if(_Surface==5){
            // UV2 stores millimetres to the nearest hem and panel seams.
            float mm=min(abs(i.uv.z),abs(i.uv.w));
            float aa=max(.22,fwidth(mm)*.55);
            float seam=1-smoothstep(.0,1.1+aa,mm);
            float stitch=1-smoothstep(.0,.30+aa,abs(mm-2.7));
            float dash=smoothstep(-.18,.18,sin(i.uv.y*47.0+i.uv.x*7));
            base*=1-half3(.19,.39,.29)*seam*saturate(1.25/aa);
            base+=half3(.043,.135,.091)*stitch*dash*saturate(.68/aa);
        }else if(_Surface==6){
            // Composite warm backing under yarn before depth testing.
            base=lerp(half3(.99,.76,.71),base,.53+.39*edge);
            spec+=.108*pow(saturate(dot(n,reflected)),14);
        }
    }
    half3 bounce=half3(1,.92,.89)*(spec+rim);
    half3 result=(base*shade+bounce)*tint*(.40+.60*energy);
    return fixed4(result,1);
 }
 ENDCG
 }
 }
}