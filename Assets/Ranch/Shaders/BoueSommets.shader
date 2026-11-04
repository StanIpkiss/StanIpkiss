// La saleté sur la peau du cheval (Salissure) : une copie du maillage animé, dessinée par-dessus le corps. Le corps n'a pas d'UV : tout se calcule au pixel depuis la position
// de repos (TEXCOORD3, en mètres dans le repère du cheval : elle reste collée à la peau). D'après la référence de Benjamin (2026-11-04) : de la POUSSIÈRE, pas des plaques :
//  - un voile mat et grainé, plus clair que la robe, dense sous le ventre et en bas de la croupe, qui s'efface en montant ;
//  - sur les pattes (sous _HautPattes), une poussière claire et mouchetée, avec son fondu vers le genou ;
//  - de rares griffures fines sur les flancs.
// couleur.a : la quantité de saleté du sommet (0 : rien, lavé) ; couleur.rgb (en linéaire) : la teinte de la matière ; _Lustre : le luisant de la boue humide.
Shader "Ranch/BoueSommets"
{
    Properties
    {
        _BumpMap ("Relief", 2D) = "bump" {}
        _Relief ("Force du relief", Range(0, 3)) = 0.5
        _Lustre ("Lustre", Range(0, 1)) = 0.1
        _HautPattes ("Haut de la poussière sur les pattes (m)", Float) = 0.5
        _BasCorps ("Bas du corps (m)", Float) = 0.8
        _Grain ("Finesse du grain (par mètre)", Float) = 34
        _Clair ("Clarté de la poussière", Range(0.5, 5)) = 2.6
        _Griffures ("Force des griffures", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            // Juste devant la peau, qui est le même maillage.
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BumpMap);
            SamplerState sampler_boue_linear_repeat;
            CBUFFER_START(UnityPerMaterial)
                float4 _BumpMap_ST;
                float _Relief;
                float _Lustre;
                float _HautPattes;
                float _BasCorps;
                float _Grain;
                float _Clair;
                float _Griffures;
            CBUFFER_END

            struct Entree
            {
                float4 position : POSITION;
                float3 normale : NORMAL;
                float3 repos : TEXCOORD3;
                half4 couleur : COLOR;
            };

            struct Sortie
            {
                float4 position : SV_POSITION;
                float3 normale : TEXCOORD0;
                float3 repos : TEXCOORD1;
                float3 monde : TEXCOORD2;
                half4 couleur : COLOR;
            };

            Sortie Sommet(Entree e)
            {
                Sortie s;
                s.position = TransformObjectToHClip(e.position.xyz);
                s.monde = TransformObjectToWorld(e.position.xyz);
                s.normale = TransformObjectToWorldNormal(e.normale);
                s.repos = e.repos;
                s.couleur = e.couleur;
                return s;
            }

            float Hasard(float3 c)
            {
                return frac(sin(dot(c, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }

            // Un bruit doux, de 0 à 1.
            float Bruit(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hasard(i), Hasard(i + float3(1, 0, 0)), f.x),
                                 lerp(Hasard(i + float3(0, 1, 0)), Hasard(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hasard(i + float3(0, 0, 1)), Hasard(i + float3(1, 0, 1)), f.x),
                                 lerp(Hasard(i + float3(0, 1, 1)), Hasard(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            half4 Pixel(Sortie s) : SV_Target
            {
                half quantite = s.couleur.a;
                if (quantite <= 0.01) discard;
                float3 n = normalize(s.normale);
                float3 r = s.repos;

                // Le grain, à trois échelles : les nappes, le moucheté, la poussière fine.
                half nappes = Bruit(r * 4.5 + 3.1);
                half mouchete = Bruit(r * _Grain * 0.35 + 7.7);
                half fin = Bruit(r * _Grain + 1.3);
                half grain = nappes * 0.45 + mouchete * 0.35 + fin * 0.2;

                // Où elle se pose : au pixel (de grandes facettes, calculé au sommet, ça fait des dents). Les pattes, jusqu'à un bord irrégulier.
                half bordPattes = _HautPattes + (nappes - 0.5) * 0.14;
                half pattes = 1.0 - smoothstep(bordPattes - 0.09, bordPattes + 0.09, r.y);
                half estPatte = 1.0 - smoothstep(_BasCorps - 0.08, _BasCorps + 0.02, r.y);
                half hauteur = saturate((r.y - _BasCorps) / 0.7);
                half corps = lerp(1.2, 0.1, pow(hauteur, 0.65)) + saturate(-n.y) * 0.5 + (r.z < -0.3 ? 0.15 * (1.0 - hauteur) : 0.0);
                half place = lerp(corps, pattes * 1.25, estPatte);

                // Le voile : il part du grain et se referme avec la quantité. Toujours fondu, jamais découpé.
                half charge = quantite * place;
                half presence = smoothstep(0.0, 0.55, charge * 1.5 - (1.0 - grain) * 0.55);
                half alpha = presence * lerp(0.62, 0.92, estPatte) * (0.72 + 0.28 * fin);

                // La teinte : la matière éclaircie et désaturée (la poussière est plus claire que la robe), plus sombre dans le moucheté.
                half3 matiere = s.couleur.rgb;
                half gris = dot(matiere, half3(0.3, 0.59, 0.11));
                half3 clair = lerp(matiere, gris.xxx, 0.4) * _Clair * lerp(1.0, 1.5, estPatte);
                half3 teinte = lerp(matiere * 1.2, clair, smoothstep(0.3, 0.68, mouchete * 0.6 + fin * 0.4));

                // De rares griffures : du bruit très étiré dont on ne garde que les crêtes, seulement dans certaines nappes.
                float3 biais = float3(r.x * 6.0, r.y * 26.0 - r.z * 11.0, r.z * 2.2);
                half griffe = smoothstep(0.74, 0.78, Bruit(biais)) * smoothstep(0.56, 0.68, Bruit(r * 2.3 + 9.1)) * (1.0 - estPatte) * smoothstep(0.1, 0.35, quantite) * smoothstep(0.25, 0.55, corps) * _Griffures;
                alpha = max(alpha, griffe);
                teinte = lerp(teinte, matiere * 0.5, griffe);

                // Un léger relief, sur la projection de chaque axe.
                float3 poids = pow(abs(n), 4.0);
                poids /= max(0.0001, poids.x + poids.y + poids.z);
                float3 p = r * 1.4;
                half3 rx = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_boue_linear_repeat, p.zy));
                half3 ry = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_boue_linear_repeat, p.xz));
                half3 rz = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_boue_linear_repeat, p.xy));
                n = normalize(n + (float3(0.0, rx.y, rx.x) * poids.x + float3(ry.x, 0.0, ry.y) * poids.y + float3(rz.x, rz.y, 0.0) * poids.z) * _Relief);

                Light lumiere = GetMainLight();
                half face = saturate(dot(n, lumiere.direction));
                float3 vue = normalize(GetWorldSpaceViewDir(s.monde));
                float3 milieu = normalize(lumiere.direction + vue);
                half brillance = pow(saturate(dot(n, milieu)), lerp(12.0, 60.0, _Lustre)) * _Lustre;
                half3 couleur = teinte * (SampleSH(n) + face * lumiere.color) + brillance * lumiere.color;
                return half4(couleur, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
