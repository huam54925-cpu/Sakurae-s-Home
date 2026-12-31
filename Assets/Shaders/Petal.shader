Shader "Pink/Petal" {
 Properties { _MainTex ("Paint",2D)="white" {} _Color("Tint",Color)=(1,1,1,1)
 _Rough ("Roughness",2D)="gray" {} _Face ("Soft portrait light",Float)=0
 _Skin ("Warm skin",Range(0,1))=0
 _Outfit("Uniform",Float)=0 _Gloss("Sheen",Range(0,1))=0.15 }
 SubShader { Tags { "RenderType"="Opaque" }
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex, _Rough;
 fixed4 _Color; half _Gloss, _Outfit, _Skin, _Face;
 struct InputData { float4 vertex:POSITION; float3 normal:NORMAL; float2 texcoord:TEXCOORD0; float2 bind:TEXCOORD2; };
 struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 n:TEXCOORD1; float3 eye:TEXCOORD2; float2 bind:TEXCOORD3;};
 Out vert(InputData v){
    Out o; o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal); o.eye=WorldSpaceViewDir(v.vertex);
    o.uv=v.texcoord.xy;o.bind=v.bind; return o;
 }
 fixed4 frag(Out i):SV_Target {
    half3 n=normalize(i.n); half3 v=normalize(i.eye);
    half3 light=normalize(half3(-0.49,0.72,0.55));
    half dotL=dot(n,light);
    half wrap=saturate(0.52+dotL*.57);
    half3 shade=lerp(half3(.715,.634,.683),half3(1.025,.988,.974),wrap);
    half3 base=tex2D(_MainTex,i.uv).rgb*_Color.rgb;
    half skin=_Skin;
    if(_Outfit>0.5){
        float x=abs(i.bind.x), y=i.bind.y;
        // Tint small gaps between the islands of the body atlas, leaving the two original maps intact.
        float edge=lerp(1.361,1.337,smoothstep(.058,.144,x));
        float sleeve=smoothstep(.224,.227,x+max(0,1.276-y)*.46);
        half garment=step(.852,y)*step(y,edge)*(1-step(1.04,y)*sleeve);
        half boot=step(y,.143);
        half stocking=step(.143,y)*step(y,.62);
        half pink=saturate((base.b-base.g)*9.0);
        base=lerp(base,half3(1,.67,.806),garment*(1-pink));
        base=lerp(base,half3(.957,.58,.745),stocking*(1-pink));
        base=lerp(base,half3(.95,.33,.546),boot*(1-pink));
        base=lerp(base,half3(.989,.806,.862),step(abs(y-.856),.004)*step(x,.205));
        base=lerp(base,half3(1,.884,.823),step(y,1.22)*step(1.044,y)*sleeve*saturate(pink*2));
        half forearm=step(1.036,y)*sleeve*step(y,1.254);
        half exposed=max(max(step(.636,y)*step(y,.852),forearm),step(edge,y));
        skin=exposed*(1.0-smoothstep(.021,.087,base.b-base.g));
    }
    // Direct the warm key away from the camera. Soft peach bounce on the shadow side
    // and less specular makeup on skin, without changing eyes, clothes or room lighting.
    half key=smoothstep(-.64,.88,dot(n,normalize(half3(-.65,.62,.44))));
    half3 skinLit=lerp(half3(.754,.601,.555),half3(.999,.895,.827),key);
    half jaw=1-.087*smoothstep(.06,.64,-n.y);
    shade=lerp(shade,skinLit*jaw,skin);
    if(_Face>0.5){
        half x=clamp(i.bind.x*14,-1,1);
        half h=saturate((i.bind.y-1.404)*14.8);
        half3 soft=lerp(half3(.84,.692,.635),half3(.995,.888,.818),saturate(.30+.45*h-.30*x));
        shade=lerp(shade,soft,lerp(.99,.55,smoothstep(1.431,1.453,i.bind.y)));
    }
    half rim=pow(1-saturate(dot(n,v)),3)*saturate(dot(n,half3(-.68,.55,-.15)));
    half shine=pow(saturate(dot(n,normalize(v+light))),38)*_Gloss*(1.2-tex2D(_Rough,i.uv).r);
    if(_Face>0.5){rim=0;shine=0;}
    return fixed4(base*shade + half3(1,.855,.65)*rim*lerp(.17,.067,skin) + shine*half3(1,.89,.87)*lerp(1,.19,skin),1);
 }
 ENDCG
 }
 }
}