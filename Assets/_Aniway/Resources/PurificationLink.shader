Shader "AniWay/PurificationLink"
{
    Properties
    {
        [HideInInspector] _LinkLength ("Link Length", Float) = 1.6
        [HideInInspector] _LinkWidth ("Link Width", Float) = 0.34
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float _LinkLength;
            float _LinkWidth;

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            float4 Over(float4 under, float3 color, float opacity)
            {
                return float4(color * opacity, opacity) + under * (1.0 - opacity);
            }

            // 정화하는 손길: 서로 꼬이는 두 가닥의 빛과, 그 사이로 대상을 향해 흘러가는 빛 알갱이.
            // 게임 그림과 같은 굵기의 칸(1m = 48칸)으로 끊어 그린다. 한 칸 안은 모두 같은 색이다
            float4 Frag(Varyings input) : SV_Target
            {
                const float Tau = 6.2831853;
                const float PxSize = 1.0 / 48.0;
                const float PxHalf = 0.0106;
                const float3 Gold = float3(1.0, 0.70, 0.30);
                const float3 Ivory = float3(1.0, 0.95, 0.80);

                float linkLength = max(_LinkLength, 0.001);
                float x = (floor(saturate(input.uv.x) * linkLength / PxSize) + 0.5) * PxSize;
                float y = floor((input.uv.y - 0.5) * _LinkWidth / PxSize + 0.5) * PxSize;
                float taper = saturate(min(x, linkLength - x) / 0.22);

                // 두 가닥: 뒤로 돌아간 쪽은 어둡고, 양 끝에서 한 점으로 모인다
                float angle = (x * 1.45 - _Time.y * 1.5) * Tau;
                float strandY = sin(angle) * 0.098 * taper;
                float turned = step(0.0, cos(angle));
                float strandA = step(abs(y - strandY), PxHalf);
                float strandB = step(abs(y + strandY), PxHalf);
                float behind = max(strandA * (1.0 - turned), strandB * turned);
                float ahead = max(strandA * turned, strandB * (1.0 - turned));

                // 가운데를 따라 흐르는 알갱이: 길이 4칸, 0.25m마다 하나
                float lane = floor(abs(y) / PxSize + 0.5);
                float core = step(lane, 0.5);
                float bead = frac((x - _Time.y * 1.25) / 0.25) * 12.0;
                float beadShape = max(step(bead, 4.0) * core, step(1.0, bead) * step(bead, 3.0) * step(lane, 1.5));
                float beadHeart = step(1.0, bead) * step(bead, 4.0) * core;

                // 둘레로 흩어지는 점: 한 칸짜리, 멀어지며 옅어진다
                const float SparkSpacing = 1.0 / 6.0;
                float cell = floor(x / SparkSpacing);
                float seed = frac(cell * 0.618034 + 0.27);
                float sparkX = (floor((cell + 0.2 + 0.6 * seed) * SparkSpacing / PxSize) + 0.5) * PxSize;
                float life = frac(_Time.y * (0.9 + 0.5 * seed) + seed * 3.7);
                float side = frac(cell * 0.5) < 0.25 ? 1.0 : -1.0;
                float sparkY = floor((0.045 + 0.115 * life) * side / PxSize + 0.5) * PxSize;
                float spark = step(abs(x - sparkX), PxHalf) * step(abs(y - sparkY), PxHalf);

                float4 color = float4(0.0, 0.0, 0.0, 0.0);
                color = Over(color, Gold, behind * 0.55);
                color = Over(color, Gold, core * 0.42);
                color = Over(color, Gold, beadShape * 0.90);
                color = Over(color, Ivory, beadHeart);
                color = Over(color, Ivory, ahead * 0.92);
                color = Over(color, Ivory, spark * (1.0 - life) * 0.90);
                return color;
            }
            ENDCG
        }
    }
}
