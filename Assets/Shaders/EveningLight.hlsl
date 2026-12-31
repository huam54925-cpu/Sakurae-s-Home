#ifndef PINK_EVENING_LIGHT
#define PINK_EVENING_LIGHT
// A large emitter wraps around the cheek and the edge of a sleeve. The
// bounded falloff keeps the opposite end of the room in moonlight.
float4 _PinkScreenPoint; // world position, inverse radius squared
half4 _PinkScreenTint;
float4 _PinkLampFill;
half pinkSoftDiffuse(float3 delta, half3 normalWS, float inverseRadiusSq) {
    float d2=dot(delta,delta);
    half facing=saturate(dot(normalWS,delta)*rsqrt(.014+d2));
    half edge=saturate(1-d2*inverseRadiusSq);
    return edge*(.22h+.78h*facing);
}
half3 pinkDisplayBounce(float3 positionWS,half3 normalWS) {
    if(_PinkScreenPoint.w<=0)return 0;
    return _PinkScreenTint.rgb*pinkSoftDiffuse(_PinkScreenPoint.xyz-positionWS,normalWS,_PinkScreenPoint.w);
}
half3 pinkIndoorBounce(float3 positionWS,half3 normalWS) {
    half3 glow=pinkDisplayBounce(positionWS,normalWS);
    if(_PinkLampFill.w>0){
        glow+=half3(.42,.248,.104)*_PinkLampFill.w*pinkSoftDiffuse(_PinkLampFill.xyz-positionWS,normalWS,.79);
    }
    return glow;
}
#endif
