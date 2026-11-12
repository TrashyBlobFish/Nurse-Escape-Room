Shader "Custom/VolumetricFog"
{
    Properties
    {
        _Color("Color", Color) = (1, 1, 1, 1)
        _MaxDistance("Max distance", float) = 100
        _StepSize("Step size", Range(0.1, 20)) = 1 // Smaller step size makes it more clear and fluid, but increases performance cost.
        _DensityMultiplier("Density multiplier", Range(0, 0.2)) = 0.03
        _NoiseOffset("Noise offset", float) = 0 // Blurs the lines between the steps allowing for step size to be larger without being as noticeable. Best to set it to the same value as the step size.
        
        [Toggle] _UseFogNoise("Use Fog Noise", Float) = 1
        _FogNoise("Fog noise", 3D) = "white" {}
        _FogNoiseColor("Fog Noise Color", Color) = (0.6, 0.6, 0.6, 1)
        _FogNoiseOpacity("Fog Noise Opacity", Range(0, 1)) = 1
        _NoiseTiling("Noise tiling", float) = 1
        _DensityThreshold("Density threshold", Range(0, 1)) = 1
        _FogVelocity("Fog velocity (XYZ)", vector) = (0.6, 0, 0, 0) // Only change x and z here to make the fog move horizontally (the 1st and 3rd values)

        [HDR]_LightContribution("Light contribution", Color) = (1, 1, 1, 1)
        _LightScattering("Light scattering", Range(0, 1)) = 0.2
        _BaseDensity("Base smoke density", Range(0, 0.05)) = 0.002
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float4 _Color;
            float _MaxDistance;
            float _StepSize;
            float _DensityMultiplier;
            float _NoiseOffset;
            float _UseFogNoise;
            TEXTURE3D(_FogNoise);
            float4 _FogNoiseColor;
            float _FogNoiseOpacity;
            float _NoiseTiling;
            float _DensityThreshold;
            float4 _FogVelocity;
            float4 _LightContribution;
            float _LightScattering;
            float _BaseDensity;

            float henyey_greenstein(float cosTheta, float scattering)
            {
                float g = scattering;
                return (1.0 - g * g) / (4.0 * PI * pow(1.0 + g * g - (2.0 * scattering) * cosTheta, 1.5f));
            }

            float get_density(float3 worldPos)
            {
                // Start with the uniform background haze.
                float density = _BaseDensity;

                if (_UseFogNoise > 0.5 && _FogNoiseOpacity > 0.0)
                {
                    float3 animatedPos = worldPos - _FogVelocity.xyz * _Time.y;
                    float4 noise = _FogNoise.SampleLevel(sampler_TrilinearRepeat, animatedPos * 0.01 * _NoiseTiling, 0);
                    float noiseDensity = dot(noise, noise);
                    noiseDensity = saturate(noiseDensity - _DensityThreshold) * _DensityMultiplier;

                    // Apply the opacity slider to the cloud contribution.
                    density += noiseDensity * _FogNoiseOpacity;
                }

                return density;
            }

            // Calculate only the density of the 3D cloud texture.
            float get_noise_density(float3 worldPos)
            {
                if (_UseFogNoise < 0.5 || _FogNoiseOpacity <= 0.0)
                {
                    return 0;
                }

                float3 animatedPos = worldPos - _FogVelocity.xyz * _Time.y;
                float4 noise = _FogNoise.SampleLevel(sampler_TrilinearRepeat, animatedPos * 0.01 * _NoiseTiling, 0);
                float density = dot(noise, noise);
                density = saturate(density - _DensityThreshold) * _DensityMultiplier;
                return density * _FogNoiseOpacity;
            }

            half4 frag(Varyings IN) : SV_Target // half4 is a return type that is expected to output four color components (red, green, blue, alpha)
            {
                float4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, IN.texcoord);
                float depth = SampleSceneDepth(IN.texcoord);
                float3 worldPos = ComputeWorldSpacePosition(IN.texcoord, depth, UNITY_MATRIX_I_VP);

                float3 entryPoint = _WorldSpaceCameraPos;
                float3 viewDir = worldPos - _WorldSpaceCameraPos;
                float viewLength = length(viewDir);
                float3 rayDir = normalize(viewDir);

                float2 pixelCoords = IN.texcoord * _BlitTexture_TexelSize.zw;
                float distLimit = min(viewLength, _MaxDistance);
                float distTraveled = InterleavedGradientNoise(pixelCoords, (int)(_Time.y / max(HALF_EPS, unity_DeltaTime.x))) * _NoiseOffset;
                float transmittance = 1;
                float4 fogCol = _Color;

                float3 accumulatedFogColor = float3(0, 0, 0);

                while(distTraveled < distLimit)
                {
                    float3 rayPos = entryPoint + rayDir * distTraveled;

                    float baseDensity = _BaseDensity;
                    float noiseDensity = get_noise_density(rayPos);

                    float totalDensity = baseDensity + noiseDensity;

                    // float density = get_density(rayPos);
                    // if (density > 0)
                    // {
                    //     Light mainLight = GetMainLight(TransformWorldToShadowCoord(rayPos));
                    //     fogCol.rgb += mainLight.color.rgb * _LightContribution.rgb * henyey_greenstein(dot(rayDir, mainLight.direction), _LightScattering) * density * mainLight.shadowAttenuation * _StepSize;
                    //     transmittance *= exp(-density * _StepSize);
                    // }
                    // distTraveled += _StepSize;

                    if (totalDensity > 0.0)
                    {
                        Light mainLight = GetMainLight(TransformWorldToShadowCoord(rayPos));
                        float lightAmount = henyey_greenstein(dot(rayDir, mainLight.direction),_LightScattering) * mainLight.shadowAttenuation;
                        float3 baseColor = _Color.rgb;
                        baseColor += mainLight.color.rgb * _LightContribution.rgb * lightAmount;
                        float3 noiseColor = _FogNoiseColor.rgb;
                        float3 sampleColor = (baseColor * baseDensity + noiseColor * noiseDensity) / totalDensity;
                        float stepTransmittance = exp(-totalDensity * _StepSize);
                        float stepOpacity = 1.0 - stepTransmittance;
                        accumulatedFogColor += transmittance * stepOpacity * sampleColor;
                        transmittance *= stepTransmittance;
                    }

                    distTraveled += _StepSize;
                }

                // return lerp(col, fogCol, 1.0 - saturate(transmittance));

                // Combine the original scene with accumulated smoke.
                float3 finalColor = col.rgb * transmittance + accumulatedFogColor;
                return half4(finalColor, col.a);
            }
            ENDHLSL
        }
    }
}
