Shader "Pink/Wardrobe lilToon" {
 Properties {
    [HideInInspector] _lilToonVersion ("Version", Int) = 45
    _Color ("Dye", Color)=(1,1,1,1)
    _MainTex ("VRoid color", 2D)="white" {}
    _Cutoff ("Alpha threshold",Range(0,1))=.5
    _Cull ("Sides", Float)=2
    _HosierySheen ("Hosiery sheen", Range(0,0.65))=0
    _FabricKind ("Material type", Float)=0
    _Garment ("Outfit", Float)=0
    [PerRendererData] _MealCentre ("Abdomen and offset",Vector)=(0,0,0,0)
    [PerRendererData] _MealForward ("Body front",Vector)=(0,0,1,0)
    [PerRendererData] _MealUp ("Body up",Vector)=(0,1,0,0)
    [PerRendererData] _ShyLeft ("Blush left",Vector)=(0,0,0,0)
    [PerRendererData] _ShyRight ("Blush right",Vector)=(0,0,0,0)
    [PerRendererData] _ShyUp ("Face up",Vector)=(0,1,0,0)
    [PerRendererData] _TouchPosRadius ("Touch point", Vector)=(0,0,0,0)
    [PerRendererData] _TouchNormal ("Touch direction", Vector)=(0,0,0,0)
    [PerRendererData] _TouchDrag ("Drag", Vector)=(0,0,0,0)
    [PerRendererData] _TouchState ("Pressure, warmth, material", Vector)=(0,0,0,0)
    [PerRendererData] _ClothMotion ("Sway, step, height, free", Vector)=(0,0,0,0)
    _FlipNormal ("Flip back faces", Int)=1
    _LightMinLimit ("Ambient minimum", Float)=.33
    _LightMaxLimit ("Maximum", Float)=1.06
    _LightDirectionOverride ("Light bias", Vector)=(.001,.002,.001,0)
    _MonochromeLighting ("Neutral light", Float)=.15
    _AsUnlit ("Unlit", Float)=0
    _AAStrength ("Edge filter", Float)=1
    _UseBumpMap ("Use normals", Int)=1
    [Normal] _BumpMap ("Surface normals", 2D)="bump" {}
    _BumpScale ("Normal strength", Float)=.78
    _UseShadow ("Toon shadows", Int)=1
    _ShadowColorTex ("VRoid shadow", 2D)="black" {}
    _ShadowColor ("Shadow tint",Color)=(.97,.936,.952,1)
    _ShadowBorder ("Border", Float)=.475
    _ShadowBlur ("Feather", Float)=.38
    _ShadowNormalStrength ("Normal influence", Float)=1
    _ShadowStrength ("Shadow opacity", Float)=.84
    _Shadow2ndColor ("Deep shade", Color)=(.73,.64,.78,.21)
    _Shadow2ndBorder ("Deep shade edge", Float)=.22
    _Shadow2ndBlur ("Deep shade blend", Float)=.26
    _Shadow2ndNormalStrength ("Deep normal", Float)=1
    _ShadowBorderColor ("Edge light", Color)=(1,.66,.5,1)
    _ShadowBorderRange ("Edge band", Float)=.045
    _ShadowEnvStrength ("Fill", Float)=.14
    _UseRim ("Rim", Int)=1
    _RimColor ("Rim tint", Color)=(1,.755,.763,.14)
    _RimBorder ("Rim edge", Float)=.53
    _RimBlur ("Rim blend", Float)=.76
    _RimFresnelPower ("Rim power", Float)=2.1
    _RimNormalStrength ("Rim normals", Float)=.84
    _RimEnableLighting ("Rim lighting", Float)=1
    _RimShadowMask ("Rim mask", Float)=.58
    _RimBackfaceMask ("Rim back mask", Int)=1
    _RimVRParallaxStrength ("Rim parallax", Float)=1
    _RimBlendMode ("Rim blend mode", Int)=1
    _OutlineTex ("Line atlas",2D)="white"{}
    _OutlineColor ("Line dye",Color)=(.65,.44,.54,1)
    _OutlineWidth ("Line width in cm",Float)=.064
    _OutlineFixWidth ("Line fix",Float)=.48
    _OutlineEnableLighting ("Line lighting",Float)=.68
    _OutlineVectorScale ("Line normals",Float)=1
 }
 SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
    Pass {
        Name "WARDROBE"
        Tags { "LightMode"="UniversalForward" }
        Cull [_Cull] ZWrite On AlphaToMask On
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #define LIL_RENDER 1
        #define LIL_PASS_FORWARD
        #include "SurfaceMotion.hlsl"
        ENDHLSL
    }
    Pass {
        Name "OUTLINE"
        Tags { "LightMode"="PinkOutline" }
        Cull Front ZWrite On AlphaToMask On
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #define LIL_RENDER 1
        #define LIL_PASS_FORWARD
        #define LIL_OUTLINE
        #include "SurfaceMotion.hlsl"
        ENDHLSL
    }
    Pass {
        Name "ShadowCaster"
        Tags { "LightMode"="ShadowCaster" }
        Cull Off ZWrite On ColorMask 0
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #define LIL_RENDER 1
        #define LIL_PASS_SHADOWCASTER
        #include "SurfaceMotion.hlsl"
        ENDHLSL
    }

 }
 FallBack Off
}
