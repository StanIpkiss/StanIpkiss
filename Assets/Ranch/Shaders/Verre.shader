// Verre des fenêtres, portes vitrées et lanternes (maisons et mobilier faits dans Blender, voir Docs/Maisons.md) : transparent, un peu teinté,
// plus opaque de biais (reflet), éclairé par la lumière principale. Pas d'ombre projetée (on voit à travers).
Shader "Ranch/Verre"
{
    Properties
    {
        _Couleur ("Teinte (alpha = opacité de face)", Color) = (0.62, 0.72, 0.78, 0.15)
        _Reflet ("Opacité de biais (reflet)", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Couleur;
                half _Reflet;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = p.positionCS;
                output.positionWS = p.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(p.positionCS.z);
                return output;
            }

            half4 frag(Varyings input, bool faceAvant : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                if (!faceAvant) n = -n;
                half3 vue = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light soleil = GetMainLight();
                half eclairage = 0.45 + 0.55 * saturate(dot(n, soleil.direction));
                half biais = pow(1.0 - saturate(dot(n, vue)), 3.0);
                half3 couleur = _Couleur.rgb * (eclairage * soleil.color + SampleSH(n));
                half alpha = saturate(_Couleur.a + biais * _Reflet);
                couleur = MixFog(couleur, input.fog);
                return half4(couleur, alpha);
            }
            ENDHLSL
        }
    }
}
