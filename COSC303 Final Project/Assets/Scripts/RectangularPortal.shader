Shader "Custom/URP/RectangularPortal"
{
    Properties
    {
        // _MainTex is required so PortalCam's material.mainTexture = temp1 works automatically
        [HideInInspector] _MainTex ("Portal Render Texture", 2D) = "black" {}
        
        [HDR] _OutlineColor ("Outline Color", Color) = (0.0, 0.6, 1.0, 1.0)
        _BorderThickness ("Border Thickness (Meters)", Float) = 0.08
        _EdgeSoftness ("Edge Softness", Range(0.0001, 0.05)) = 0.005
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "RenderPipeline" = "UniversalPipeline" 
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "PortalPass"
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float _BorderThickness;
                float _EdgeSoftness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 1. Sample the portal RenderTexture in screen space (prevents perspective warping)
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                half4 portalView = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, screenUV);

                // 2. Extract object world scale so border thickness stays uniform on rectangular Quads
                float3 scale;
                scale.x = length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x));
                scale.y = length(float3(UNITY_MATRIX_M[0].y, UNITY_MATRIX_M[1].y, UNITY_MATRIX_M[2].y));
                scale.z = 1.0;

                // 3. Calculate distance from each edge in meters (Quad UVs run from 0.0 to 1.0)
                float2 distFromMin = input.uv * scale.xy;
                float2 distFromMax = (1.0 - input.uv) * scale.xy;
                float2 edgeDist = min(distFromMin, distFromMax);
                float minDist = min(edgeDist.x, edgeDist.y);

                // 4. Create a crisp, anti-aliased mask for the rectangular outline
                float borderMask = 1.0 - smoothstep(_BorderThickness - _EdgeSoftness, _BorderThickness, minDist);

                // 5. Blend the camera feed inside with the HDR outline color on the border
                return lerp(portalView, _OutlineColor, borderMask);
            }
            ENDHLSL
        }
    }
}