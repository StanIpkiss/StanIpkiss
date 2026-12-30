// LA POCHE DU VEAU QUI NAÎT (2026-12-30, Docs/Croisement.md, NaissanceVeau) : une peau fine, humide et transparente autour de lui, un peu gonflée par endroits, qui
// pend vers le bas. `_Reste` : 1 entière, 0 partie ; elle se déchire et glisse du dos vers le ventre. Le maillage : celui du veau, normales adoucies (la peau ne
// craque pas aux facettes) ; TEXCOORD1 : la place de chaque point sur le veau debout (m). `_Coupe` : comme VeauMouille.
Shader "Ranch/VeauPoche"
{
    Properties
    {
        _Teinte ("Couleur (alpha : opacité)", Color) = (0.9, 0.74, 0.66, 0.34)
        _Epaisseur ("Gonflement (m)", Range(0, 0.1)) = 0.03
        _Reste ("Ce qu'il en reste", Range(0, 1)) = 1
        _Coupe ("Plan de coupe", Vector) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Teinte;
                float4 _Coupe;
                float _Epaisseur;
                float _Reste;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float3 place : TEXCOORD1; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 place : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            // des bosses larges et irrégulières, de 0 à 1
            float Bosses(float3 p)
            {
                float a = sin(p.x * 11.0 + sin(p.z * 7.0) * 1.7) + sin(p.y * 13.0 + p.x * 5.0 + 1.3) + sin(p.z * 9.0 + sin(p.y * 8.0) * 1.9 + 0.6);
                return saturate(a / 6.0 + 0.5);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float bosse = Bosses(input.place), dessous = saturate(-normalWS.y);
                positionWS += normalWS * (_Epaisseur * (0.35 + bosse));
                // elle pend, de plus en plus en partant
                positionWS.y -= _Epaisseur * dessous * bosse * lerp(2.6, 1.2, _Reste);
                output.positionWS = positionWS;
                output.normalWS = normalWS;
                output.place = input.place;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                clip(dot(_Coupe.xyz, input.positionWS) + _Coupe.w);
                // elle se déchire : par le dos d'abord, le ventre en dernier
                float tient = Bosses(input.place * 1.6 + 2.0) * 0.45 + (1.0 - saturate(input.place.y / 0.95)) * 0.55;
                float bord = tient - (1.0 - _Reste) * 1.05 + 0.02;
                clip(bord);

                float3 facette = normalize(cross(ddy(input.positionWS), ddx(input.positionWS)));
                float3 vers = GetWorldSpaceNormalizeViewDir(input.positionWS);
                if (dot(facette, vers) < 0) facette = -facette;
                half3 normale = normalize(normalize(input.normalWS) + facette * 0.6);

                InputData donnees = (InputData)0;
                donnees.positionWS = input.positionWS;
                donnees.normalWS = normale;
                donnees.viewDirectionWS = vers;
                donnees.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                donnees.fogCoord = input.fog;
                donnees.bakedGI = SampleSH(normale);
                donnees.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                donnees.shadowMask = half4(1, 1, 1, 1);

                // plus épaisse sur les bords de l'image et le long d'une déchirure
                half rasant = pow(1.0 - saturate(dot(normale, vers)), 2.0), lisere = _Reste < 0.995 ? 1.0 - smoothstep(0.0, 0.05, bord) : 0.0;
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = _Teinte.rgb;
                surface.smoothness = 0.82;
                surface.occlusion = 1;
                surface.alpha = saturate(_Teinte.a + 0.4 * rasant + 0.25 * lisere) * saturate(_Reste * 6.0);

                half4 couleur = UniversalFragmentPBR(donnees, surface);
                couleur.rgb = MixFog(couleur.rgb, donnees.fogCoord);
                couleur.a = surface.alpha;
                return couleur;
            }
            ENDHLSL
        }
    }
}
