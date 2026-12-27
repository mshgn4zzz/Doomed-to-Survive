Shader "Hidden/Landing/Mila Surface"
{
    Properties
    {
        _MainTex("Artwork", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Control;
        float4 _ControlRect;
        float4 _MainTex_TexelSize;
        float4 _Region, _Profile, _Pupils;
        float _Aspect, _Pixels;
        #include "../MilaRelief.hlsl"
        ENDCG

        Pass
        {
            Name "Depth"
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment DrawingDepth
            ENDCG
        }
        Pass
        {
            Name "Normals"
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment DrawingNormals
            ENDCG
        }
    }
}
