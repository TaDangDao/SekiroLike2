Shader "SekiroLike/DuelLandscape"
{
    Properties { _Mist("Mist",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Mist;
            CBUFFER_END
            struct Output { float4 pos:SV_POSITION; half3 tint:COLOR; float3 world:TEXCOORD0; float haze:TEXCOORD1; };
            Output vert(float3 vertex:POSITION, half4 color:COLOR)
            {
                Output o;
                o.world=TransformObjectToWorld(vertex);
                o.pos=TransformWorldToHClip(o.world);
                o.haze=smoothstep(12,73,length(vertex.xz)) * lerp(.97,.69,saturate(vertex.y*.07));
                o.tint=color.rgb;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float3 normal=normalize(cross(ddy(i.world),ddx(i.world)));
                if(dot(normal,GetWorldSpaceNormalizeViewDir(i.world))<0) normal=-normal;
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half light=saturate(dot(normal,sun.direction))*sun.shadowAttenuation;
                half3 color=i.tint*(half3(.71,.75,.81)+light*half3(.36,.32,.26));
                #ifndef UNITY_COLORSPACE_GAMMA
                color=SRGBToLinear(color);
                #endif
                return half4(lerp(color,_Mist.rgb,i.haze),1);
            }
            ENDHLSL
        }
    }
}
