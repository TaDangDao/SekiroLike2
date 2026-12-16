Shader "SekiroLike/DuelStroke"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; half4 tint:COLOR; float2 uv:TEXCOORD0; };
            V vert(float3 pos:POSITION, half4 color:COLOR, float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.tint=color;
                o.uv=uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half d=abs(i.uv.y*2-1);
                return half4(lerp(i.tint.rgb,half3(1,1,1),.52*saturate(1-d*4)),i.tint.a*(1-smoothstep(.52,1,d)));
            }
            ENDHLSL
        }
    }
}
