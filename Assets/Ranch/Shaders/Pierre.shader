// Les pierres du décor (Docs/Exterieur.md) : couleur des sommets (une couleur par facette) x grain, et relief (normal map), plaqués facette
// par facette (UV0). Le grain est enregistré à 0,8 pour « neutre » : x 1,25, comme le fil du bois. Éclairage URP complet, comme CouleurSommets.
// L'hiver (script Saison, _SaisonPoids.w) : la neige se pose sur les facettes tournées vers le ciel, des plus plates aux plus penchées, et fond au printemps.
Shader "Ranch/Pierre"
{
    Properties
    {
        _Grain ("Grain (gris, 0,8 = neutre)", 2D) = "white" {}
        _Relief ("Relief (normal map)", 2D) = "bump" {}
        _ForceGrain ("Force du grain", Range(0, 1)) = 1
        _ForceRelief ("Force du relief", Range(0, 2)) = 1
        _Lissage ("Brillance", Range(0, 1)) = 0.04
        [Header(Neige)]
        _Neige ("Neige", Color) = (0.87, 0.89, 0.91, 1)
        _SeuilNeige ("Pente limite (plus bas : plus de neige)", Range(0, 1)) = 0.5
        _VariationNeige ("Variation sur la pierre", Range(0, 1.5)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Grain_ST;
            float4 _Relief_ST;
            half _ForceGrain;
            half _ForceRelief;
            half _Lissage;
            half4 _Neige;
            half _SeuilNeige;
            half _VariationNeige;
        CBUFFER_END

        float4 _SaisonPoids;      // posé par le script Saison ; sans lui, jamais de neige
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Grain);  SAMPLER(sampler_Grain);
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                half4 color : TEXCOORD3;
                half fog : TEXCOORD4;
                float2 uv : TEXCOORD5;
                float3 positionOS : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hachage3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Bruit3(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hachage3(i), Hachage3(i + float3(1, 0, 0)), f.x), lerp(Hachage3(i + float3(0, 1, 0)), Hachage3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hachage3(i + float3(0, 0, 1)), Hachage3(i + float3(1, 0, 1)), f.x), lerp(Hachage3(i + float3(0, 1, 1)), Hachage3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normales = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = normales.normalWS;
                output.tangentWS = half4(normales.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.color = input.color;
                output.fog = ComputeFogFactor(positions.positionCS.z);
                output.uv = input.uv0;
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 n = normalize(input.normalWS);
                half3 t = normalize(input.tangentWS.xyz);
                half3 b = cross(n, t) * input.tangentWS.w;
                half3 relief = UnpackNormalScale(SAMPLE_TEXTURE2D(_Relief, sampler_Relief, input.uv), _ForceRelief);
                half3 normale = normalize(relief.x * t + relief.y * b + relief.z * n);

                half grain = SAMPLE_TEXTURE2D(_Grain, sampler_Grain, input.uv).r * 1.25;
                half3 albedo = input.color.rgb * lerp(1.0, grain, _ForceGrain);

                // sur la facette (n, sans le relief) : la neige suit les grandes formes de la pierre
                half hiver = saturate(_SaisonPoids.w);
                if (hiver > 0.001)
                {
                    float bruit = Bruit3(input.positionOS * 1.7) * 0.7 + Bruit3(input.positionOS * 4.3) * 0.3;
                    float seuil = lerp(1.5, _SeuilNeige, hiver);
                    half neige = smoothstep(seuil - 0.035, seuil + 0.035, n.y + (bruit - 0.5) * _VariationNeige);
                    albedo = lerp(albedo, _Neige.rgb, neige);
                    normale = normalize(lerp(normale, n, neige));
                }

                InputData donnees = (InputData)0;
                donnees.positionWS = input.positionWS;
                donnees.normalWS = normale;
                donnees.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                donnees.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                donnees.fogCoord = input.fog;
                donnees.vertexLighting = half3(0, 0, 0);
                donnees.bakedGI = SampleSH(normale);
                donnees.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                donnees.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = 0;
                surface.specular = half3(0, 0, 0);
                surface.smoothness = _Lissage;
                surface.occlusion = 1;
                surface.alpha = 1;

                half4 couleur = UniversalFragmentPBR(donnees, surface);
                couleur.rgb = MixFog(couleur.rgb, donnees.fogCoord);
                couleur.a = 1;
                return couleur;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertOmbre
            #pragma fragment fragOmbre
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct AttributesOmbre
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vertOmbre(AttributesOmbre input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 directionLumiere = normalize(_LightPosition - positionWS);
            #else
                float3 directionLumiere = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, directionLumiere));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 fragOmbre() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertProfondeur
            #pragma fragment fragProfondeur
            #pragma multi_compile_instancing

            struct AttributesProfondeur
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 vertProfondeur(AttributesProfondeur input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half fragProfondeur(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
}
