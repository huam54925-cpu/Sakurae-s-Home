#ifndef PINK_LAKE_PALETTE
#define PINK_LAKE_PALETTE
// Spring, summer, autumn, winter. Weights blend continuously at season edges.
// Weather is rain intensity, snowfall, night amount and cloud cover.
half4 _PinkSeason;
half4 _PinkWeather;
float _PinkSeasonTime;

half3 seasonalTone(half3 spring,half3 summer,half3 autumn,half3 winter){
    // Default to the original spring palette while previewing an uninitialised scene.
    return spring + (summer-spring)*_PinkSeason.y + (autumn-spring)*_PinkSeason.z + (winter-spring)*_PinkSeason.w;
}
half3 mistTone(){
    half3 haze=seasonalTone(half3(1,.872,.87),half3(.835,.95,.98),half3(1,.82,.635),half3(.89,.94,1));
    haze=lerp(haze,half3(.756,.79,.851),_PinkWeather.w);
    return lerp(haze,half3(.40,.37,.57),_PinkWeather.z);
}
half3 zenithTone(){
    half3 sky=seasonalTone(half3(.54,.765,.95),half3(.28,.655,.935),half3(.51,.718,.88),half3(.58,.718,.884));
    sky=lerp(sky,half3(.43,.52,.665),_PinkWeather.w);
    return lerp(sky,half3(.086,.115,.29),_PinkWeather.z);
}
float mistNoise(float2 cell){
    float3 p=frac(cell.xyx*float3(.1031,.1030,.0973));
    p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
}
#endif
