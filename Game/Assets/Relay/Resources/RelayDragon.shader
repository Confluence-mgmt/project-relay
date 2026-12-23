// The dragon of Dragon Kick. Its mesh lies stretched out. Here each slice of it goes to its place on the way that the head has flown (DragonShape.cs).
// Its colours are finished, light and all. It is drawn twice: under the heroes, and once more, faintly, over them. In Resources, so that every build has it.
Shader "Relay/Dragon"
{
    Properties
    {
        // Under the heroes: 1, 1, 8 (always), 0 (leave no mark: a hero who stands there is still to be covered). Over them: 0, 0, 6 (each point once), 2.
        _Flat ("Lie on the ground", Float) = 1
        [Enum(Off, 0, On, 1)] _Depth ("Write depth", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _Once ("Stencil", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _Leave ("Leaves in the stencil", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite [_Depth]
            Stencil
            {
                Ref 16
                Comp [_Once]
                Pass [_Leave]
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            #define SLICES 64

            float4 _Middle[SLICES], _Right[SLICES], _Up[SLICES];
            float4 _HeadPlace, _HeadRight, _HeadUp;
            float _Grown, _Strength, _Flat;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : TEXCOORD0;
                float high : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                float3 way = v.vertex.xyz * _Grown, middle = _HeadPlace.xyz, right = _HeadRight.xyz, up = _HeadUp.xyz;
                if (v.uv.x >= 0)
                {
                    float at = v.uv.x * (SLICES - 1);
                    int slice = min(SLICES - 2, (int)at);
                    float share = at - slice;
                    middle = lerp(_Middle[slice].xyz, _Middle[slice + 1].xyz, share);
                    right = lerp(_Right[slice].xyz, _Right[slice + 1].xyz, share);
                    up = lerp(_Up[slice].xyz, _Up[slice + 1].xyz, share);
                }
                float3 world = middle + right * way.x + up * way.y + cross(right, up) * way.z, eye = UNITY_MATRIX_V[2].xyz;
                v2f o;
                o.color = v.color;
                o.high = world.y;
                // Under the heroes it is pushed away from the eye until it lies almost on the ground. The camera has no perspective, so the picture stays
                // the same, but whoever stands in it is always in front of it. A hundredth of the height is left, so that it still covers itself rightly.
                // Over them it is pulled toward the eye.
                world += _Flat > .5 ? eye * (-world.y * .99 / eye.y) : eye * 3;
                o.vertex = mul(UNITY_MATRIX_VP, float4(world, 1));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // What is still under the ground is not seen.
                float cover = i.color.a * saturate(i.high / .10) * _Strength;
                clip(cover - .004);
                return float4(GammaToLinearSpace(i.color.rgb) * cover, cover);
            }
            ENDCG
        }
    }
}
