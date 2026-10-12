// L'eau dans un récipient fermé (bonbonne) : le volume d'eau est un cylindre plein, coupé par
// un plan horizontal (placé par Seau.cs). Au-dessus du plan, rien ; l'intérieur vu par
// l'ouverture (faces arrière) prend la couleur de la surface : on croit voir une surface plate.
Shader "Ranch/EauDansRecipient"
{
    Properties
    {
        _BaseColor ("Couleur", Color) = (0.2, 0.55, 0.95, 1)
        _CouleurSurface ("Couleur de la surface", Color) = (0.5, 0.78, 1, 1)
        _PlanPoint ("Point du plan (monde)", Vector) = (0, 1000, 0, 0)
        _PlanNormale ("Normale du plan (monde)", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Eau"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CouleurSurface;
                float4 _PlanPoint;
                float4 _PlanNormale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes entree)
            {
                Varyings sortie;
                sortie.positionWS = TransformObjectToWorld(entree.positionOS.xyz);
                sortie.positionCS = TransformWorldToHClip(sortie.positionWS);
                sortie.normalWS = TransformObjectToWorldNormal(entree.normalOS);
                return sortie;
            }

            half4 frag(Varyings entree, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                clip(-dot(entree.positionWS - _PlanPoint.xyz, _PlanNormale.xyz));
                if (!IS_FRONT_VFACE(face, true, false)) return _CouleurSurface;
                half eclairage = saturate(dot(normalize(entree.normalWS), GetMainLight().direction));
                return half4(_BaseColor.rgb * (0.55 + 0.45 * eclairage), 1);
            }
            ENDHLSL
        }
    }
}
