// VR PORT OPS — harbour water (URP, single pass, Quest-friendly: no grab pass, no depth/opaque texture).
// Vertex Gerstner swell (4 waves) + per-pixel detail ripples, analytic normals,
// reflection-probe sky reflection with Schlick Fresnel, sun glint, wave-tip subsurface tint, crest foam, fog.
Shader "PortOps/Water"
{
    Properties
    {
        [Header(Colour)]
        _DeepColor ("Deep", Color) = (0.02, 0.09, 0.13, 1)
        _ShallowColor ("Body (looking down)", Color) = (0.05, 0.20, 0.24, 1)
        _SSSColor ("Light through wave tips", Color) = (0.10, 0.42, 0.40, 1)
        _FoamColor ("Foam", Color) = (0.85, 0.88, 0.88, 1)

        [Header(Swell  vertex)]
        _SwellAmp ("Swell Height (m)", Range(0, 1.5)) = 0.35
        _SwellLength ("Swell Wavelength (m)", Range(4, 120)) = 28
        _Steepness ("Steepness", Range(0, 1)) = 0.45
        _WindDir ("Wind Direction (deg)", Range(0, 360)) = 35

        [Header(Ripples  pixel)]
        _RippleScale ("Ripple Scale", Range(0.05, 2)) = 0.55
        _RippleStrength ("Ripple Strength", Range(0, 1)) = 0.35
        _Speed ("Time Scale", Range(0, 3)) = 1
        [Normal][NoScaleOffset] _NormalMap ("Wave Normal (tiling)", 2D) = "bump" {}
        _NormalTiling ("Normal Tiling (m per tile)", Float) = 14
        _NormalStrength ("Normal Strength", Range(0, 2)) = 0.8
        _Roughness ("Sun Roughness", Range(0.01, 0.4)) = 0.07
        _ZenithColor ("Sky Zenith (reflection)", Color) = (0.30, 0.45, 0.65, 1)
        _HorizonColor ("Sky Horizon (reflection)", Color) = (0.70, 0.78, 0.85, 1)

        [Header(Surface)]
        _Smoothness ("Reflection Sharpness", Range(0, 1)) = 0.93
        _ReflectionStrength ("Reflection Strength", Range(0, 1.5)) = 1
        _GlintPower ("Sun Glint Sharpness", Range(64, 4096)) = 1400
        _GlintIntensity ("Sun Glint Intensity", Range(0, 20)) = 7
        _FoamAmount ("Crest Foam", Range(0, 1)) = 0.25
        _DistanceCalm ("Calm Distance (m)", Float) = 450
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _ShallowColor, _SSSColor, _FoamColor;
                float _SwellAmp, _SwellLength, _Steepness, _WindDir;
                float _RippleScale, _RippleStrength, _Speed;
                float _Smoothness, _ReflectionStrength, _GlintPower, _GlintIntensity, _FoamAmount, _DistanceCalm;
                float _NormalTiling, _NormalStrength, _Roughness;
                half4 _ZenithColor, _HorizonColor;
            CBUFFER_END
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            // two scrolling layers of the tiling wave normal (mips handle distance aliasing)
            float3 DetailNormal(float2 xz, float t)
            {
                float2 uv1 = xz / _NormalTiling + float2(0.021, 0.013) * t;
                float2 uv2 = xz / (_NormalTiling * 2.7) * float2(-1, 1) + float2(-0.011, 0.017) * t;
                float3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv1));
                float3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv2));
                float2 s = (n1.xy + n2.xy * 0.8) * _NormalStrength;
                return float3(s.x, 0, s.y);
            }

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  crest      : TEXCOORD2;
                half   fog        : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // one Gerstner wave: adds displacement, accumulates tangent/binormal for an exact normal
            void Gerstner(float2 dir, float length, float amp, float steep, float3 p, float t,
                          inout float3 disp, inout float3 tangent, inout float3 binormal)
            {
                float k = 6.28318 / length;
                float c = sqrt(9.81 / k);                // deep-water phase speed
                float2 d = normalize(dir);
                float f = k * (dot(d, p.xz) - c * t);
                float a = amp;
                float q = steep / (k * a * 4.0 + 1e-4);  // spread steepness over 4 waves
                float s, co; sincos(f, s, co);
                disp += float3(q * a * d.x * co, a * s, q * a * d.y * co);
                tangent  += float3(-q * d.x * d.x * k * a * s, d.x * k * a * co, -q * d.x * d.y * k * a * s);
                binormal += float3(-q * d.x * d.y * k * a * s, d.y * k * a * co, -q * d.y * d.y * k * a * s);
            }

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _Speed;
                float w = radians(_WindDir);
                float2 wd = float2(cos(w), sin(w));
                float2 wd2 = float2(cos(w + 0.6), sin(w + 0.6));
                float2 wd3 = float2(cos(w - 0.8), sin(w - 0.8));
                float2 wd4 = float2(cos(w + 1.9), sin(w + 1.9));

                // calm the swell with camera distance (no aliasing on far tessellation)
                float dist = distance(GetCameraPositionWS(), p);
                float fade = saturate(1.0 - dist / (_DistanceCalm * 1.4));
                float A = _SwellAmp * (0.25 + 0.75 * fade);

                float3 disp = 0, tangent = float3(1,0,0), binormal = float3(0,0,1);
                Gerstner(wd,  _SwellLength,        A,        _Steepness, p, t, disp, tangent, binormal);
                Gerstner(wd2, _SwellLength * 0.61, A * 0.55, _Steepness, p, t, disp, tangent, binormal);
                Gerstner(wd3, _SwellLength * 0.37, A * 0.30, _Steepness, p, t, disp, tangent, binormal);
                Gerstner(wd4, _SwellLength * 0.23, A * 0.18, _Steepness, p, t, disp, tangent, binormal);

                p += disp;
                o.positionWS = p;
                o.normalWS = normalize(cross(binormal, tangent));
                o.crest = saturate(disp.y / max(A, 1e-3));
                o.positionCS = TransformWorldToHClip(p);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // cheap analytic ripple slopes (small wind chop) for the pixel normal
            // each octave fades out when its wavelength drops below ~4 pixels -> no sparkle / moire
            float2 Ripples(float2 xz, float t, float footprint)
            {
                float2 s = 0;
                const float2 d[4] = { float2(0.8,0.6), float2(-0.6,0.8), float2(0.95,-0.3), float2(-0.2,-1) };
                const float  f[4] = { 1.0, 1.9, 3.3, 5.7 };
                const float  a[4] = { 0.45, 0.28, 0.17, 0.10 };
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float k = f[i] * _RippleScale * 6.2831;
                    float aa = saturate(1.0 - footprint * k * 0.6);
                    float ph = dot(normalize(d[i]), xz) * k + t * sqrt(9.81 * k);
                    s += normalize(d[i]) * (a[i] * cos(ph) * aa);
                }
                return s;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float dist = distance(GetCameraPositionWS(), i.positionWS);
                float near = saturate(1.0 - dist / _DistanceCalm);

                float footprint = length(fwidth(i.positionWS.xz));
                float2 r = Ripples(i.positionWS.xz, t, footprint) * _RippleStrength * near * 0.4;
                float3 N = normalize(i.normalWS + float3(-r.x, 0, -r.y) + DetailNormal(i.positionWS.xz, t));

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float NdotV = saturate(dot(N, V));

                // Schlick Fresnel for water (F0 ~ 0.02)
                float F = 0.02 + 0.98 * pow(1.0 - NdotV, 5.0);

                // sky reflection from the scene reflection probe / skybox
                float3 R = reflect(-V, N);
                R.y = abs(R.y); // never reflect the ground below the horizon
                half3 probe = GlossyEnvironmentReflection(R, 1.0 - _Smoothness, 1.0);
                half3 skyGrad = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(saturate(R.y), 0.45));
                half3 refl = lerp(skyGrad, probe, 0.35) * _ReflectionStrength;

                // water body: deep blue-green, lit by sun + ambient
                half3 ambient = SampleSH(N);
                half3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(1.0 - NdotV * 1.3));
                body *= ambient * 0.9 + sun.color * saturate(dot(N, sun.direction)) * 0.25;

                // light scattering through the thin wave tips facing away from the sun
                float sss = pow(saturate(dot(V, -sun.direction) * 0.5 + 0.5), 4.0) * i.crest;
                body += _SSSColor.rgb * sss * sun.color * 0.6;

                half3 col = lerp(body, refl, F);

                // sun glint (shadowed by cranes / hull)
                float3 H = normalize(sun.direction + V);
                // glint widens with pixel footprint (energy-conserving) so it stays a soft streak, not sparkles
                // GGX sun specular: roughness widens with pixel footprint -> a stable sun path, not sparkles
                float a = saturate(_Roughness + footprint * 0.05); float a2 = a * a;
                float NdotH = saturate(dot(N, H));
                float d = NdotH * NdotH * (a2 - 1.0) + 1.0;
                float D = a2 / (PI * d * d);
                float NdotL = saturate(dot(N, sun.direction));
                float spec = D * F * NdotL * 0.25 / max(NdotV, 0.1);
                col += sun.color * spec * _GlintIntensity * 0.15 * sun.shadowAttenuation;

                // soft crest whitening only on the tallest swell peaks, close to the viewer
                float foam = smoothstep(1.0 - _FoamAmount, 1.0, i.crest) * near;
                col = lerp(col, _FoamColor.rgb * (ambient * 0.6 + sun.color * 0.4), foam * 0.35);

                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
