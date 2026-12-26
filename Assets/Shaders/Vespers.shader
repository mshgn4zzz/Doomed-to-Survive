Shader "Landing/Vespers"
{
    Properties
    {
        _Azimuth("Bearing", Float)=25
        _After("After dark", Range(0,1))=0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Sky
            #pragma fragment Sunset
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Azimuth, _After;
            CBUFFER_END
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float3 ray:TEXCOORD0;
            };
            Varyings Sky(float4 position:POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(position.xyz);
                o.ray = position.xyz;
                return o;
            }
            float Random(float2 p)
            {
                float3 p3=frac(p.xyx*float3(.1031,.103,.0973));
                p3+=dot(p3,p3.yzx+33.33);
                return frac((p3.x+p3.y)*p3.z);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p);
                float2 d=frac(p);
                d=d*d*(3-2*d);
                return lerp(lerp(Random(i),Random(i+float2(1,0)),d.x),
                    lerp(Random(i+float2(0,1)),Random(i+1),d.x),d.y);
            }
            float Bank(float2 p)
            {
                float value = 0;
                float weight = .516;
                [unroll] for (int j=0; j<5; j++)
                {
                    value += weight*Noise(p);
                    p=mul(float2x2(1.7,-1.23,1.23,1.7),p)+7.735;
                    weight *= .507;
                }
                return value;
            }
            half4 Sunset(Varyings input):SV_Target
            {
                float3 d=normalize(input.ray);
                float az=radians(_Azimuth);
                float3 direction=normalize(float3(sin(az),.089,cos(az)));
                float facing=saturate(dot(d,direction));
                float disc=distance(d,direction);
                float h=saturate(d.y);
                half3 low=lerp(half3(.477,.21,.128),half3(.105,.114,.117),_After);
                half3 high=lerp(half3(.044,.075,.113),half3(.014,.019,.027),_After);
                half3 color=lerp(low,high,1-exp(-h*4.38));
                float2 projection=d.xz / (max(d.y,.013)+.055);
                float2 uv=projection*float2(.84,1.27)+float2(37.52,49.12)+_Time.y*float2(.0023,.0013);
                float rolls=Bank(uv*.74);
                float shelf=Bank(uv*1.893 + rolls*.55+17.4);
                float mass=rolls*.76+shelf*.34+_After*.074;
                half haze=smoothstep(.306,.74,mass)*smoothstep(.013,.146,h);
                half3 bottom=lerp(half3(.107,.081,.083),half3(.024,.037,.044),_After);
                half3 cloud=bottom*(1.84-1.42*mass)+.18*high;
                half3 light=half3(1,.391,.122)*(1-_After);
                half3 edge=light*saturate(1.455-mass*2)*facing*facing*exp(-h*3.5);
                color += light*(.372*exp(-h*6.37)*pow(facing,4)+.875*exp(-disc*6.31));
                color = lerp(color,cloud+edge,haze*.95);
                color += light*(.316*exp(-disc*4.81)+1.472*exp(-disc*23.4));
                color += half3(4,2.38,.86)*(1-_After)*(1-smoothstep(.012,.0143,disc))*(1-.83*haze);
                color += half3(.178,.065,.016)*_After*exp(-h*17)*pow(facing,4);
                color=lerp(low*.36,color,smoothstep(-.19,.018,d.y));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
