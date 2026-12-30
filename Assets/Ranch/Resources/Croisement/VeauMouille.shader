// LE VEAU QUI NAÎT (2026-12-30, Docs/Croisement.md, NaissanceVeau) : tout mouillé, brun, le même pour toutes les races ; il sèche tout seul, tout doucement,
// du dos vers les pattes, et sa vraie robe apparaît. Le rouge de chaque sommet : 0 mouillé, 1 sec. `_Coupe` (normale, distance) : ce qui est derrière ce plan du monde ne se
// dessine pas (la part du veau encore dans la vache) ; (0, 0, 0, 1) : rien n'est coupé.
Shader "Ranch/VeauMouille"
{
    Properties
    {
        _BaseMap ("Robe", 2D) = "white" {}
        _BaseColor ("Teinte", Color) = (1, 1, 1, 1)
        _Lissage ("Brillance, sec", Range(0, 1)) = 0.1
        _Poil ("Son poil (1) ou le reste (0)", Float) = 1
        _Mouille ("Couleur du poil mouillé", Color) = (0.27, 0.165, 0.1, 1)
        _Coupe ("Plan de coupe", Vector) = (0, 0, 0, 1)
        _Eclat ("Ce qu'on peut attraper (place, force)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _Mouille;
            float4 _Coupe;
            float4 _Eclat;
            half _Lissage;
            half _Poil;
        CBUFFER_END

        void Couper(float3 positionWS) { clip(dot(_Coupe.xyz, positionWS) + _Coupe.w); }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                nointerpolation half sec : TEXCOORD2;
                half fog : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.sec = input.color.r;
                output.fog = ComputeFogFactor(positions.positionCS.z);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                Couper(input.positionWS);
                half3 normale = normalize(input.normalWS);

                InputData donnees = (InputData)0;
                donnees.positionWS = input.positionWS;
                donnees.normalWS = normale;
                donnees.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                donnees.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                donnees.fogCoord = input.fog;
                donnees.bakedGI = SampleSH(normale);
                donnees.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                donnees.shadowMask = half4(1, 1, 1, 1);

                half3 robe = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                // mouillé : son poil est sombre et brun, avec un peu de sa vraie couleur dessous (sèche, elle s'éclaircit) ; le reste est seulement plus sombre
                half3 mouille = _Poil > 0.5 ? lerp(_Mouille.rgb * lerp(0.85, 1.15, input.uv.x), robe * 0.4, 0.35) : robe * 0.65;
                half sec = smoothstep(0.0, 1.0, input.sec);

                SurfaceData surface = (SurfaceData)0;
                half eclat = _Eclat.w * smoothstep(0.2, 0.04, distance(input.positionWS, _Eclat.xyz));
                surface.albedo = lerp(mouille, robe, sec) + eclat * half3(0.3, 0.22, 0.13);
                surface.smoothness = lerp(0.62, _Lissage, sec);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct AttributesOmbre { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct VaryingsOmbre { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            VaryingsOmbre vertOmbre(AttributesOmbre input)
            {
                VaryingsOmbre output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 directionLumiere = normalize(_LightPosition - output.positionWS);
            #else
                float3 directionLumiere = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(output.positionWS, normalWS, directionLumiere));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 fragOmbre(VaryingsOmbre input) : SV_Target { Couper(input.positionWS); return 0; }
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

            struct VaryingsProfondeur { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            VaryingsProfondeur vertProfondeur(float4 positionOS : POSITION)
            {
                VaryingsProfondeur output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half fragProfondeur(VaryingsProfondeur input) : SV_Target { Couper(input.positionWS); return input.positionCS.z; }
            ENDHLSL
        }
    }
}
