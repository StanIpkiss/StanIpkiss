// Le contour d'un objet qu'on peut cliquer (le bouchon de l'abreuvoir) : une copie un peu plus grosse de ses formes,
// dont on ne dessine que les faces arrière, d'une couleur unie transparente. L'objet lui-même cache tout le milieu :
// il ne reste qu'un liseré autour de lui.
Shader "Ranch/Contour"
{
    Properties
    {
        _BaseColor ("Couleur (l'alpha règle la transparence)", Color) = (1, 1, 1, 0.5)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Contour"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes entree)
            {
                Varyings sortie;
                sortie.positionCS = TransformObjectToHClip(entree.positionOS.xyz);
                return sortie;
            }

            half4 frag(Varyings entree) : SV_Target
            {
                return _BaseColor;
            }
            ENDHLSL
        }
    }
}
