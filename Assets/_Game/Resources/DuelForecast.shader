Shader "SekiroLike/DuelForecast"
{
    Properties
    {
        _Ink("Cue", Color)=(1,.68,.12,1)
        _Shape("Radius, minimum dot, half-width, progress", Vector)=(1,0,0,0)
        _Locked("Direction locked", Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-12" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Ink;
            float4 _Shape;
            half _Locked;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float2 ground:TEXCOORD0; };
            V vert(float3 vertex:POSITION)
            {
                V o;
                o.pos=TransformObjectToHClip(vertex);
                o.ground=vertex.xz;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 p=i.ground*_Shape.x;
                float r=length(p);
                float distanceToEdge=_Shape.x-r;
                if (_Shape.z>0) distanceToEdge=min(distanceToEdge,min(p.y,_Shape.z-abs(p.x)));
                else if (_Shape.y>=0) distanceToEdge=min(distanceToEdge,p.y-r*_Shape.y);
                clip(distanceToEdge);
                float aa=max(fwidth(r),.015);
                float edge=1-smoothstep(.05,.08+aa,distanceToEdge);
                float front=1-smoothstep(.04,.09+aa,abs(r-_Shape.w*_Shape.x));
                float band=max(edge,front);
                float filled=step(r,_Shape.w*_Shape.x);
                half3 c=lerp(_Ink.rgb,half3(1,1,.9),front*.68+edge*_Locked*.25);
                return half4(c,saturate(.105+filled*.10+band*.62+_Locked*.12));
            }
            ENDHLSL
        }
    }
}
