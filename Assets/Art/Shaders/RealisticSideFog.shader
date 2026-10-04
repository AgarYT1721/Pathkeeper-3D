Shader "Pathkeeper/RealisticSideFog"
{
    Properties
    {
        _DeepColor ("Cloud Ambient Mist", Color) = (0.72, 0.78, 0.88, 1.0)
        _MistyColor ("Cloud Body (Midtone)", Color) = (0.88, 0.92, 0.98, 1.0)
        _HighlightColor ("Cloud Fluff Rim Highlight", Color) = (1.0, 1.0, 1.0, 1.0)
        
        [Header(3D Volumetric Raymarching)]
        _RaySteps ("Raymarch Steps", Range(8, 32)) = 18
        _PuffScale3D ("3D Cloud Puff Scale", Float) = 0.22
        _DetailScale3D ("3D Detail Turbulence Scale", Float) = 0.55
        _Fluffiness ("Puff Roundness / Contrast", Range(0.5, 2.5)) = 1.4
        _PuffMorphSpeed ("Puff Morph Speed", Float) = 0.22
        _WindDrift3D ("3D Wind Drift Vector", Vector) = (0.015, 0.005, 0.012, 0.0)
        _FogDensity ("Volumetric Fog Density", Range(0.1, 4.0)) = 1.75
        _Absorption ("Light Softness", Range(0.1, 2.0)) = 0.45
        
        [Header(Volume Bounds)]
        _MinY ("Volume Bottom Y", Float) = -0.6
        _MaxY ("Volume Top Y", Float) = 1.25
        _BoardHalfSize ("Board Half Dimensions (X, Z)", Vector) = (7.5, 7.5, 0.0, 0.0)
        _VolumeMin ("Volume Bounding Box Min", Vector) = (-60.0, -0.6, -60.0, 0.0)
        _VolumeMax ("Volume Bounding Box Max", Vector) = (60.0, 1.25, 60.0, 0.0)
        _InnerFadeWidth ("Inner Edge Base Fade Width", Float) = 1.35
    }

    SubShader
    {
        Tags 
        { 
            "Queue" = "Transparent+100" 
            "RenderType" = "Transparent" 
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor;
                float4 _MistyColor;
                float4 _HighlightColor;
                float _RaySteps;
                float _PuffScale3D;
                float _DetailScale3D;
                float _Fluffiness;
                float _PuffMorphSpeed;
                float4 _WindDrift3D;
                float _FogDensity;
                float _Absorption;
                float _MinY;
                float _MaxY;
                float4 _BoardHalfSize;
                float4 _VolumeMin;
                float4 _VolumeMax;
                float _InnerFadeWidth;
            CBUFFER_END

            float hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);

                return lerp(
                    lerp(
                        lerp(hash31(i + float3(0,0,0)), hash31(i + float3(1,0,0)), u.x),
                        lerp(hash31(i + float3(0,1,0)), hash31(i + float3(1,1,0)), u.x),
                        u.y
                    ),
                    lerp(
                        lerp(hash31(i + float3(0,0,1)), hash31(i + float3(1,0,1)), u.x),
                        lerp(hash31(i + float3(0,1,1)), hash31(i + float3(1,1,1)), u.x),
                        u.y
                    ),
                    u.z
                );
            }

            float fbm3D(float3 p)
            {
                float v = 0.0;
                float a = 0.55;
                for (int i = 0; i < 3; i++)
                {
                    v += a * noise3D(p);
                    p = p * 2.18 + float3(1.2, 3.4, 5.6);
                    a *= 0.47;
                }
                return v;
            }

            float worley3D(float3 p, float morphTime)
            {
                float3 id = floor(p);
                float3 g = frac(p);
                float minDist = 1.0;

                for (int z = -1; z <= 1; z++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        for (int x = -1; x <= 1; x++)
                        {
                            float3 neighbor = float3(x, y, z);
                            float3 p3 = frac((id + neighbor) * float3(0.1031, 0.1030, 0.0973));
                            p3 += dot(p3, p3.yzx + 33.33);
                            float3 cellPoint = frac((p3.xxy + p3.yzz) * p3.zyx);
                            cellPoint = 0.5 + 0.38 * sin((morphTime * _PuffMorphSpeed) + 6.28318 * cellPoint);
                            float3 diff = neighbor + cellPoint - g;
                            minDist = min(minDist, length(diff));
                        }
                    }
                }
                return saturate(1.0 - minDist);
            }

            float sampleCloudDensity3D(float3 ws, float time)
            {
                // Smooth height gradient: concentrated at low ground level
                float normalizedHeight = saturate((ws.y - _MinY) / max(0.1, (_MaxY - _MinY)));
                float heightProfile = smoothstep(0.0, 0.18, normalizedHeight) * smoothstep(1.0, 0.40, normalizedHeight);
                if (heightProfile <= 0.001) return 0.0;

                // 2D distance from the rectangular perimeter of the board in XZ plane
                float2 d = max(abs(ws.xz) - _BoardHalfSize.xy, 0.0);
                float distFromBoard = length(d);

                // Smooth fade as fog nears the base/edge of the board (0 at edge, 1.0 at _InnerFadeWidth)
                float edgeMask = smoothstep(0.0, max(0.1, _InnerFadeWidth), distFromBoard);
                if (edgeMask <= 0.001) return 0.0;

                // Soft outer perimeter fade so the volume never clips harshly against the world bounds
                float maxRadius = max(_BoardHalfSize.x, _BoardHalfSize.y) + 35.0;
                float distFromCenter = length(ws.xz);
                float outerFade = smoothstep(maxRadius, maxRadius - 15.0, distFromCenter);
                edgeMask *= outerFade;
                if (edgeMask <= 0.001) return 0.0;

                // 3D Wind drift
                float3 driftPosA = (ws * _PuffScale3D) + (_WindDrift3D.xyz * time);
                float3 driftPosB = (ws * _DetailScale3D) + (_WindDrift3D.zyx * time * 1.3);

                float w1 = worley3D(driftPosA, time);
                float pDetail = fbm3D(driftPosB);

                float combined = (w1 * 0.70) + (pDetail * 0.30);
                float cloudPuff = pow(saturate(combined), 1.0 / _Fluffiness);
                cloudPuff = smoothstep(0.16, 0.85, cloudPuff);

                return cloudPuff * heightProfile * edgeMask * _FogDensity;
            }

            bool intersectBox(float3 rayOrigin, float3 rayDir, float3 boxMin, float3 boxMax, out float tNear, out float tFar)
            {
                float3 invDir = 1.0 / (abs(rayDir) > 0.00001 ? rayDir : float3(0.00001, 0.00001, 0.00001));
                float3 t0 = (boxMin - rayOrigin) * invDir;
                float3 t1 = (boxMax - rayOrigin) * invDir;
                float3 tmin = min(t0, t1);
                float3 maxVal = max(t0, t1);

                tNear = max(max(tmin.x, tmin.y), tmin.z);
                tFar  = min(min(maxVal.x, maxVal.y), maxVal.z);

                return (tFar >= tNear && tFar > 0.0);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = ws;
                output.positionCS = TransformWorldToHClip(ws);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 rayOrigin = _WorldSpaceCameraPos;
                float3 rayDir = normalize(input.positionWS - rayOrigin);
                float time = _Time.y;

                float3 boxMin = _VolumeMin.xyz;
                float3 boxMax = _VolumeMax.xyz;

                float tNear, tFar;
                if (!intersectBox(rayOrigin, rayDir, boxMin, boxMax, tNear, tFar))
                {
                    discard;
                }

                tNear = max(tNear, 0.1);
                float rayLength = tFar - tNear;
                if (rayLength <= 0.01) discard;

                int numSteps = (int)_RaySteps;
                float stepSize = rayLength / (float)numSteps;
                float jitter = hash31(input.positionWS * 100.0 + _Time.x) * 0.5;

                float3 accumulatedColor = float3(0, 0, 0);
                float transmittance = 1.0;
                float3 sunDir = normalize(float3(-0.35, 0.85, -0.40));

                for (int i = 0; i < numSteps; i++)
                {
                    float t = tNear + stepSize * (float(i) + jitter);
                    float3 samplePos = rayOrigin + rayDir * t;

                    float density = sampleCloudDensity3D(samplePos, time);
                    if (density > 0.005)
                    {
                        float lightSample = sampleCloudDensity3D(samplePos + sunDir * 0.45, time);
                        float lightFactor = saturate(1.0 - (lightSample * _Absorption));

                        float3 stepCol = lerp(_DeepColor.rgb, _MistyColor.rgb, smoothstep(0.0, 0.5, lightFactor));
                        stepCol = lerp(stepCol, _HighlightColor.rgb, smoothstep(0.5, 1.0, lightFactor));

                        float opticalThickness = density * stepSize * 0.85;
                        accumulatedColor += stepCol * opticalThickness * transmittance;
                        transmittance *= exp(-opticalThickness);

                        if (transmittance < 0.015) break;
                    }
                }

                float finalAlpha = 1.0 - transmittance;
                if (finalAlpha <= 0.002) discard;

                return half4(accumulatedColor, saturate(finalAlpha));
            }
            ENDHLSL
        }
    }

    // Built-in Render Pipeline Fallback
    SubShader
    {
        Tags 
        { 
            "Queue" = "Transparent+100" 
            "RenderType" = "Transparent" 
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Front

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            float4 _DeepColor;
            float4 _MistyColor;
            float4 _HighlightColor;
            float _RaySteps;
            float _PuffScale3D;
            float _DetailScale3D;
            float _Fluffiness;
            float _PuffMorphSpeed;
            float4 _WindDrift3D;
            float _FogDensity;
            float _Absorption;
            float _MinY;
            float _MaxY;
            float4 _BoardHalfSize;
            float4 _VolumeMin;
            float4 _VolumeMax;
            float _InnerFadeWidth;

            float hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(
                        lerp(hash31(i + float3(0,0,0)), hash31(i + float3(1,0,0)), u.x),
                        lerp(hash31(i + float3(0,1,0)), hash31(i + float3(1,1,0)), u.x),
                        u.y
                    ),
                    lerp(
                        lerp(hash31(i + float3(0,0,1)), hash31(i + float3(1,0,1)), u.x),
                        lerp(hash31(i + float3(0,1,1)), hash31(i + float3(1,1,1)), u.x),
                        u.y
                    ),
                    u.z
                );
            }

            float fbm3D(float3 p)
            {
                float v = 0.0;
                float a = 0.55;
                for (int i = 0; i < 3; i++)
                {
                    v += a * noise3D(p);
                    p = p * 2.18 + float3(1.2, 3.4, 5.6);
                    a *= 0.47;
                }
                return v;
            }

            float worley3D(float3 p, float morphTime)
            {
                float3 id = floor(p);
                float3 g = frac(p);
                float minDist = 1.0;

                for (int z = -1; z <= 1; z++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        for (int x = -1; x <= 1; x++)
                        {
                            float3 neighbor = float3(x, y, z);
                            float3 p3 = frac((id + neighbor) * float3(0.1031, 0.1030, 0.0973));
                            p3 += dot(p3, p3.yzx + 33.33);
                            float3 cellPoint = frac((p3.xxy + p3.yzz) * p3.zyx);
                            cellPoint = 0.5 + 0.38 * sin((morphTime * _PuffMorphSpeed) + 6.28318 * cellPoint);
                            float3 diff = neighbor + cellPoint - g;
                            minDist = min(minDist, length(diff));
                        }
                    }
                }
                return saturate(1.0 - minDist);
            }

            float sampleCloudDensity3D(float3 ws, float time)
            {
                float normalizedHeight = saturate((ws.y - _MinY) / max(0.1, (_MaxY - _MinY)));
                float heightProfile = smoothstep(0.0, 0.18, normalizedHeight) * smoothstep(1.0, 0.40, normalizedHeight);
                if (heightProfile <= 0.001) return 0.0;

                float2 d = max(abs(ws.xz) - _BoardHalfSize.xy, 0.0);
                float distFromBoard = length(d);

                float edgeMask = smoothstep(0.0, max(0.1, _InnerFadeWidth), distFromBoard);
                if (edgeMask <= 0.001) return 0.0;

                float maxRadius = max(_BoardHalfSize.x, _BoardHalfSize.y) + 35.0;
                float distFromCenter = length(ws.xz);
                float outerFade = smoothstep(maxRadius, maxRadius - 15.0, distFromCenter);
                edgeMask *= outerFade;
                if (edgeMask <= 0.001) return 0.0;

                float3 driftPosA = (ws * _PuffScale3D) + (_WindDrift3D.xyz * time);
                float3 driftPosB = (ws * _DetailScale3D) + (_WindDrift3D.zyx * time * 1.3);

                float w1 = worley3D(driftPosA, time);
                float pDetail = fbm3D(driftPosB);

                float combined = (w1 * 0.70) + (pDetail * 0.30);
                float cloudPuff = pow(saturate(combined), 1.0 / _Fluffiness);
                cloudPuff = smoothstep(0.16, 0.85, cloudPuff);

                return cloudPuff * heightProfile * edgeMask * _FogDensity;
            }

            bool intersectBox(float3 rayOrigin, float3 rayDir, float3 boxMin, float3 boxMax, out float tNear, out float tFar)
            {
                float3 invDir = 1.0 / (abs(rayDir) > 0.00001 ? rayDir : float3(0.00001, 0.00001, 0.00001));
                float3 t0 = (boxMin - rayOrigin) * invDir;
                float3 t1 = (boxMax - rayOrigin) * invDir;
                float3 tmin = min(t0, t1);
                float3 maxVal = max(t0, t1);

                tNear = max(max(tmin.x, tmin.y), tmin.z);
                tFar  = min(min(maxVal.x, maxVal.y), maxVal.z);

                return (tFar >= tNear && tFar > 0.0);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.positionWS = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.vertex = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 rayOrigin = _WorldSpaceCameraPos;
                float3 rayDir = normalize(i.positionWS - rayOrigin);
                float time = _Time.y;

                float3 boxMin = _VolumeMin.xyz;
                float3 boxMax = _VolumeMax.xyz;

                float tNear, tFar;
                if (!intersectBox(rayOrigin, rayDir, boxMin, boxMax, tNear, tFar)) discard;

                tNear = max(tNear, 0.1);
                float rayLength = tFar - tNear;
                if (rayLength <= 0.01) discard;

                int numSteps = (int)_RaySteps;
                float stepSize = rayLength / (float)numSteps;
                float jitter = hash31(i.positionWS * 100.0 + _Time.x) * 0.5;

                float3 accumulatedColor = float3(0, 0, 0);
                float transmittance = 1.0;
                float3 sunDir = normalize(float3(-0.35, 0.85, -0.40));

                for (int s = 0; s < numSteps; s++)
                {
                    float t = tNear + stepSize * (float(s) + jitter);
                    float3 samplePos = rayOrigin + rayDir * t;

                    float density = sampleCloudDensity3D(samplePos, time);
                    if (density > 0.005)
                    {
                        float lightSample = sampleCloudDensity3D(samplePos + sunDir * 0.45, time);
                        float lightFactor = saturate(1.0 - (lightSample * _Absorption));

                        float3 stepCol = lerp(_DeepColor.rgb, _MistyColor.rgb, smoothstep(0.0, 0.5, lightFactor));
                        stepCol = lerp(stepCol, _HighlightColor.rgb, smoothstep(0.5, 1.0, lightFactor));

                        float opticalThickness = density * stepSize * 0.85;
                        accumulatedColor += stepCol * opticalThickness * transmittance;
                        transmittance *= exp(-opticalThickness);

                        if (transmittance < 0.015) break;
                    }
                }

                return fixed4(accumulatedColor, saturate(1.0 - transmittance));
            }
            ENDCG
        }
    }
    FallBack "Sprites/Default"
}
