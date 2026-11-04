// Un matériau URP tout simple dont la couleur vient des SOMMETS du mesh (rgb, en linéaire), sans texture : celui du cheval (pelage, crins),
// dont le corps, la crinière et la queue n'ont pas d'UV (chaque facette a sa couleur, avec des dégradés aux chaussettes).
// Éclairage URP complet (lumière principale et ombres, lumières supplémentaires, brume) ; reçoit et projette des ombres ; fonctionne sur un
// SkinnedMeshRenderer (le skinning est fait avant le vertex shader). `_Cull` à Off pour les crins (des rubans visibles des deux côtés).
//
// Pelage non brossé (2026-10-27, `_AvecTeinte` = 1, posé par le script PelageModele, jamais par le matériau) : le FBX du cheval range dans
// ses UV (Blender, export_unity.py) :
//   - CORPS : UV0 = (teinte r, teinte g), UV1 = (teinte b, zone) : couleur non brossée = couleur des sommets x teinte, mélangée vers la
//     couleur des sommets (brossé) selon le désordre de la zone ;
//   - MÈCHES : UV0 = (tirage 0..1 de la mèche, 0), UV1 = (1, 10 + zone) : une mèche est dessinée tant que son tirage est sous le désordre
//     de sa zone (brosser la fait disparaître, mèche par mèche).
//   `_DesordreZones` = (encolure, dos, flancs, croupe), de 0 (brossé) à 1 (non brossé), pour le corps ; `_DesordreMeches`, la même chose
//   pour les mèches (figé pendant qu'on brosse une partie : elles ne partent que sous la brosse, voir PelageModele). Sans `_AvecTeinte`,
//   rien ne change.
Shader "Ranch/CouleurSommets"
{
    Properties
    {
        _Teinte ("Teinte (multiplie la couleur des sommets)", Color) = (1, 1, 1, 1)
        _Lissage ("Brillance", Range(0, 1)) = 0.12
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces visibles (Back : devant ; Off : des deux côtés)", Float) = 2
        [HideInInspector] _AvecTeinte ("Pelage non brossé (posé par PelageModele)", Float) = 0
        [HideInInspector] _DesordreZones ("Désordre par zone (encolure, dos, flancs, croupe)", Vector) = (1, 1, 1, 1)
        [HideInInspector] _DesordreMeches ("Désordre des mèches par zone", Vector) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Teinte;
            half _Lissage;
            half _AvecTeinte;
            float4 _DesordreZones;
            float4 _DesordreMeches;
        CBUFFER_END

        // Désordre de la zone codée dans uv1.y (0..3 pour le corps, 10..13 pour les mèches) : celui du corps, ou celui des mèches.
        float DesordreDeZone(float codeZone)
        {
            float z = codeZone > 9.5 ? codeZone - 10.0 : codeZone;
            float4 masque = float4(z < 0.5, abs(z - 1.0) < 0.5, abs(z - 2.0) < 0.5, z > 2.5);
            return dot(codeZone > 9.5 ? _DesordreMeches : _DesordreZones, masque);
        }

        // Une mèche brossée n'est pas dessinée.
        void CouperMecheBrossee(float2 uv0, float2 uv1)
        {
            if (_AvecTeinte > 0.5 && uv1.y > 9.5) clip(DesordreDeZone(uv1.y) - uv0.x);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                half fog : TEXCOORD3;
                float4 uv : TEXCOORD4;   // xy = uv0, zw = uv1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fog = ComputeFogFactor(positions.positionCS.z);
                output.uv = float4(input.uv0, input.uv1);
                return output;
            }

            half4 frag(Varyings input, bool faceAvant : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                CouperMecheBrossee(input.uv.xy, input.uv.zw);
                half3 normale = normalize(input.normalWS);
                if (!faceAvant) normale = -normale;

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

                half3 albedo = input.color.rgb * _Teinte.rgb;
                if (_AvecTeinte > 0.5 && input.uv.w < 9.5)   // le corps : teinte non brossée selon le désordre de sa zone, sauf là où la brosse est passée (alpha du sommet à 0)
                {
                    half3 teinte = half3(input.uv.x, input.uv.y, input.uv.z);
                    albedo *= lerp(half3(1, 1, 1), teinte, DesordreDeZone(input.uv.w) * input.color.a);
                }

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
            Cull [_Cull]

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
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsOmbre
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
            };

            VaryingsOmbre vertOmbre(AttributesOmbre input)
            {
                VaryingsOmbre output;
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
                output.positionCS = positionCS;
                output.uv = float4(input.uv0, input.uv1);
                return output;
            }

            half4 fragOmbre(VaryingsOmbre input) : SV_Target
            {
                CouperMecheBrossee(input.uv.xy, input.uv.zw);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertProfondeur
            #pragma fragment fragProfondeur
            #pragma multi_compile_instancing

            struct AttributesProfondeur
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsProfondeur
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
            };

            VaryingsProfondeur vertProfondeur(AttributesProfondeur input)
            {
                VaryingsProfondeur output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = float4(input.uv0, input.uv1);
                return output;
            }

            half fragProfondeur(VaryingsProfondeur input) : SV_Target
            {
                CouperMecheBrossee(input.uv.xy, input.uv.zw);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
