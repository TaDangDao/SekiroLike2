Shader "SekiroLike/DuelSky"
{
    Properties
    {
        _Horizon("Horizon", Color) = (1,1,1,1)
        _Zenith("Zenith", Color) = (.1,.3,.7,1)
        _Disc("Sun or moon", Color) = (1,1,1,1)
        _Direction("Disc direction and radius", Vector) = (.4,.25,1,.08)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Horizon, _Zenith, _Disc;
            float4 _Direction;
            CBUFFER_END
            struct Sky { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
            Sky vert(float3 pos:POSITION)
            {
                Sky o;
                o.pos=TransformObjectToHClip(pos);
                o.dir=pos;
                return o;
            }
            half4 frag(Sky i):SV_Target
            {
                float3 d=normalize(i.dir);
                float dist=length(d-normalize(_Direction.xyz))/_Direction.w;
                half3 sky=lerp(_Horizon.rgb,_Zenith.rgb,saturate(d.y*2.75));
                sky=lerp(sky,_Disc.rgb,.34*saturate(1-dist*.27));
                sky=lerp(sky,_Disc.rgb,1-smoothstep(.98,1.02,dist));
                float u=d.x*7+d.z*4+_Time.y*.018;
                float w=d.y*76+sin(u)*.7;
                float cloud=sin(w+sin(2*u))+sin(w*.57-u)+sin(2.8*w+.3*u)*.32;
                sky=lerp(sky,_Horizon.rgb,.34*smoothstep(1.3,1.6,cloud)*saturate(1.3-d.y*1.7));
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
