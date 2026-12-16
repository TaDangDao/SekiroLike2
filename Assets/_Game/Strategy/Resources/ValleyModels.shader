Shader "SekiroLike/ValleyModels"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass
        {
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float _Occupied;
            struct Input { float3 vertex : POSITION; half4 color : COLOR; float2 cell : TEXCOORD0; };
            struct Output { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half4 tint : COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.world=TransformObjectToWorld(v.vertex);
                o.pos=TransformWorldToHClip(o.world);
                if (((uint)_Occupied & (1u << (uint)v.cell.x)) != 0u)
                    o.pos=float4(0,0,-2,1);
                o.tint=v.color;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                float3 n = normalize(cross(ddy(i.world),ddx(i.world)));
                if (dot(n,GetWorldSpaceNormalizeViewDir(i.world))<0) n=-n;
                float light = saturate(dot(n,normalize(float3(-.58,.94,-.4))));
                half3 c = i.tint.rgb*(half3(.68,.72,.8)+light*half3(.47,.4,.27));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(c);
                #endif
                return half4(c,i.tint.a);
            }
            ENDHLSL
        }
    }
}
