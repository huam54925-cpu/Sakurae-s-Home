Shader "Pink/YingHui" {
 Properties {
    _MainTex("Atelier paint",2D)="white" {}
    _Kind("Surface",Float)=0
    _Shade("Shade", Color)=(.81,.72,.75,1)
    _Gloss("Silk",Float)=.03
    _Rim("Edge",Float)=.028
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
 half4 _PinkLight; half3 _PinkTint, _PinkHair;
 half _Kind, _Gloss, _Rim;
 fixed4 _Shade;
 struct Input {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
 struct Out {float4 p:SV_POSITION;half3 n:TEXCOORD0;half3 view:TEXCOORD1;float2 uv:TEXCOORD2;};
 Out vert(Input v){
    Out o;o.p=UnityObjectToClipPos(v.p);o.n=UnityObjectToWorldNormal(v.n);
    o.view=WorldSpaceViewDir(v.p);o.uv=v.uv;
    return o;
 }
 fixed4 frag(Out i):SV_Target {
    half3 N=normalize(i.n),V=normalize(i.view);
    half3 L=_PinkLight.w>0 ? _PinkLight.xyz : half3(-.35,.60,.72);
    half facing=saturate(abs(dot(N,V)));
    half shading=smoothstep(-.72,.87,dot(N,L));
    half3 color=tex2D(_MainTex,i.uv).rgb;
    half3 shade=lerp(_Shade.rgb,half3(1.021,1.005,1),shading);
    half3 H=normalize(V+L+half3(.001,0,0));
    half shininess=saturate(dot(N,H));
    half gleam=pow(shininess,52)*_Gloss;
    half edge=pow(1-facing,3)*_Rim;
    if(_Kind==1){
        shade=lerp(half3(.973,.924,.928),shade,.43);
    }else if(_Kind==2){
        shade=lerp(half3(.945,.896,.91),half3(1.039,1.022,1.026),shading);
    }else if(_Kind==3){
        color*=_PinkLight.w>0?_PinkHair:half3(1,1,1);
        shade=lerp(_Shade.rgb,half3(.972,.956,.959),smoothstep(-.81,1,dot(N,L)));
        gleam=.045*smoothstep(.873,.958,shininess);
    }else if(_Kind==5){
        gleam+=pow(shininess,12)*.018;
    }else if(_Kind==6){
        gleam+=pow(shininess,14)*.086;
    }
    half3 tint=_PinkLight.w>0?_PinkTint:1;
    half intensity=_PinkLight.w>0?.40+.60*_PinkLight.w:1;
    return fixed4((color*shade+half3(1,.938,.891)*(gleam+edge))*tint*intensity,1);
 }
 ENDCG
 }
 }
}
