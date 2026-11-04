// Le matériau unique des maisons et du mobilier faits dans Blender (2026-10-31, voir Docs/Maisons.md) : le joueur choisit une couleur par
// zone (murs, encadrements, porte, tissu, meuble, métal) sans changer de maillage.
// Ce que le FBX range dans chaque sommet (Blender, Commun/Scripts/export_unity.py) :
//   couleur des sommets (linéaire) : la couleur de la face telle qu'elle est faite dans Blender (sert aux faces fixes : pierres, bardeaux...)
//   UV0 : fil du bois (texture _FilBois / _FilLisse)
//   UV1 : libre (réservée aux lightmaps)
//   UV2 : (zone, nuance)  zone 0 = fixe, 1 murs, 2 encadrements, 3 porte, 4 tissu, 5 meuble, 6 métal ; nuance = colonne de la palette
//   UV3 : (variation, famille)  variation = écart propre à la planche (1 = la palette telle quelle) ; famille 0 bois, 1 métal,
//         2 pierre, 4 boiserie (fil sans nœud), 5 tissu, 6 lumière (émissive). Le verre (3) a son propre matériau (Ranch/Verre).
// _Palette : image 8 x 8, pixel (nuance, zone), en sRGB ; CouleursPersonnalisables en donne une par objet (MaterialPropertyBlock).
Shader "Ranch/Personnalisable"
{
    Properties
    {
        _Palette ("Palette (rangée = zone, colonne = nuance)", 2D) = "gray" {}
        _FilBois ("Fil du bois (planches)", 2D) = "white" {}
        _FilLisse ("Fil du bois sans nœud (boiseries, meubles)", 2D) = "white" {}
        _ForceFil ("Force du fil (1,25 : la texture est enregistrée à 0,8 pour « neutre »)", Float) = 1.25
        _ForceLumiere ("Éclat des ampoules et flammes", Float) = 3
        _Saturation ("Saturation (0,66 : comme l'aperçu de Blender en AgX)", Range(0, 1.5)) = 0.66
        _Lissage ("Brillance du bois et de la pierre", Range(0, 1)) = 0.08
        _LissageMetal ("Brillance du métal", Range(0, 1)) = 0.38
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Palette_TexelSize;
            half _ForceFil;
            half _ForceLumiere;
            half _Saturation;
            half _Lissage;
            half _LissageMetal;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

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

            TEXTURE2D(_Palette);
            TEXTURE2D(_FilBois);  SAMPLER(sampler_FilBois);
            TEXTURE2D(_FilLisse); SAMPLER(sampler_FilLisse);
            SamplerState sPointClamp;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float2 uv2 : TEXCOORD2;
                float2 uv3 : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                half fog : TEXCOORD3;
                float2 uv0 : TEXCOORD4;
                nointerpolation float4 zone : TEXCOORD5;   // zone, nuance, variation, famille (constants sur une face)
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
                output.uv0 = input.uv0;
                output.zone = float4(input.uv2, input.uv3);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float zone = round(input.zone.x), nuance = round(input.zone.y), famille = round(input.zone.w);
                half3 albedo = input.color.rgb;
                if (zone > 0.5)
                {
                    // Comme dans Blender : la couleur des sommets y est convertie deux fois (sRGB -> linéaire), plus sombre et plus
                    // saturée que la valeur choisie ; on fait la même chose pour la palette, sinon les zones sortaient deux fois plus
                    // claires que les pièces fixes (mesuré le 2026-10-31 : mur 0,66 au lieu de 0,29).
                    float2 pixel = float2((nuance + 0.5) / 8.0, (zone + 0.5) / 8.0);
                    half3 p = SAMPLE_TEXTURE2D_LOD(_Palette, sPointClamp, pixel, 0).rgb * pow(max(input.zone.z, 0.0), 2.2);
                    albedo = lerp(pow((p + 0.055) / 1.055, 2.4), p / 12.92, step(p, 0.04045));
                }
                // l'aperçu de Blender (AgX) désature : saturation 0,66 mesurée sur les pierres
                half luminance = dot(albedo, half3(0.2126, 0.7152, 0.0722));
                albedo = max(lerp(luminance.xxx, albedo, _Saturation), 0);
                if (abs(famille) < 0.5) albedo *= SAMPLE_TEXTURE2D(_FilBois, sampler_FilBois, input.uv0).rgb * _ForceFil;
                else if (abs(famille - 4.0) < 0.5) albedo *= SAMPLE_TEXTURE2D(_FilLisse, sampler_FilLisse, input.uv0).rgb * _ForceFil;
                bool metal = abs(famille - 1.0) < 0.5;
                bool lumiere = abs(famille - 6.0) < 0.5;

                half3 normale = normalize(input.normalWS);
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
                surface.metallic = metal ? 0.25 : 0.0;
                surface.specular = half3(0, 0, 0);
                surface.smoothness = metal ? _LissageMetal : _Lissage;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.emission = lumiere ? albedo * _ForceLumiere : half3(0, 0, 0);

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
            Cull Back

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
            Cull Back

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
