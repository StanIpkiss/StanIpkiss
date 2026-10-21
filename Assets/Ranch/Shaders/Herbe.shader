// L'herbe de la carte : des touffes en 3D (des brins effilés, posés par le terrain en instances). La couleur vient des
// sommets du mesh (rgb : la teinte du brin, du pied à la pointe ; alpha : la hauteur, 0 au pied, 1 en haut).
// Le vent couche les pointes : des rafales qui passent sur la prairie et un léger frémissement ; le pied ne bouge pas.
// Éclairage doux (les brins sont éclairés comme le dessus d'un tapis d'herbe), ombres reçues, lumière qui traverse les
// brins à contre-jour, pied plus sombre, brume. Chaque touffe a sa teinte, un peu différente de ses voisines.
Shader "Ranch/Herbe"
{
    Properties
    {
        _Teinte ("Teinte", Color) = (1, 1, 1, 1)
        _Luminosite ("Luminosité", Range(0, 2)) = 0.85
        _ForceVent ("Force du vent (m de pointe couchée)", Float) = 0.12
        _VitesseVent ("Vitesse des rafales", Float) = 1.3
        _TailleRafales ("Taille des rafales (m)", Float) = 9
        _DirectionVent ("Direction du vent (x, z)", Vector) = (1, 0, 0.35, 0)
        _Translucidite ("Lumière à travers les brins (contre-jour)", Range(0, 1)) = 0.4
        _VariationCouleur ("Variation de teinte d'une touffe à l'autre", Range(0, 0.5)) = 0.15
        _TeintePlaques ("Teinte des plaques (herbe plus verte par endroits)", Color) = (0.72, 0.95, 0.5, 1)
        _PartPlaques ("Force des plaques", Range(0, 1)) = 0.45
        _TaillePlaques ("Taille des plaques (m)", Float) = 22
        _OmbrePied ("Luminosité du pied (sous les autres brins)", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Herbe"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Teinte;
                half _Luminosite;
                float _ForceVent;
                float _VitesseVent;
                float _TailleRafales;
                float4 _DirectionVent;
                half _Translucidite;
                half _VariationCouleur;
                half _OmbrePied;
                half4 _TeintePlaques;
                half _PartPlaques;
                float _TaillePlaques;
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
            };

            float Hachage(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            // Un bruit doux (0 à 1) : des valeurs au hasard sur une grille, lissées entre elles.
            float BruitDoux(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hachage(i), b = Hachage(i + float2(1, 0)), c = Hachage(i + float2(0, 1)), d = Hachage(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes entree)
            {
                Varyings sortie;
                UNITY_SETUP_INSTANCE_ID(entree);
                float3 origine = TransformObjectToWorld(float3(0, 0, 0));
                float3 p = TransformObjectToWorld(entree.positionOS.xyz);

                // Le vent : une onde de rafales qui avance sur la prairie, et un frémissement propre à chaque touffe.
                half hauteur = entree.color.a;
                float2 direction = normalize(_DirectionVent.xz + float2(0.0001, 0));
                float t = _Time.y * _VitesseVent;
                float rafale = sin(dot(origine.xz, direction) / max(_TailleRafales, 0.01) - t) * 0.5 + 0.5;
                rafale *= rafale;
                float fremissement = sin(t * 3.1 + origine.x * 1.7 + origine.z * 1.3 + p.y * 4.0) * 0.25;
                float couche = hauteur * hauteur * _ForceVent;
                p.xz += direction * couche * (0.3 + 1.2 * rafale + fremissement);
                p.y -= couche * 0.3 * rafale;

                sortie.positionWS = p;
                sortie.positionCS = TransformWorldToHClip(p);
                sortie.normalWS = TransformObjectToWorldNormal(entree.normalOS);
                half variation = (Hachage(origine.xz) - 0.5) * 2.0 * _VariationCouleur;
                // Des plaques d'herbe plus verte dans la prairie dorée (de la taille d'un jardin), aux bords fondus.
                half plaque = smoothstep(0.45, 0.8, BruitDoux(origine.xz / max(_TaillePlaques, 0.1))) * _PartPlaques;
                half3 teinte = lerp(entree.color.rgb, entree.color.rgb * _TeintePlaques.rgb, plaque);
                sortie.color = half4(teinte * _Teinte.rgb * (1.0 + variation), hauteur);
                sortie.fog = ComputeFogFactor(sortie.positionCS.z);
                return sortie;
            }

            half4 frag(Varyings entree) : SV_Target
            {
                Light soleil = GetMainLight(TransformWorldToShadowCoord(entree.positionWS));
                half3 normale = normalize(entree.normalWS);
                half ombre = soleil.shadowAttenuation;
                // Éclairé à peu près comme le sol autour (sinon l'herbe brille et ses pointes tournent au blanc), un peu
                // enveloppant : les brins de profil restent éclairés.
                half diffus = saturate(dot(normale, soleil.direction)) * 0.75 + 0.25;
                half3 lumiere = soleil.color * ombre * diffus;
                // À contre-jour, la lumière traverse les pointes.
                half3 versCamera = GetWorldSpaceNormalizeViewDir(entree.positionWS);
                half traverse = pow(saturate(dot(versCamera, -soleil.direction)), 4.0) * _Translucidite * entree.color.a;
                lumiere += soleil.color * ombre * traverse;
                half3 ambiante = SampleSH(half3(0, 1, 0)) * 0.8;
                half pied = lerp(_OmbrePied, 1.0, entree.color.a);
                half3 couleur = entree.color.rgb * (lumiere + ambiante) * pied * _Luminosite;
                return half4(MixFog(couleur, entree.fog), 1);
            }
            ENDHLSL
        }
    }
}
