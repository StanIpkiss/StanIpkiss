// Les sapins du décor (Docs/Exterieur.md) : les branches sont des plaques découpées par l'alpha de _Masque, vues des deux côtés. _Masque ne porte
// pas de couleur : rouge = aiguilles, vert = écorce ; le rouge monte de la base au bout de chaque touffe. Les saisons sont des matériaux : seules
// les couleurs changent, jamais le maillage. Reprend le calcul des matériaux de Blender (City\Scripts\arbres.py).
//   _Mode 0 : couleur unie (printemps, été)
//   _Mode 1 : nuances (automne) : brun > rouille > orange selon le rouge, plus du bruit, plus clair vers le haut
//   _Mode 2 : givre (hiver) : le blanc se mêle aux aiguilles, sur le dessus des branches
//   _Mode 3 : couche de neige (pièce Neige_<arbre>) : la dentelure des aiguilles, couleur des sommets, seulement près de la nervure
//   _Mode 4 : suit la saison (script Saison, _SaisonPoids) : les quatre ci-dessus, mêlés selon le poids de chaque saison
// Une couche de neige avec _SuitSaison grandit avec le poids de l'hiver et disparaît avec lui.
Shader "Ranch/Sapin"
{
    Properties
    {
        _Masque ("Masque (rouge aiguilles, vert écorce, alpha découpe)", 2D) = "white" {}
        _Aiguilles ("Aiguilles", Color) = (0.28, 0.48, 0.27, 1)
        _Ecorce ("Écorce", Color) = (0.48, 0.42, 0.35, 1)
        [Enum(Unie, 0, Nuances, 1, Givre, 2, Couche de neige, 3, Suit la saison, 4)] _Mode ("Mode", Float) = 0
        _Decoupe ("Seuil de découpe", Range(0, 1)) = 0.5
        [Header(Suit la saison)]
        _AiguillesPrintemps ("Aiguilles au printemps", Color) = (0.43, 0.60, 0.31, 1)
        _AiguillesHiver ("Aiguilles en hiver", Color) = (0.30, 0.41, 0.42, 1)
        [Toggle] _SuitSaison ("Couche de neige : suit l'hiver", Float) = 0
        [Header(Automne)]
        _Nuance0 ("Nuance sombre", Color) = (0.36, 0.19, 0.10, 1)
        _Nuance1 ("Nuance 2", Color) = (0.50, 0.25, 0.11, 1)
        _Nuance2 ("Nuance 3", Color) = (0.66, 0.32, 0.13, 1)
        _Nuance3 ("Nuance claire", Color) = (0.82, 0.43, 0.17, 1)
        _VariationNuances ("Variation sur l'arbre", Range(0, 1.5)) = 0.75
        _EclairciHaut ("Éclairci vers le haut", Range(0, 1)) = 0.22
        _Hauteur ("Hauteur de référence (m)", Float) = 7
        [Header(Hiver)]
        _Neige ("Neige", Color) = (0.87, 0.89, 0.91, 1)
        _NeigeOmbre ("Neige à l'ombre", Color) = (0.76, 0.81, 0.84, 1)
        _SeuilNeige ("Quantité de givre", Range(0, 1.5)) = 0.74
        _DouceurNeige ("Douceur du bord", Range(0.01, 0.5)) = 0.12
        _VariationNeige ("Variation sur l'arbre", Range(0, 1.5)) = 0.45
        _Poudre ("Force de la poudre", Range(0, 1)) = 0.75
        _Givre ("Blanc mêlé aux aiguilles", Range(0, 1)) = 0.18
        [Header(Couche de neige)]
        _SeuilCouche ("Quantité de neige", Range(0, 2)) = 0.88
        _VariationCouche ("Variation sur l'arbre", Range(0, 1.5)) = 0.7
    }
    SubShader
    {
        // DisableBatching (2026-11-08) : le vent (Ventiler) lit la position DANS l'arbre (positionOS) ; un arbre fusionné par le regroupement statique
        // n'a plus de repère à lui (positionOS = position sur la carte, jusqu'à 1 000 m) : les branches partaient à des kilomètres (nappes vertes en jeu).
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "DisableBatching" = "True" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Masque_ST;
            half4 _Aiguilles;
            half4 _Ecorce;
            half _Mode;
            half _Decoupe;
            half4 _Nuance0;
            half4 _Nuance1;
            half4 _Nuance2;
            half4 _Nuance3;
            half _VariationNuances;
            half _EclairciHaut;
            float _Hauteur;
            half4 _Neige;
            half4 _NeigeOmbre;
            half _SeuilNeige;
            half _DouceurNeige;
            half _VariationNeige;
            half _Poudre;
            half _Givre;
            half _SeuilCouche;
            half _VariationCouche;
            half4 _AiguillesPrintemps;
            half4 _AiguillesHiver;
            half _SuitSaison;
        CBUFFER_END

        float4 _SaisonPoids;      // posé par le script Saison : x printemps, y été, z automne, w hiver
        float4 _Vent;             // posé par le script Vent : x temps, y force, z appui
        float4 _VentDirection;

        // Le déplacement du vent (en mètres, dans le monde). Le tronc plie en carré de la hauteur, le pied ne bouge pas ; les branches battent en carré de leur
        // distance au tronc, chacune avec sa phase. La rafale dépend de la position sur la carte : la même vague que dans l'herbe. Commun aux passes (ombres
        // comprises) et à la couche de neige, qui reste collée aux branches. force^0,6 : un arbre résiste ; + 0,5 sur les branches : on les voit bouger au vent calme.
        float3 Ventiler(float3 positionOS)
        {
            if (_Vent.y <= 0.0) return 0;
            float3 origine = TransformObjectToWorld(float3(0, 0, 0));
            float2 d = _VentDirection.xz;
            float niveau = pow(_Vent.y, 0.6);
            float r = sin(dot(origine.xz, d) / 9.0 - _Vent.x) * 0.5 + 0.5;
            float rafale = r * r;
            float balance = sin(_Vent.x * 1.7 + origine.x) * 0.12;
            float h = max(positionOS.y, 0.0) / _Hauteur;
            float fleche = h * h * _Hauteur * 0.02 * niveau * (_Vent.z + 1.2 * rafale + balance);
            float souple = dot(positionOS.xz, positionOS.xz) * 0.035 * (niveau + 0.5);
            float bat = sin(_Vent.x * 3.1 + positionOS.x * 1.7 + positionOS.z * 1.3 + positionOS.y * 2.0) * 0.25 + rafale * 0.6;
            float bond = sin(_Vent.x * 2.3 + positionOS.y * 3.0 + positionOS.x * 2.0) * souple * 0.3;
            float pousse = fleche + souple * bat;
            return float3(d.x * pousse, bond - souple * rafale * 0.35, d.y * pousse);
        }

        // Sans script Saison dans la scène : l'été.
        float4 PoidsSaison() { return dot(_SaisonPoids, 1.0) > 0.5 ? _SaisonPoids : float4(0, 1, 0, 0); }

        // Une couche de neige qui suit l'hiver, hors de l'hiver (2026-11-10) : tous ses sommets au même point, rien n'est dessiné (ni pixels, ni
        // ombres). Sur les sapins du terrain (Unity dessine tout le prefab, NeigeSapins ne peut pas éteindre la couche), elle ne coûte presque rien.
        float4 SansNeigeHorsHiver(float4 positionCS)
        {
            return (_Mode > 2.5 && _Mode < 3.5 && _SuitSaison > 0.5 && PoidsSaison().w < 0.001) ? float4(0, 0, 0, 1) : positionCS;
        }

        TEXTURE2D(_Masque);
        SAMPLER(sampler_Masque);

        float Hachage3(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        // Un bruit doux, autour de 0,5 (comme le bruit de Blender).
        float Bruit3(float3 p)
        {
            float3 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hachage3(i), Hachage3(i + float3(1, 0, 0)), f.x), lerp(Hachage3(i + float3(0, 1, 0)), Hachage3(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hachage3(i + float3(0, 0, 1)), Hachage3(i + float3(1, 0, 1)), f.x), lerp(Hachage3(i + float3(0, 1, 1)), Hachage3(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        float BruitFbm(float3 p)
        {
            return Bruit3(p) * 0.6 + Bruit3(p * 2.03 + 11.0) * 0.28 + Bruit3(p * 4.1 + 23.0) * 0.12;
        }

        // Ce qui n'est pas dessiné : hors des aiguilles et, pour la couche de neige, hors de la nervure. Commun aux passes : les ombres ont la même découpe.
        void Couper(float2 uv, float3 positionOS, half4 masque)
        {
            clip(masque.a - _Decoupe);
            if (_Mode > 2.5 && _Mode < 3.5)    // seulement la couche de neige : le mode 4 (suit la saison) perdrait son tronc et le bout de ses branches
            {
                float t = (uv.y - 0.5) / 0.48;
                float c = abs(uv.x - 0.25) / 0.22;
                float valeur = t + c * 0.35 + (BruitFbm(positionOS * 2.4) - 0.5) * _VariationCouche + (Bruit3(float3(uv * 34.0, 0)) - 0.5) * 0.5;
                float seuil = _SuitSaison > 0.5 ? lerp(-1.0, _SeuilCouche, PoidsSaison().w) : _SeuilCouche;
                clip(seuil - valeur);
                clip(masque.r - 0.04);
                clip(0.3 - masque.g);
            }
        }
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                half fog : TEXCOORD3;
                float2 uv : TEXCOORD4;
                float3 positionOS : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz) + Ventiler(input.positionOS.xyz);
                output.positionCS = SansNeigeHorsHiver(TransformWorldToHClip(positionWS));
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.uv = input.uv0;
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half3 Nuances(half valeur)
            {
                if (valeur < 0.76) return lerp(_Nuance0.rgb, _Nuance1.rgb, saturate((valeur - 0.58) / 0.18));
                if (valeur < 0.90) return lerp(_Nuance1.rgb, _Nuance2.rgb, (valeur - 0.76) / 0.14);
                return lerp(_Nuance2.rgb, _Nuance3.rgb, saturate((valeur - 0.90) / 0.10));
            }

            half3 Base(half3 aiguillesCouleur, half4 masque) { return aiguillesCouleur * masque.r + _Ecorce.rgb * masque.g; }

            half3 Automne(half3 base, half4 masque, half aiguilles, float3 positionOS)
            {
                float bruit = BruitFbm(positionOS * 1.6);
                half valeur = masque.r + (bruit - 0.5) * _VariationNuances + saturate(positionOS.y / _Hauteur) * _EclairciHaut;
                return lerp(base, Nuances(valeur), aiguilles);
            }

            half3 Hiver(half3 base, half4 masque, half aiguilles, float3 positionOS, half3 normale)
            {
                float bruit = BruitFbm(positionOS * 1.4);
                half valeur = masque.r + (bruit - 0.5) * _VariationNeige;
                half couvert = 1 - smoothstep(_SeuilNeige - _DouceurNeige, _SeuilNeige + _DouceurNeige, valeur);
                half dessus = smoothstep(-0.1, 0.35, normale.y);
                half3 givre = lerp(base, _NeigeOmbre.rgb, aiguilles * _Givre);
                half3 blanc = lerp(_NeigeOmbre.rgb, _Neige.rgb, smoothstep(0.35, 0.65, bruit));
                return lerp(givre, blanc, couvert * dessus * aiguilles * _Poudre);
            }

            half4 frag(Varyings input, bool faceAvant : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 masque = SAMPLE_TEXTURE2D(_Masque, sampler_Masque, input.uv);
                Couper(input.uv, input.positionOS, masque);

                half3 normale = normalize(input.normalWS);
                if (!faceAvant) normale = -normale;

                half aiguilles = (masque.g < 0.3 && masque.r > 0.04) ? 1 : 0;
                half3 albedo = Base(_Aiguilles.rgb, masque);
                if (_Mode > 3.5)
                {
                    float4 p = PoidsSaison();
                    albedo = Base(_AiguillesPrintemps.rgb, masque) * p.x + Base(_Aiguilles.rgb, masque) * p.y;
                    if (p.z > 0.001) albedo += Automne(Base(_Aiguilles.rgb, masque), masque, aiguilles, input.positionOS) * p.z;
                    if (p.w > 0.001) albedo += Hiver(Base(_AiguillesHiver.rgb, masque), masque, aiguilles, input.positionOS, normale) * p.w;
                }
                else if (_Mode > 2.5)
                    albedo = input.color.rgb;
                else if (_Mode > 1.5)
                    albedo = Hiver(albedo, masque, aiguilles, input.positionOS, normale);
                else if (_Mode > 0.5)
                    albedo = Automne(albedo, masque, aiguilles, input.positionOS);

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
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsOmbre
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
            };

            VaryingsOmbre vertOmbre(AttributesOmbre input)
            {
                VaryingsOmbre output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz) + Ventiler(input.positionOS.xyz);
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
                output.positionCS = SansNeigeHorsHiver(positionCS);
                output.uv = input.uv0;
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 fragOmbre(VaryingsOmbre input) : SV_Target
            {
                Couper(input.uv, input.positionOS, SAMPLE_TEXTURE2D(_Masque, sampler_Masque, input.uv));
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

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertProfondeur
            #pragma fragment fragProfondeur
            #pragma multi_compile_instancing

            struct AttributesProfondeur
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct VaryingsProfondeur
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
            };

            VaryingsProfondeur vertProfondeur(AttributesProfondeur input)
            {
                VaryingsProfondeur output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = SansNeigeHorsHiver(TransformWorldToHClip(TransformObjectToWorld(input.positionOS.xyz) + Ventiler(input.positionOS.xyz)));
                output.uv = input.uv0;
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half fragProfondeur(VaryingsProfondeur input) : SV_Target
            {
                Couper(input.uv, input.positionOS, SAMPLE_TEXTURE2D(_Masque, sampler_Masque, input.uv));
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
