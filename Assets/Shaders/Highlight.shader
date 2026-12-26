Shader "Landing/Focus"
{
    Properties
    {
        _Sky("Sky exposure", Range(0,1.5))=1
        _Heat("Late afternoon",Range(0,1))=0
        _Glass("Fixture power",Range(0,1))=1
        _Ink("Focus",Color)=(0.96,0.68,0.22,1)
        _Weight("Rim width",Float)=0
        [NoScaleOffset] _Stucco("Stucco albedo", 2D)="white" {}
        [NoScaleOffset] _StuccoN("Stucco normal", 2D)="bump" {}
        [NoScaleOffset] _StuccoR("Stucco occlusion and roughness", 2D)="white" {}
        [NoScaleOffset] _Peel("Peel albedo", 2D)="white" {}
        [NoScaleOffset] _PeelN("Peel normal", 2D)="bump" {}
        [NoScaleOffset] _PeelR("Peel occlusion and roughness", 2D)="white" {}
        [NoScaleOffset] _Slab("Slab albedo", 2D)="white" {}
        [NoScaleOffset] _SlabN("Slab normal", 2D)="bump" {}
        [NoScaleOffset] _SlabR("Slab occlusion and roughness", 2D)="white" {}
        [NoScaleOffset] _Metal("Metal albedo", 2D)="white" {}
        [NoScaleOffset] _MetalN("Metal normal", 2D)="bump" {}
        [NoScaleOffset] _MetalR("Metal occlusion and roughness", 2D)="white" {}
        [NoScaleOffset] _Tile("Tile albedo", 2D)="white" {}
        [NoScaleOffset] _TileN("Tile normal", 2D)="bump" {}
        [NoScaleOffset] _TileR("Tile occlusion and roughness", 2D)="white" {}
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Ink;
            float _Sky, _Heat, _Glass, _Weight;
        CBUFFER_END
        ENDHLSL
        UsePass "Landing/Masonry/FORWARD"
        Pass
        {
            Name "Selection"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Extend
            #pragma fragment Rim
            float4 Extend(float3 p:POSITION,float3 n:NORMAL):SV_POSITION
            {
                float4 a=TransformObjectToHClip(p);
                float3 normalWS=TransformObjectToWorldNormal(n);
                float2 offset=TransformWorldToViewDir(normalWS).xy;
                a.xy+=offset*_Weight*5*_ScreenParams.zw/_ScreenParams.xy*a.w;
                return a;
            }
            half4 Rim():SV_Target
            {
                clip(_Weight-.001);
                return half4(_Ink.rgb*1.75,1);
            }
            ENDHLSL
        }
        UsePass "Landing/Masonry/SHADOWCASTER"
        UsePass "Landing/Masonry/DEPTHONLY"
    }
}
