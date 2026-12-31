// Values supplied per renderer so that hidden outfits never inherit a previous contact.
#define LIL_CUSTOM_PROPERTIES float _HosierySheen; float _FabricKind; float _Garment; float4 _TouchPosRadius; float4 _TouchNormal; float4 _TouchDrag; float4 _TouchState; float4 _ClothMotion; float4 _ShyLeft; float4 _ShyRight; float4 _ShyUp; float4 _MealCentre; float4 _MealForward; float4 _MealUp;
#define LIL_FEATURE_NORMAL_1ST
#define LIL_FEATURE_BumpMap
#define LIL_FEATURE_SHADOW
#define LIL_FEATURE_ShadowColorTex
#define LIL_FEATURE_RIMLIGHT
#define LIL_FEATURE_OutlineTex
#define LIL_SRP_VERSION_MAJOR 17
#define LIL_SRP_VERSION_MINOR 6
#include "Packages/jp.lilxyzw.liltoon/Shader/Includes/lil_pipeline_urp.hlsl"
#include "Packages/jp.lilxyzw.liltoon/Shader/Includes/lil_common.hlsl"

// lilToon 2.4.1 calls the RGB conversion with scalar shadow strength in Gamma.
float lilSRGBToLinear(float v){return lilSRGBToLinear(float3(v,v,v)).r;}

// 0 mouth, 1 eye glints, 2 face, 3 skin, 4 fabric, 5 hair, 6 stocking.
// The touch radius is stored as its reciprocal in metres.
float pinkWeight(float3 p) {
    float3 q=(p-_TouchPosRadius.xyz)*_TouchPosRadius.w;
    float w=saturate(1-dot(q,q));
    return w*w;
}
float mealProfile(float3 p,out float3 gradient) {
    float3 q=p-_MealCentre.xyz;
    float3 xaxis=cross(_MealUp.xyz,_MealForward.xyz);
    float x=dot(q,xaxis)/.183;
    float y=dot(q,_MealUp.xyz)/.166;
    float z=dot(q,_MealForward.xyz);
    float inside=saturate(1-x*x-y*y);
    float gain=_MealCentre.w*smoothstep(.006,.053,z)*(1-smoothstep(.18,.23,z));
    gradient=(-4*inside*gain)*(x*xaxis/.183+y*_MealUp.xyz/.166);
    return inside*inside*gain;
}
bool followsTouch(){
    // Nearby cloth and the skin directly below it travel together.
    return _FabricKind==_TouchState.z ||
        ((_TouchState.z==3||_TouchState.z==4||_TouchState.z==6) &&
         (_FabricKind==3||_FabricKind==4||_FabricKind==6));
}
void pinkVertex(inout float3 p,float3 n){
    if(_MealCentre.w>0 && (_FabricKind==3||_FabricKind==4||_FabricKind==6)){
        float3 unused;
        p+=_MealForward.xyz*mealProfile(p,unused);
    }
    if(_FabricKind==4 && (_Garment==0||_Garment==5||_Garment==6) && _ClothMotion.w>0) {
        // Short panels share hip/thigh weights and have no separate skirt rig.
        float y=p.y-_ClothMotion.z;
        float hem=smoothstep(.78,.90,y)*(1-smoothstep(.91,1.065,y));
        p+=n*(hem*_ClothMotion.w*(.0016+.0013*sin(_ClothMotion.x+p.x*13+p.z*8)+.003*_ClothMotion.y));
    }
    if(_TouchState.x<=0 || !followsTouch())return;
    float f=pinkWeight(p)*_TouchState.x;
    if(_FabricKind==5) p+=f*(_TouchDrag.xyz*.008-_TouchNormal.xyz*.002);
    if(_FabricKind==3 || _FabricKind==6 || _FabricKind==4) {
        float depth=_TouchState.w>0 ? _TouchState.w : .003;
        float3 tangent=_TouchDrag.xyz-_TouchNormal.xyz*dot(_TouchNormal.xyz,_TouchDrag.xyz);
        p+=f*(tangent*(.51*depth)-_TouchNormal.xyz*depth);
    }
}
#define LIL_CUSTOM_VERTEX_WS pinkVertex(vertexInput.positionWS,vertexNormalInput.normalWS);
// The cloth atlas contains hand-cut alpha. A filtered footprint of roughly
// 2-3 texels suppresses small spikes without softening printed RGB details.
// Retain the standard coverage-preserving mips in the distance.
#if defined(LIL_PASS_FORWARD) && LIL_RENDER==1
void pinkEdge(inout float a,float2 uv){
    float2 footprint=fwidth(uv)*2048.0;
    float nearWeight=1-smoothstep(.7,2.8,max(footprint.x,footprint.y));
    if(_FabricKind==4){
        #if defined(LIL_OUTLINE)
            float soft=LIL_SAMPLE_2D_LOD(_OutlineTex,sampler_OutlineTex,uv,1.35).a;
        #else
            float soft=LIL_SAMPLE_2D_LOD(_MainTex,sampler_MainTex,uv,1.35).a;
        #endif
        a=lerp(a,soft,nearWeight*.72);
    }
}
#define BEFORE_ALPHAMASK pinkEdge(fd.col.a,fd.uvMain);
#endif
#if defined(LIL_PASS_FORWARD) && !defined(LIL_OUTLINE)
#include "EveningLight.hlsl"
void pinkNormal(inout float3 N,float3 p){
    if(_MealCentre.w>0 && (_FabricKind==3||_FabricKind==4||_FabricKind==6)){
        float3 gradient;
        mealProfile(p,gradient);
        N=normalize(N-gradient*dot(N,_MealForward.xyz));
    }
    if(_TouchState.x<=0 || !followsTouch() || _FabricKind==5)return;
    float3 q=(p-_TouchPosRadius.xyz)*_TouchPosRadius.w;
    float3 slope=q-N*dot(q,N);
    float t=saturate(1-dot(q,q));
    float3 ripple=0;
    if(_FabricKind==4) {
        float3 d=_TouchDrag.xyz;
        ripple=d*(.105*cos(dot(q,d)*16));
    }
    N=normalize(N+(_TouchState.x*t)*(ripple-slope*(_FabricKind==4?.41:.29)));
}
void pinkFinish(inout float3 col,float3 p,float2 uv,float3 N,float3 V,float3 L,float3 strand) {
    float w=(_FabricKind==_TouchState.z)?pinkWeight(p):0;
    float pressure=w*_TouchState.x;
    if(_FabricKind==2 && _ShyLeft.w>.001) {
        float3 a=p-_ShyLeft.xyz,b=p-_ShyRight.xyz;
        float dy=dot(a,_ShyUp.xyz);
        float soft=exp2(-min(dot(a,a),dot(b,b))*1300.0-dy*dy*3000.0);
        col=lerp(col,col*float3(1,.58,.65)+float3(.065,.008,.017),saturate(soft*_ShyLeft.w));
    }
    if(_FabricKind==5) {
        // Longitudinal highlights across the strand ribbons, softened at grazing angles.
        float3 H=normalize(V+L+float3(0,.001,0));
        float a=dot(strand,H)+.14*dot(N,H);
        float shine=exp2(-46*a*a)*saturate(dot(N,L)*.52+.48);
        col+=float3(1,.91,.86)*shine*.112*(1-pressure);
        col*=1-.095*pressure;
    } else if(_FabricKind==6) {
        // The base layer stretches around the bent leg. The glint follows
        // the view/light half vector and the knitted fibres in UV space.
        float3 H=normalize(V+L+float3(0,.001,0));
        float nh=saturate(dot(N,H));
        float facing=saturate(dot(N,V));
        float facingLight=saturate(.28+.72*dot(N,L));
        float across=dot(H,strand);
        float band=exp2(-17.0*across*across);
        float sparkle=pow(nh,42.0)*(.44+.56*band)+.34*pow(nh,9.0)*band;
        float sheen=pow(1-facing,2.9)*.38;
        float knit=sin(uv.y*3200)*(.5+.5*cos(uv.x*1700));
        col*=1-.065*pressure+.011*knit*(1-smoothstep(.00028,.00091,fwidth(uv.y)));
        col+=_HosierySheen*(1-.65*pressure)*facingLight*(sparkle+sheen)*float3(.91,.96,1);
    } else if(_FabricKind==4) {
        // Crossed warp/weft, faded before the thread frequency reaches Nyquist.
        float2 yarn=uv*770;
        float2 filt=1-smoothstep(.13,.48,fwidth(yarn));
        float2 waves=sin(yarn*6.2831853)*filt;
        float grazing=1-saturate(abs(dot(N,V)));
        float sheen=grazing*grazing*(.045+.028*saturate(dot(N,L)));
        col*=1+.012*(waves.x+waves.y)-.132*pressure;
        col+=float3(1,.83,.85)*sheen*(1-pressure);
    } else if(_FabricKind>=2) {
        col*=1-.057*pressure;
        col=lerp(col,col*float3(1,.84,.88)+float3(.05,.006,.003),w*_TouchState.y);
    }
    // Do not illuminate the transparent eye-glint pass twice.
    #if LIL_RENDER==1
        col+=pinkIndoorBounce(p,N)*(.16+.64*saturate(col));
    #endif
}
#define BEFORE_ANISOTROPY pinkNormal(fd.N,fd.positionWS);
#define BEFORE_FOG pinkFinish(fd.col.rgb,fd.positionWS,fd.uvMain,fd.N,fd.V,fd.L,fd.TBN[1]);
#endif
#if defined(LIL_PASS_FORWARD)
    #include "Packages/jp.lilxyzw.liltoon/Shader/Includes/lil_pass_forward.hlsl"
#else
    #include "Packages/jp.lilxyzw.liltoon/Shader/Includes/lil_pass_shadowcaster.hlsl"
#endif
