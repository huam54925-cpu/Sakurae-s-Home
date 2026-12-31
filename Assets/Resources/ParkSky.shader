Shader "Pink/Park Sky" {
 Properties { [NoScaleOffset] _Clouds("Cloud bank",2D)="black"{} }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+490" "DisableBatching"="True" }
  Pass {
   Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "../Shaders/LakePalette.hlsl"
   TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
   struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
   V vert(float3 corner:POSITION){
       V o;
       o.ray=corner;
       o.pos=TransformWorldToHClip(_WorldSpaceCameraPos+corner);
       o.pos.z=UNITY_RAW_FAR_CLIP_VALUE*o.pos.w;
       return o;
   }
   half4 frag(V i):SV_Target{
       float3 ray=normalize(i.ray);
       half night=_PinkWeather.z;
       half veil=saturate(1.45*_PinkWeather.w+.42*smoothstep(.055,.48,_PinkWeather.x));
       float t=_PinkSeasonTime;
       half3 horizon=mistTone();
       half3 high=seasonalTone(half3(.44,.72,.947),half3(.22,.64,.925),half3(.56,.685,.87),half3(.56,.704,.88));
       high=lerp(high,half3(.515,.568,.683),veil);
       high=lerp(high,half3(.14,.17,.34),night);
       half height=saturate(ray.y);
       half3 sky=lerp(horizon,high,smoothstep(-.074,.383,height));
       sky=lerp(sky,high*.83,smoothstep(.39,1.,height)*.8);
       // Two cloud layers orbit the world on the same foreground clock as the petals.
       // Explicit LOD avoids a vertical seam when longitude wraps at the back of the park.
       float lon=atan2(ray.x,-ray.z+1.e-7)*.159154943+.5;
       float2 uv=float2(lon+t/2880.,height*1.38);
       half3 cloud=SAMPLE_TEXTURE2D_LOD(_Clouds,sampler_Clouds,uv,0).rgb;
       half3 wisps=SAMPLE_TEXTURE2D_LOD(_Clouds,sampler_Clouds,float2(lon+.37+t/1728.,height*.99+.033),.6).rgb;
       float light=dot(ray,normalize(float3(.216,.196,-1)));
       float moon=dot(ray,normalize(float3(-.36,.32,-1)));
       half daylight=(1-veil)*(1-night);
       sky+=half3(.175,.124,.055)*smoothstep(.968,1.,light)*daylight;
       sky=lerp(sky,half3(1,.994,.86),smoothstep(.99917,.99932,light)*daylight);
       half3 white=lerp(half3(1,.985,.97),half3(.84,.86,.915),veil);
       half3 shadow=lerp(horizon,high,.32);
       white=lerp(white,half3(.4,.42,.63),night);
       sky=lerp(sky,white,(.28*wisps.b+.10*wisps.r)*(1-.65*veil));
       if(night>.01){
           float2 grid=ray.xz/(1+height)*132;
           float star=mistNoise(floor(grid));
           sky+=night*(1-veil)*smoothstep(.08,.38,height)*step(.895,star)*(1-smoothstep(.02,.12,length(frac(grid)-.5)))*(.55+.17*sin(t+star*51));
           sky=lerp(sky,half3(1,.98,.89),smoothstep(.9985,.9988,moon)*night);
       }
       half3 cotton=lerp(shadow,white,.23+.77*cloud.g);
       sky=lerp(sky,cotton,cloud.r*(.91+.09*veil));
       sky=lerp(sky,lerp(shadow,white,.26+.55*wisps.g),veil*wisps.r*.83);
       sky=lerp(sky,lerp(half3(.798,.798,.865),half3(.495,.537,.664),smoothstep(-.12,.51,height)),veil*_PinkWeather.x*.58*(1-night));
       return half4(sky,1);
   }
   ENDHLSL
  }
 }
}
