Shader "Hidden/Tiara/CoverageProbe"
{
    SubShader
    {
        Pass
        {
            Cull Off ZTest Equal ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 Vert(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }

            half4 Frag() : SV_Target { return 1; }
            ENDHLSL
        }
    }
}
