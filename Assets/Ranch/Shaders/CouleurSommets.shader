// Un matériau URP tout simple dont la couleur vient des SOMMETS du mesh (rgb, en linéaire), sans texture : celui du cheval (pelage, crins),
// dont le corps, la crinière et la queue n'ont pas d'UV (chaque facette a sa couleur, avec des dégradés aux chaussettes).
// Éclairage URP complet (lumière principale et ombres, lumières supplémentaires, brume) ; reçoit et projette des ombres ; fonctionne sur un
// SkinnedMeshRenderer (le skinning est fait avant le vertex shader). `_Cull` à Off pour les crins (des rubans visibles des deux côtés).
Shader "Ranch/CouleurSommets"
{
    Properties
    {
        _Teinte ("Teinte (multiplie la couleur des sommets)", Color) = (1, 1, 1, 1)
        _Lissage ("Brillance", Range(0, 1)) = 0.12
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces visibles (Back : devant ; Off : des deux côtés)", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Teinte;
                half _Lissage;
            CBUFFER_END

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
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fog = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 frag(Varyings input, bool faceAvant : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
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

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = input.color.rgb * _Teinte.rgb;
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct AttributesOmbre
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsOmbre
            {
                float4 positionCS : SV_POSITION;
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
                return output;
            }

            half4 fragOmbre(VaryingsOmbre input) : SV_Target
            {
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half fragProfondeur(VaryingsProfondeur input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
