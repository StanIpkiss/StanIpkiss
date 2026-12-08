// LA CANOPÉE DES COLLINES (2026-12-08, Docs/Exterieur.md « Forêt des collines ») : une nappe de forêt à grandes facettes qui suit la colline, avec la
// pointe de chaque sapin au-dessus, à la place des vrais sapins là où le joueur ne va jamais. Pas de texture, pas de découpe : un maillage plein,
// très bon marché. Les couleurs sont celles des sapins (recopiées de M_Sapin_Saisons à la création du matériau) et suivent la saison (_SaisonPoids) :
// printemps, été, nuances d'automne, hiver avec la neige sur les facettes tournées vers le ciel.
// Couleur des sommets (posée par le générateur, la même sur les 3 sommets d'une facette) : rgb = clarté de la facette ÷ 1,2 (0,7 à 0,95),
// a = un hasard par facette (la nuance d'automne, la neige plus ou moins prise).
Shader "Ranch/ForetCanopee"
{
    Properties
    {
        _AiguillesPrintemps ("Aiguilles au printemps", Color) = (0.43, 0.60, 0.31, 1)
        _Aiguilles ("Aiguilles (été)", Color) = (0.28, 0.48, 0.27, 1)
        _AiguillesHiver ("Aiguilles en hiver", Color) = (0.30, 0.41, 0.42, 1)
        _Nuance0 ("Automne : nuance sombre", Color) = (0.36, 0.19, 0.10, 1)
        _Nuance1 ("Automne : nuance 2", Color) = (0.50, 0.25, 0.11, 1)
        _Nuance2 ("Automne : nuance 3", Color) = (0.66, 0.32, 0.13, 1)
        _Nuance3 ("Automne : nuance claire", Color) = (0.82, 0.43, 0.17, 1)
        _Neige ("Neige", Color) = (0.87, 0.89, 0.91, 1)
        _Luminosite ("Luminosité (un vrai sapin est plus sombre que sa couleur : ombre entre les branches)", Range(0.2, 1.5)) = 0.86
        _NeigeDessus ("Hiver : neige sur le dessus", Range(0, 1)) = 0.7
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _AiguillesPrintemps;
            half4 _Aiguilles;
            half4 _AiguillesHiver;
            half4 _Nuance0;
            half4 _Nuance1;
            half4 _Nuance2;
            half4 _Nuance3;
            half4 _Neige;
            half _Luminosite;
            half _NeigeDessus;
        CBUFFER_END

        float4 _SaisonPoids;      // posé par le script Saison : x printemps, y été, z automne, w hiver

        // Sans script Saison dans la scène : l'été.
        float4 PoidsSaison() { return dot(_SaisonPoids, 1.0) > 0.5 ? _SaisonPoids : float4(0, 1, 0, 0); }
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half3 Automne(half hasard)
            {
                if (hasard < 0.33) return lerp(_Nuance0.rgb, _Nuance1.rgb, hasard / 0.33);
                if (hasard < 0.66) return lerp(_Nuance1.rgb, _Nuance2.rgb, (hasard - 0.33) / 0.33);
                return lerp(_Nuance2.rgb, _Nuance3.rgb, (hasard - 0.66) / 0.34);
            }

            half4 frag(Varyings input, bool faceAvant : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 normale = normalize(input.normalWS);
                if (!faceAvant) normale = -normale;

                float4 p = PoidsSaison();
                half hasard = input.color.a;
                half3 albedo = _AiguillesPrintemps.rgb * p.x + _Aiguilles.rgb * p.y + Automne(hasard) * p.z + _AiguillesHiver.rgb * p.w;
                albedo *= input.color.rgb * _Luminosite;
                // l'hiver : la neige prend sur les facettes tournées vers le ciel (plus ou moins selon la facette)
                half dessus = smoothstep(0.25, 0.7, normale.y) * saturate(0.55 + hasard);
                albedo = lerp(albedo, _Neige.rgb, dessus * _NeigeDessus * p.w);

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
                surface.smoothness = 0.03;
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

            struct VaryingsProfondeur
            {
                float4 positionCS : SV_POSITION;
            };

            VaryingsProfondeur vertProfondeur(AttributesProfondeur input)
            {
                VaryingsProfondeur output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformWorldToHClip(TransformObjectToWorld(input.positionOS.xyz));
                return output;
            }

            half fragProfondeur(VaryingsProfondeur input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }
    }
}
