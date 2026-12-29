// Le contour de ce qui est sous la souris, sur la page « Livraison » du PC (SceneConvoi) : l'image ne contient que lui ; on dessine un trait autour, rien d'autre.
Shader "Ranch/Lisere"
{
    Properties
    {
        [PerRendererData] _MainTex ("Image (son alpha : la silhouette)", 2D) = "black" {}
        _Epaisseur ("Epaisseur (part de l'image : x, y)", Vector) = (0.004, 0.006, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Epaisseur;

            struct Entree { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Sortie { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            Sortie vert(Entree e)
            {
                Sortie s;
                s.vertex = UnityObjectToClipPos(e.vertex);
                s.color = e.color;
                s.uv = e.uv;
                return s;
            }

            // (une vitre compte aussi)
            float Dedans(float2 uv) { return smoothstep(0.05, 0.3, tex2Dlod(_MainTex, float4(uv, 0, 0)).a); }

            fixed4 frag(Sortie s) : SV_Target
            {
                float autour = 0;
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 0.39269908;
                    float2 d = float2(cos(a), sin(a)) * _Epaisseur.xy;
                    autour = max(autour, max(Dedans(s.uv + d), Dedans(s.uv + d * 0.5)));
                }
                fixed4 c = s.color;
                c.a *= saturate(autour - Dedans(s.uv));
                return c;
            }
            ENDCG
        }
    }
}
