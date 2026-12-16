Shader "SekiroLike/StrategyPalette"
{
    Properties
    {
        _BaseMap ("Palette", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Board ("Terrain", Float) = 0
        _Cleared ("Building footprint", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Board;
                float _Cleared;
            CBUFFER_END
            struct Attributes { float3 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clipPos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.world = TransformObjectToWorld(input.position);
                o.clipPos = TransformWorldToHClip(o.world);
                o.uv = input.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(cross(ddy(i.world), ddx(i.world)));
                n *= dot(n, GetWorldSpaceNormalizeViewDir(i.world)) < 0 ? -1 : 1;
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half sun = saturate(dot(n, normalize(float3(-0.58,0.78,-0.35))));
                c *= half3(0.35,0.43,0.5) + sun * half3(0.87,0.74,0.6);
                if (_Board > 0.5)
                {
                    if (_Cleared > 0.5) clip(1.27 - i.world.y);
                    // Keep the plateau darker than the structures and soften the cyan palette.
                    if (c.g > c.r * 1.4 && c.g > c.b)
                        c = half3(c.g * 0.28, c.g * 0.78, c.b * 0.34);
                    c *= lerp(0.82, 1.06, saturate((i.world.y - 1.2) * 0.4));
                    if (_Cleared > 0.5) c *= half3(0.65,0.63,0.52);
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
